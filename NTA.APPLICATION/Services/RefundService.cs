using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Giving money back (Admin, with a reason, audited). A refund is its own record on its own date:
/// the payment is never edited, so past revenue doesn't change after the fact.
///   - Event fees: in full, only for a withdrawn entry or a cancelled event, and only before the
///     event starts (a cancelled event never took place, so it stays refundable).
///   - Membership: cancelling ends it today. A paid-ahead period is refundable in full, a running
///     one for its unused days; the Admin may give back less.
/// Correcting a mistake is NOT a refund: that is "Void payment".
/// </summary>
public sealed class RefundService : ServiceBase
{
    private const string OnePerPayment = "IX_Refunds_PaymentId";

    public RefundService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    // ------------------------------------------------------------------ event fees

    /// <summary>Refunds one paid event fee whose athlete was withdrawn, or whose event was cancelled.</summary>
    public OperationResult RefundEventFee(Guid chargeId, string? method, string reason)
    {
        if (DenyAdminWrite(Features.Payments, "refund a payment") is { } denied) return denied;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required for a refund.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        OperationResult result = OperationResult.Fail("The refund could not be saved. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                if (NotRefundable(db, chargeId, out var kind) is { } problem) { result = OperationResult.Fail(problem); return false; }
                if (Add(db, Session, chargeId, kind, method, why, out _) is { } refused) { result = OperationResult.Fail(refused); return false; }
                db.SaveChanges();
                result = OperationResult.Ok();
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, OnePerPayment)) { return OperationResult.Fail(AlreadyRefunded); }
        return result;
    }

    private const string AlreadyRefunded = "This payment was just refunded from another workstation. Refresh and check.";

    /// <summary>Refunds every paid entry of a cancelled event in one save.</summary>
    public BulkResult RefundCancelledEvent(IReadOnlyList<Guid> chargeIds, string? method, string reason)
    {
        if (DenyAdminWrite(Features.Payments, "refund payments") is { } denied) return BulkResult.Fail(denied.Errors);
        if (Clean(reason) is not { } why) return BulkResult.Fail("A reason is required for a refund.");
        if (InputRules.Reason(why) is { } badReason) return BulkResult.Fail(badReason);
        if (chargeIds.Count == 0) return BulkResult.Fail("There is nothing to refund.");
        BulkResult result = BulkResult.Fail("The refunds could not be saved. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                var total = 0m;
                foreach (var chargeId in chargeIds.Distinct())
                {
                    if (NotRefundable(db, chargeId, out var kind) is { } problem) { result = BulkResult.Fail(problem); return false; }
                    if (Add(db, Session, chargeId, kind, method, why, out _) is { } refused) { result = BulkResult.Fail(refused); return false; }
                    total += db.Charges.Where(c => c.ChargeId == chargeId).Select(c => c.Amount).First();
                }
                db.SaveChanges();
                result = BulkResult.Done($"{chargeIds.Distinct().Count()} payment(s) refunded, {AppClock.FormatMoney(total)} in total.");
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, OnePerPayment)) { return BulkResult.Fail(AlreadyRefunded); }
        return result;
    }

    /// <summary>Why this event fee can't be refunded, or null. Also says what kind of refund it is.</summary>
    private static string? NotRefundable(BranchDbContext db, Guid chargeId, out string kind)
    {
        kind = RefundKinds.EventWithdrawal;
        var localNow = AppClock.ToLocal(AppClock.UtcNow);
        var test = db.PromotionTestParticipants.AsNoTracking().Include(p => p.PromotionTest).FirstOrDefault(p => p.FeeChargeId == chargeId);
        var entry = test is null ? db.TournamentRosters.AsNoTracking().Include(r => r.Tournament).FirstOrDefault(r => r.FeeChargeId == chargeId) : null;
        if (test is null && entry is null) return "This payment isn't an event fee. If it was recorded by mistake, void it instead.";
        var (name, date, start, cancelled, withdrawn) = test is not null
            ? (test.PromotionTest!.Name, test.PromotionTest.EventDate, test.PromotionTest.StartTime, test.PromotionTest.Status == PromotionTestStatuses.Cancelled, test.Result == PromotionResults.Withdrawn)
            : (entry!.Tournament!.Name, entry.Tournament.EventDate, entry.Tournament.StartTime, entry.Tournament.Status == TournamentStatuses.Cancelled, entry.Status == RosterStatuses.Withdrawn);
        if (cancelled) kind = RefundKinds.EventCancelled;
        else if (!withdrawn) return $"This athlete is still entered in \"{name}\". Withdraw the athlete first.";
        return EventRules.IsRefundable(cancelled, date, start, localNow) ? null : $"\"{name}\" has already started, so its fee can't be refunded any more.";
    }

    /// <summary>
    /// Adds a full refund of the charge's live payment to the caller's unit of work. Returns why it
    /// can't be, or null; <paramref name="text"/> is the audit wording.
    /// </summary>
    internal static string? Add(BranchDbContext db, UserSession session, Guid? chargeId, string kind, string? method, string reason, out string text)
    {
        text = "";
        if (!session.CanWrite(Features.Payments)) return "Payments can't be changed right now.";
        if (chargeId is not { } id) return "This entry has no fee to refund.";
        var paymentId = db.Payments.AsNoTracking().Where(p => p.ChargeId == id && !p.IsVoided).Select(p => (Guid?)p.PaymentId).FirstOrDefault();
        if (paymentId is null) return "This fee was not paid, so there is nothing to refund.";
        // Locked (inside the caller's transaction): a void of the same payment waits, then sees the refund.
        PaymentService.LockPayment(db, paymentId.Value);
        var payment = db.Payments.Include(p => p.Charge).ThenInclude(c => c!.Athlete).FirstOrDefault(p => p.PaymentId == paymentId && !p.IsVoided);
        if (payment is null) return "This payment was just voided from another workstation. Refresh and check.";
        if (db.Refunds.Any(r => r.PaymentId == payment.PaymentId)) return "This payment was already refunded.";
        return AddAmount(db, session, payment, kind, payment.AmountDue, method, reason, out text);
    }

    private static string? AddAmount(BranchDbContext db, UserSession session, Payment payment, string kind, decimal amount, string? method, string reason, out string text)
    {
        text = "";
        var how = method ?? payment.PaymentMethod;
        if (!PaymentMethods.All.Contains(how)) return "Choose how the money is given back.";
        if (amount <= 0 || amount > payment.AmountDue) return $"The refund must be more than ₱0 and at most {AppClock.FormatMoney(payment.AmountDue)}.";
        var refund = new Refund
        {
            PaymentId = payment.PaymentId,
            Kind = kind,
            Amount = amount,
            RefundMethod = how,
            RefundDate = AppClock.Today,
            Reason = reason.Length > 500 ? reason[..500] : reason,
            RecordedBy = session.UserId
        };
        db.Refunds.Add(refund);
        text = $"{AppClock.FormatMoney(amount)} refunded";
        var charge = payment.Charge!;
        var details = $"{charge.Description ?? Labels.ChargeType(charge.ChargeType)} for {charge.Athlete?.FullName}: {AppClock.FormatMoney(amount)} of " +
                      $"{AppClock.FormatMoney(payment.AmountDue)} refunded ({how.ToLowerInvariant()}, {Labels.RefundKind(kind).ToLowerInvariant()}): {reason}";
        db.AuditLogs.Add(new AuditLog
        {
            UserId = session.UserId, ActionType = AuditActions.RefundRecord, EntityAffected = nameof(Refund), EntityId = refund.RefundId,
            Details = details.Length > 1000 ? details[..1000] : details, Timestamp = AppClock.UtcNow
        });
        return null;
    }

    // ------------------------------------------------------------------ membership cancellation

    public bool CanCancelMemberships => Session.IsAdmin && Session.CanWrite(Features.Payments);

    /// <summary>What cancelling would end and how much may be given back.</summary>
    public OperationResult<MembershipCancellation> PreviewMembership(Guid athleteId)
    {
        if (DenyAdminWrite<MembershipCancellation>(Features.Payments, "cancel a membership") is { } denied) return denied;
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var athlete = db.Athletes.AsNoTracking().FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult<MembershipCancellation>.Fail("Athlete not found.");
        if (athlete.MembershipExpiryDate is not { } expiry || expiry <= AppClock.Today)
            return OperationResult<MembershipCancellation>.Fail($"{athlete.FullName}'s membership is not running, so there is nothing to cancel.");
        var periods = Periods(db, athlete, lookups);
        var localNow = AppClock.ToLocal(AppClock.UtcNow);
        return OperationResult<MembershipCancellation>.Ok(new MembershipCancellation
        {
            AthleteId = athleteId,
            Athlete = athlete.FullName,
            Plan = lookups.PlanName(athlete.MembershipPlanId),
            Expires = AppClock.FormatDate(expiry),
            HasFuturePeriod = periods.Any(p => p.IsFuture) && periods.Any(p => !p.IsFuture),
            UnpaidRunning = periods.Where(p => !p.IsFuture && p.Payment is null && p.Charge.Status == ChargeStatuses.Unpaid).Sum(p => p.Charge.Amount),
            OpenEntries = EventEntries.Open(db, athleteId, tracking: false).Select(e => e.Describe(localNow)).ToList(),
            Periods = periods.Select(p => new MembershipPeriodRow
            {
                ChargeId = p.Charge.ChargeId,
                IsFuture = p.IsFuture,
                IsPaid = p.Payment is not null,
                Paid = p.Payment?.AmountDue ?? 0m,
                MaximumRefund = p.Maximum,
                Period = $"{lookups.PlanName(p.Charge.MembershipPlanId ?? athlete.MembershipPlanId)}: {AppClock.FormatDate(p.Start)} – {AppClock.FormatDate(p.End)}",
                Explanation = p.Payment is null
                    ? p.IsFuture ? "Not paid: the charge is cancelled." : "Not paid: the charge is cancelled too, unless you keep it as owed."
                    : p.IsFuture ? $"Paid {AppClock.FormatMoney(p.Payment.AmountDue)}, not started: up to the full amount."
                    : $"Paid {AppClock.FormatMoney(p.Payment.AmountDue)}: {p.End.DayNumber - AppClock.Today.AddDays(1).DayNumber} of {p.End.DayNumber - p.Start.DayNumber} days unused."
            }).ToList()
        });
    }

    /// <summary>
    /// Admin: ends the membership today (or only the renewal paid ahead), with the refunds chosen. The
    /// charges and payments stay as recorded; the charge is marked with the cancellation date and reason.
    /// </summary>
    public OperationResult CancelMembership(CancelMembershipModel m)
    {
        if (DenyAdminWrite(Features.Payments, "cancel a membership") is { } denied) return denied;
        if (Clean(m.Reason) is not { } why) return OperationResult.Fail("A reason is required to cancel a membership.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        var lookups = LoadLookups();
        var today = AppClock.Today;
        OperationResult result = OperationResult.Fail("The membership could not be cancelled. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                result = Cancel(db, m, why, lookups, today) ?? OperationResult.Ok();
                if (!result.Succeeded) return false;
                db.SaveChanges();
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, OnePerPayment)) { return OperationResult.Fail(AlreadyRefunded); }
        return result;
    }

    /// <summary>The cancellation itself, inside the caller's transaction. Returns why it can't be, or null.</summary>
    private OperationResult? Cancel(BranchDbContext db, CancelMembershipModel m, string why, TenantLookups lookups, DateOnly today)
    {
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == m.AthleteId);
        if (athlete is null) return OperationResult.Fail("Athlete not found.");
        if (athlete.MembershipExpiryDate is not { } expiry || expiry <= today) return OperationResult.Fail("This membership is not running, so there is nothing to cancel.");
        var periods = Periods(db, athlete, lookups);
        var ending = m.FutureOnly ? periods.Where(p => p.IsFuture).ToList() : periods;
        if (m.FutureOnly && ending.Count == 0) return OperationResult.Fail("No renewal was paid ahead.");

        var errors = new List<string>();
        foreach (var (chargeId, amount) in m.Refunds.Where(r => r.Value != 0))
        {
            var period = ending.FirstOrDefault(p => p.Charge.ChargeId == chargeId);
            if (period?.Payment is null) errors.Add("One of the refunds doesn't belong to a cancelled, paid period.");
            else if (amount < 0 || amount > period.Maximum) errors.Add($"The refund can be at most {AppClock.FormatMoney(period.Maximum)} for this period.");
        }
        if (errors.Count > 0) return OperationResult.Fail(errors);

        var refunds = new List<string>();
        foreach (var p in ending)
        {
            if (p.Payment is not null && m.Refunds.GetValueOrDefault(p.Charge.ChargeId) is > 0 and var amount)
            {
                PaymentService.LockPayment(db, p.Payment.PaymentId);
                if (db.Refunds.Any(r => r.PaymentId == p.Payment.PaymentId)) return OperationResult.Fail(AlreadyRefunded);
                if (AddAmount(db, Session, p.Payment, RefundKinds.MembershipCancelled, amount, m.RefundMethod, why, out var text) is { } problem) return OperationResult.Fail(problem);
                refunds.Add(text);
            }
            // A period never paid for is cancelled with the membership (paid ahead: always; running: unless kept as owed).
            if (p.Payment is null && p.Charge.Status == ChargeStatuses.Unpaid && (p.IsFuture || !m.KeepUnpaidOwed))
            {
                p.Charge.Status = ChargeStatuses.Void;
                refunds.Add($"unpaid {AppClock.FormatMoney(p.Charge.Amount)} cancelled");
            }
            else if (p.Payment is null && p.Charge.Status == ChargeStatuses.Unpaid) refunds.Add($"{AppClock.FormatMoney(p.Charge.Amount)} kept as owed");
            p.Charge.CancelledOn = today;
            p.Charge.CancelledBy = Session.UserId;
            p.Charge.CancelReason = why.Length > 500 ? why[..500] : why;
        }

        // Open tests and tournaments: the athlete is taken off those that haven't started.
        var entries = new List<string>();
        if (!m.FutureOnly && m.WithdrawFromEvents)
        {
            var localNow = AppClock.ToLocal(AppClock.UtcNow);
            foreach (var entry in EventEntries.Open(db, athlete.AthleteId, tracking: true))
            {
                if (entry.HasCommenced(localNow)) { entries.Add($"{entry.Name} has started: left as it is"); continue; }
                if (entry.Withdraw(db, Session, "Membership cancelled: " + why, m.RefundEventFees, m.RefundMethod) is { } problem) return OperationResult.Fail(problem);
                entries.Add(entry.Outcome);
            }
        }

        // The athlete's start / plan / expiry follow the periods that are left.
        MembershipLedger.Apply(db, athlete, lookups, today);
        Audit(db, AuditActions.MembershipCancel, nameof(Athlete), athlete.AthleteId,
            $"{athlete.FullName}: {(m.FutureOnly ? "renewal paid ahead" : "membership")} cancelled, now ends {AppClock.FormatDate(athlete.MembershipExpiryDate)}" +
            $" ({(refunds.Count == 0 ? "no refund" : string.Join(", ", refunds))})" + (entries.Count == 0 ? "" : $"; events: {string.Join("; ", entries)}") + $": {why}");
        return null;
    }

    private sealed record Period(Charge Charge, Payment? Payment, DateOnly Start, DateOnly End, bool IsFuture, decimal Maximum);

    /// <summary>The membership periods that are running or paid ahead, earliest first.</summary>
    private static List<Period> Periods(BranchDbContext db, Athlete athlete, TenantLookups lookups)
    {
        var today = AppClock.Today;
        var expiry = athlete.MembershipExpiryDate ?? today;
        var charges = db.Charges.Include(c => c.Payments.Where(p => !p.IsVoided)).ThenInclude(p => p.Refunds)
            .Where(c => c.AthleteId == athlete.AthleteId && c.ChargeType == ChargeTypes.Membership && c.Status != ChargeStatuses.Void
                        && c.CancelledOn == null && c.DueDate != null)
            .ToList();
        var list = new List<Period>();
        foreach (var c in charges)
        {
            // What the charge bought (stored with it), never the plan's length as edited later.
            if (MembershipLedger.Bought(c, lookups, athlete.MembershipPlanId) is not { } bought) continue;
            var (start, end) = bought;
            if (end > expiry) end = expiry;
            if (end <= today) continue;
            var payment = c.Payments.FirstOrDefault(p => p.Refunds.Count == 0);
            list.Add(new Period(c, payment, start, end, start > today, payment is null ? 0m : RefundRules.MembershipMaximum(payment.AmountDue, start, end, today)));
        }
        return list.OrderBy(p => p.Start).ToList();
    }
}
