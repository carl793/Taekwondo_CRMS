using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Development &amp; Retention → Promotion Tests (Standard, Manager and up). A test is one event with
/// many participants: enlisting raises one linked fee per athlete, and results are recorded for
/// everyone in one save. Passing moves the athlete to the NEXT belt in the catalog's order, writes
/// the promotion record and restarts the session count; failing or being absent changes nothing
/// (sessions are kept). Payment status is always read from the linked charge.
/// </summary>
public sealed class PromotionTestService : ServiceBase
{
    private const string EntryIndex = "IX_PromotionTestParticipants_PromotionTestId_AthleteId";
    private const decimal MaxFee = 1_000_000m;

    public PromotionTestService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsManager(Features.PromotionTests);
    public bool CanWrite => CanView && Session.CanWrite(Features.PromotionTests);

    // ------------------------------------------------------------------ reading

    public List<PromotionTestItem> List(string? status = null)
    {
        if (!CanView) return new();
        using var db = Databases.Branch();
        var query = db.PromotionTestEvents.AsNoTracking();
        if (status is not null) query = query.Where(e => e.Status == status);
        return query.Select(e => new
            {
                e.PromotionTestId, e.Name, e.EventDate, e.StartTime, e.Status,
                Active = e.Participants.Count(p => p.Result != PromotionResults.Withdrawn),
                Passed = e.Participants.Count(p => p.Result == PromotionResults.Passed)
            }).ToList()
            // Open tests first, soonest at the top; then history, newest first.
            .OrderByDescending(e => e.Status == PromotionTestStatuses.Open)
            .ThenBy(e => e.Status == PromotionTestStatuses.Open ? e.EventDate.DayNumber : -e.EventDate.DayNumber)
            .Select(e => new PromotionTestItem
            {
                PromotionTestId = e.PromotionTestId,
                StatusCode = e.Status,
                Test = e.Name,
                Date = AppClock.FormatDate(e.EventDate),
                Athletes = e.Status == PromotionTestStatuses.Completed ? $"{e.Passed} of {e.Active} passed" : e.Active.ToString(),
                Status = PromotionTestStatuses.Label(e.Status)
            }).ToList();
    }

    public OperationResult<PromotionTestDetail> Get(Guid testId)
    {
        if (!CanView) return OperationResult<PromotionTestDetail>.Fail("Promotion tests are for Managers and Admins, from the Standard plan.");
        var lookups = LoadLookups();
        var today = AppClock.Today;
        var localNow = AppClock.ToLocal(AppClock.UtcNow);
        using var db = Databases.Branch();
        var e = db.PromotionTestEvents.AsNoTracking().FirstOrDefault(x => x.PromotionTestId == testId);
        if (e is null) return OperationResult<PromotionTestDetail>.Fail("Promotion test not found.");
        var participants = db.PromotionTestParticipants.AsNoTracking()
            .Include(p => p.Athlete).Include(p => p.FeeCharge)
            .Where(p => p.PromotionTestId == testId).ToList();
        var refunded = EventFees.Refunded(db, participants.Where(p => p.FeeChargeId is not null).Select(p => p.FeeChargeId!.Value).ToList());
        var cancelled = e.Status == PromotionTestStatuses.Cancelled;
        var refundable = EventRules.IsRefundable(cancelled, e.EventDate, e.StartTime, localNow);
        // Open test: the live count; afterwards the count each athlete tested with.
        var sessions = e.Status == PromotionTestStatuses.Open
            ? SessionCounter.Count(db, participants.Select(p => p.Athlete!).DistinctBy(a => a.AthleteId)) : new();
        var left = e.Status == PromotionTestStatuses.Open ? MembershipLedger.Cancelled(db, lookups, participants.Select(p => p.AthleteId).ToList()) : [];

        var lines = participants.Select(p =>
        {
            var active = !cancelled && p.Result != PromotionResults.Withdrawn;
            var isRefunded = p.FeeChargeId is { } id && refunded.Contains(id);
            var state = EventRules.FeeState(p.FeeCharge, isRefunded, active, today);
            return (Entry: p, Line: new EventFees.Line(p.FeeCharge, active, state, !active && refundable && state == EventFeeStates.Paid));
        }).ToList();

        return OperationResult<PromotionTestDetail>.Ok(new PromotionTestDetail
        {
            Form = ToForm(e),
            Status = e.Status,
            When = EventFees.When(e.EventDate, e.StartTime),
            CreatedBy = lookups.UserName(e.CreatedBy),
            Outcome = e.Status switch
            {
                PromotionTestStatuses.Completed => $"Results recorded by {lookups.UserName(e.CompletedBy)} on {AppClock.FormatDateTime(e.CompletedAt)}",
                PromotionTestStatuses.Cancelled => $"Cancelled by {lookups.UserName(e.CancelledBy)}: {e.CancelReason}",
                _ => ""
            },
            HasCommenced = EventRules.HasCommenced(e.EventDate, e.StartTime, localNow),
            CanRecordResults = e.Status == PromotionTestStatuses.Open && e.EventDate <= today,
            Money = EventFees.Summarize([.. lines.Select(l => l.Line),
                .. EventFees.Earlier(db, participants.Where(p => p.FeeChargeId is not null).Select(p => p.FeeChargeId!.Value).ToList(), testId, null, today)]),
            Participants = lines
                .OrderBy(l => l.Entry.Result == PromotionResults.Withdrawn)
                .ThenBy(l => l.Entry.Athlete!.LastName).ThenBy(l => l.Entry.Athlete!.FirstName)
                .Select(l =>
                {
                    var p = l.Entry;
                    var count = e.Status == PromotionTestStatuses.Open ? sessions.GetValueOrDefault(p.AthleteId) : p.SessionsAtEnlist;
                    var notes = new List<string>();
                    if (p.ExceptionReason is { } ex) notes.Add("Exception: " + ex);
                    if (p.UnpaidAllowedBy is { } by) notes.Add($"Unpaid allowed by {lookups.UserName(by)}: {p.UnpaidReason}");
                    if (l.Line.Active && p.Result == PromotionResults.Pending && MembershipLedger.EventBlock(p.Athlete!, left) is { } block)
                        notes.Add(char.ToUpperInvariant(block[0]) + block[1..]);
                    else if (l.Line.Active && p.Result == PromotionResults.Pending && p.Athlete!.MembershipExpiryDate is { } end && end <= e.EventDate)
                        notes.Add($"Membership expires {AppClock.FormatDate(end)}, before the test");
                    if (p.ResultNotes is { } n) notes.Add(n);
                    return new PromotionParticipantRow
                    {
                        ParticipantId = p.ParticipantId,
                        AthleteId = p.AthleteId,
                        FeeChargeId = p.FeeChargeId,
                        ResultCode = p.Result,
                        IsActive = l.Line.Active,
                        IsOwed = l.Line.Active && EventRules.IsOwed(l.Line.State),
                        UnpaidAllowed = p.UnpaidAllowedBy is not null,
                        CanRefund = l.Line.CanRefund,
                        Fee = p.FeeCharge?.Amount ?? 0m,
                        FromBelt = lookups.BeltRankName(p.FromBeltRankId),
                        TargetBelt = lookups.BeltRankName(p.TargetBeltRankId),
                        Athlete = p.Athlete!.FullName,
                        Belts = $"{lookups.BeltRankName(p.FromBeltRankId)} → {lookups.BeltRankName(p.TargetBeltRankId)}",
                        Sessions = p.RequiredAtEnlist is { } r ? AthleteRules.GetPromotionProgress(count, r).ToString() : count.ToString(),
                        Payment = l.Line.State + (l.Line.Active && p.UnpaidAllowedBy is not null && EventRules.IsOwed(l.Line.State) ? " (allowed)" : ""),
                        Result = cancelled && p.Result == PromotionResults.Pending ? "Event cancelled" : p.Result,
                        Note = string.Join(" · ", notes)
                    };
                }).ToList()
        });
    }

    /// <summary>
    /// Athletes for the picker. Eligible ones first; with <paramref name="everyone"/> the rest
    /// too (they need a reason, or say why they can't be added at all).
    /// </summary>
    public List<AthletePickRow> Candidates(Guid? testId, bool everyone, DateOnly? eventDate = null)
    {
        if (!CanView) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var date = eventDate ?? (testId is { } id ? db.PromotionTestEvents.AsNoTracking().Where(e => e.PromotionTestId == id).Select(e => (DateOnly?)e.EventDate).FirstOrDefault() : null);
        return PromotionStanding.Load(db, lookups)
            .Select(s => (Standing: s, Blocked: Blocked(s)))
            .Where(x => everyone || x.Standing.IsEligible)
            .OrderByDescending(x => x.Standing.IsEligible).ThenBy(x => x.Blocked is not null)
            .ThenBy(x => x.Standing.Athlete.LastName).ThenBy(x => x.Standing.Athlete.FirstName)
            .Select(x => new AthletePickRow
            {
                AthleteId = x.Standing.Athlete.AthleteId,
                IsEligible = x.Standing.IsEligible,
                Blocked = x.Blocked,
                BeltRankId = x.Standing.Athlete.BeltRankId,
                Athlete = x.Standing.Athlete.FullName,
                Belt = x.Standing.Belt?.Name ?? "—",
                NextBelt = x.Standing.Next?.Name ?? "—",
                Sessions = x.Standing.Progress,
                Gender = x.Standing.Athlete.Gender,
                Membership = x.Standing.MembershipActive ? $"Active until {AppClock.FormatDate(x.Standing.Athlete.MembershipExpiryDate)}" : x.Standing.MembershipStatus,
                Note = x.Blocked
                       ?? (!x.Standing.IsEligible ? "Not enough sessions: needs a reason"
                           : date is { } d && x.Standing.Athlete.MembershipExpiryDate <= d ? "Membership expires before the test" : "")
            }).ToList();
    }

    /// <summary>Why this athlete can't take part at all (too few sessions is not one: that needs a reason).</summary>
    private static string? Blocked(PromotionStanding s) =>
        s.Next is null ? "Already at the top belt"
        : !s.MembershipActive ? $"Membership {s.MembershipStatus.ToLowerInvariant()}: renew first"
        : s.OpenTest is { } test ? $"Already in \"{test}\""
        : null;

    public PromotionTestFormModel New()
    {
        var lookups = LoadLookups();
        return new PromotionTestFormModel
        {
            Name = $"{AppClock.Today:MMMM yyyy} promotion test",
            EventDate = AppClock.Today.AddDays(14),
            StartTime = new TimeOnly(9, 0),
            FeeAmount = lookups.FeeFor(ChargeTypes.PromotionTest) ?? 0m
        };
    }

    // ------------------------------------------------------------------ creating and enlisting

    /// <summary>Creates the test with its participants and their fees in one transaction.</summary>
    public BulkResult Create(PromotionTestFormModel m, IReadOnlyList<PromotionPick> picks)
    {
        if (DenyManagerWrite(Features.PromotionTests, "create a promotion test") is { } denied) return BulkResult.Fail(denied.Errors);
        var errors = Validate(m, isNew: true);
        if (errors.Count > 0) return BulkResult.Fail(errors);
        if (picks.Count == 0) return BulkResult.Fail("Pick at least one athlete. More can be added while the test is open.");
        var lookups = LoadLookups();
        BulkResult result = BulkResult.Fail("The test could not be saved. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                var e = new PromotionTestEvent { CreatedBy = Session.UserId, Status = PromotionTestStatuses.Open };
                Copy(m, e);
                db.PromotionTestEvents.Add(e);
                result = Enlist(db, e, picks, lookups);
                if (!result.Succeeded) return false;
                Audit(db, AuditActions.EventCreate, nameof(PromotionTestEvent), e.PromotionTestId,
                    $"Promotion test \"{e.Name}\", {AppClock.FormatDate(e.EventDate)}, fee {AppClock.FormatMoney(e.FeeAmount)}");
                db.SaveChanges();
                result = BulkResult.Done(result.Message, e.PromotionTestId);
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, EntryIndex))
        {
            return BulkResult.Fail("One of these athletes was just added from another workstation. Refresh and try again.");
        }
        return result;
    }

    public BulkResult AddParticipants(Guid testId, IReadOnlyList<PromotionPick> picks)
    {
        if (DenyManagerWrite(Features.PromotionTests, "add athletes to a promotion test") is { } denied) return BulkResult.Fail(denied.Errors);
        if (picks.Count == 0) return BulkResult.Fail("Pick at least one athlete.");
        var lookups = LoadLookups();
        BulkResult result = BulkResult.Fail("The athletes could not be added. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                if (LockOpen(db, testId, out var e) is { } problem) { result = BulkResult.Fail(problem); return false; }
                result = Enlist(db, e!, picks, lookups);
                if (!result.Succeeded) return false;
                db.SaveChanges();
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, EntryIndex))
        {
            return BulkResult.Fail("One of these athletes was just added from another workstation. Refresh and try again.");
        }
        return result;
    }

    /// <summary>Validates every pick (all-or-nothing) and adds the entries with their fees. Caller saves.</summary>
    private BulkResult Enlist(BranchDbContext db, PromotionTestEvent e, IReadOnlyList<PromotionPick> picks, TenantLookups lookups)
    {
        var standings = PromotionStanding.Load(db, lookups).ToDictionary(s => s.Athlete.AthleteId);
        var existing = db.PromotionTestParticipants.Include(p => p.FeeCharge).Where(p => p.PromotionTestId == e.PromotionTestId).ToList()
            .ToDictionary(p => p.AthleteId);
        var refused = new List<(Guid, string, string)>();
        var accepted = new List<(PromotionStanding Standing, string? Reason)>();
        var seen = new HashSet<Guid>();
        foreach (var pick in picks)
        {
            if (!standings.TryGetValue(pick.AthleteId, out var s)) { refused.Add((pick.AthleteId, "Athlete", "not found")); continue; }
            var name = s.Athlete.FullName;
            var reason = Clean(pick.Reason);
            if (!seen.Add(pick.AthleteId)) refused.Add((pick.AthleteId, name, "picked twice"));
            else if (existing.TryGetValue(pick.AthleteId, out var row) && row.Result != PromotionResults.Withdrawn) refused.Add((pick.AthleteId, name, "already in this test"));
            else if (Blocked(s) is { } blocked) refused.Add((pick.AthleteId, name, blocked));
            else if (!s.HasEnoughSessions && reason is null) refused.Add((pick.AthleteId, name, $"{s.Progress} sessions: a reason is required to add this athlete"));
            else if (reason is { Length: > 500 }) refused.Add((pick.AthleteId, name, "the reason is longer than 500 characters"));
            else accepted.Add((s, s.HasEnoughSessions ? null : reason));
        }
        if (refused.Count > 0) return BulkResult.Refuse(refused, "Nothing was saved. Please check these athletes:");

        var refunded = EventFees.Refunded(db, existing.Values.Where(p => p.FeeChargeId is not null).Select(p => p.FeeChargeId!.Value).ToList());
        var due = e.PaymentDueDate ?? e.EventDate;
        foreach (var (s, reason) in accepted)
        {
            // A withdrawn athlete's row is reused, so "withdraw then add again" stays one entry. A fee
            // they already paid (and wasn't given back) still counts: they aren't charged twice.
            if (!existing.TryGetValue(s.Athlete.AthleteId, out var p))
            {
                p = new PromotionTestParticipant { PromotionTestId = e.PromotionTestId, AthleteId = s.Athlete.AthleteId };
                db.PromotionTestParticipants.Add(p);
            }
            var keepsFee = p.FeeCharge is { Status: ChargeStatuses.Paid } c && !refunded.Contains(c.ChargeId);
            if (!keepsFee) p.FeeChargeId = EventFees.Raise(db, s.Athlete.AthleteId, ChargeTypes.PromotionTest, e.FeeAmount, due, e.Name, e.PromotionTestId)?.ChargeId;
            p.FromBeltRankId = s.Athlete.BeltRankId;
            p.TargetBeltRankId = s.Next!.BeltRankId;
            p.SessionsAtEnlist = s.Sessions;
            p.RequiredAtEnlist = s.Required;
            p.ExceptionReason = reason;
            p.UnpaidAllowedBy = null;
            p.UnpaidReason = null;
            p.Result = PromotionResults.Pending;
            p.ResultNotes = null;
            p.ResultBy = null;
            p.ResultAt = null;
        }
        Audit(db, AuditActions.EventEnlist, nameof(PromotionTestEvent), e.PromotionTestId,
            $"\"{e.Name}\": {accepted.Count} athlete(s) enlisted: " +
            string.Join(", ", accepted.Select(a => a.Standing.Athlete.FullName + (a.Reason is null ? "" : $" (exception, {a.Standing.Progress}: {a.Reason})"))));
        var fees = e.FeeAmount > 0 ? $" One unpaid fee of {AppClock.FormatMoney(e.FeeAmount)} was raised per athlete." : "";
        return BulkResult.Done($"{accepted.Count} athlete(s) enlisted.{fees}", e.PromotionTestId);
    }

    public OperationResult Update(PromotionTestFormModel m)
    {
        if (DenyManagerWrite(Features.PromotionTests, "change a promotion test") is { } denied) return denied;
        if (m.PromotionTestId is not { } id) return OperationResult.Fail("Promotion test not found.");
        OperationResult result = OperationResult.Fail("The test could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            if (LockOpen(db, id, out var e) is { } problem) { result = OperationResult.Fail(problem); return false; }
            // A test whose date has passed keeps it; any new date must be today or later.
            var errors = Validate(m, isNew: m.EventDate != e!.EventDate);
            if (errors.Count > 0) { result = OperationResult.Fail(errors); return false; }
            var changes = new List<string>();
            void Change(string what, string before, string after) { if (before != after) changes.Add($"{what} {before} → {after}"); }
            Change("Name", e.Name, CleanRequired(m.Name));
            Change("When", EventFees.When(e.EventDate, e.StartTime), EventFees.When(m.EventDate, m.StartTime));
            Change("Venue", e.Venue ?? "—", Clean(m.Venue) ?? "—");
            Change("Fee", AppClock.FormatMoney(e.FeeAmount), AppClock.FormatMoney(m.FeeAmount));
            Change("Payment due", AppClock.FormatDate(e.PaymentDueDate ?? e.EventDate), AppClock.FormatDate(m.PaymentDueDate ?? m.EventDate));

            var entries = db.PromotionTestParticipants.Include(p => p.FeeCharge)
                .Where(p => p.PromotionTestId == id && p.Result != PromotionResults.Withdrawn).ToList();
            var due = m.PaymentDueDate ?? m.EventDate;
            if (m.FeeAmount != e.FeeAmount)
            {
                var refunded = EventFees.Refunded(db, entries.Where(p => p.FeeChargeId is not null).Select(p => p.FeeChargeId!.Value).ToList());
                if (EventFees.ChangeFee(db, entries.Select(p => (p.FeeCharge, p.AthleteId, (Action<Guid?>)(c => p.FeeChargeId = c))),
                        ChargeTypes.PromotionTest, m.FeeAmount, due, CleanRequired(m.Name), e.PromotionTestId, refunded) is { } refusedFee)
                {
                    result = OperationResult.Fail(refusedFee);
                    return false;
                }
            }
            Copy(m, e);
            foreach (var charge in entries.Select(p => p.FeeCharge).Where(c => c is { Status: ChargeStatuses.Unpaid }))
            {
                charge!.DueDate = due;
                charge.Description = EventFees.Describe(ChargeTypes.PromotionTest, e.Name);
            }
            if (changes.Count > 0) Audit(db, AuditActions.EventUpdate, nameof(PromotionTestEvent), id, $"\"{e.Name}\": {string.Join("; ", changes)}");
            db.SaveChanges();
            result = OperationResult.Ok();
            return true;
        });
        return result;
    }

    // ------------------------------------------------------------------ one entry

    /// <summary>
    /// Takes an athlete off the test before it starts. An unpaid fee is cancelled; a paid one stays
    /// with the club unless an Admin refunds it (now, or later from this screen while the test
    /// hasn't started).
    /// </summary>
    public OperationResult Withdraw(Guid participantId, string reason, bool refund = false, string? refundMethod = null)
    {
        if (DenyManagerWrite(Features.PromotionTests, "withdraw an athlete") is { } denied) return denied;
        if (refund && Deny(UserRoles.Admin, "refund a payment") is { } noRefund) return noRefund;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to withdraw an athlete.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        OperationResult result = OperationResult.Fail("The change could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            var testId = db.PromotionTestParticipants.AsNoTracking().Where(p => p.ParticipantId == participantId).Select(p => p.PromotionTestId).FirstOrDefault();
            if (LockOpen(db, testId, out var e) is { } problem) { result = OperationResult.Fail(problem); return false; }
            if (EventRules.HasCommenced(e!.EventDate, e.StartTime, AppClock.ToLocal(AppClock.UtcNow)))
            {
                result = OperationResult.Fail("The test has started. Record the athlete as Absent instead.");
                return false;
            }
            var entry = db.PromotionTestParticipants.Include(p => p.Athlete).Include(p => p.FeeCharge).First(p => p.ParticipantId == participantId);
            if (entry.Result != PromotionResults.Pending) { result = OperationResult.Fail($"This athlete is already {entry.Result.ToLowerInvariant()}."); return false; }
            entry.Result = PromotionResults.Withdrawn;
            entry.ResultNotes = why.Length > 500 ? why[..500] : why;
            entry.ResultBy = Session.UserId;
            entry.ResultAt = AppClock.UtcNow;
            var money = EventFees.VoidIfUnpaid(entry.FeeCharge) ? "unpaid fee cancelled" : entry.FeeCharge is { Status: ChargeStatuses.Paid } ? "fee stays paid" : "no fee";
            if (refund)
            {
                if (RefundService.Add(db, Session, entry.FeeChargeId, RefundKinds.EventWithdrawal, refundMethod, why, out var refundedText) is { } refundProblem)
                {
                    result = OperationResult.Fail(refundProblem);
                    return false;
                }
                money = refundedText;
            }
            Audit(db, AuditActions.EventWithdraw, nameof(PromotionTestParticipant), participantId, $"{entry.Athlete!.FullName} withdrawn from \"{e.Name}\" ({money}): {why}");
            db.SaveChanges();
            result = OperationResult.Ok();
            return true;
        });
        return result;
    }

    /// <summary>
    /// Admin: the athlete takes the test for free, or (after the test) an unpaid fee is written off, e.g. an
    /// athlete who didn't come. The unpaid charge becomes Void and the entry shows Waived.
    /// </summary>
    public OperationResult Waive(Guid participantId, string reason)
    {
        if (DenyManagerWrite(Features.PromotionTests, "waive a fee") is { } denied) return denied;
        if (Deny(UserRoles.Admin, "waive a fee") is { } notAdmin) return notAdmin;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to waive a fee.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        var entry = db.PromotionTestParticipants.Include(p => p.Athlete).Include(p => p.PromotionTest).Include(p => p.FeeCharge)
            .FirstOrDefault(p => p.ParticipantId == participantId);
        if (entry is null) return OperationResult.Fail("Entry not found.");
        if (entry.PromotionTest!.Status == PromotionTestStatuses.Cancelled || entry.Result == PromotionResults.Withdrawn) return OperationResult.Fail("Only the fee of an athlete still on the test can be waived.");
        if (!EventFees.VoidIfUnpaid(entry.FeeCharge)) return OperationResult.Fail("Only an unpaid fee can be waived.");
        Audit(db, AuditActions.FeeWaive, nameof(Charge), entry.FeeChargeId!.Value,
            $"{entry.Athlete!.FullName}, \"{entry.PromotionTest.Name}\", {AppClock.FormatMoney(entry.FeeCharge!.Amount)}: {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Manager: these unpaid athletes may get a result anyway (written reason, audited).</summary>
    public BulkResult AllowUnpaid(Guid testId, IReadOnlyList<Guid> participantIds, string reason)
    {
        if (DenyManagerWrite(Features.PromotionTests, "allow an unpaid athlete") is { } denied) return BulkResult.Fail(denied.Errors);
        if (Clean(reason) is not { } why) return BulkResult.Fail("A reason is required to let an unpaid athlete be tested.");
        if (InputRules.Reason(why) is { } badReason) return BulkResult.Fail(badReason);
        if (why.Length > 500) return BulkResult.Fail("Reason: at most 500 characters.");
        using var db = Databases.Branch();
        var e = db.PromotionTestEvents.AsNoTracking().FirstOrDefault(x => x.PromotionTestId == testId);
        if (e is not { Status: PromotionTestStatuses.Open }) return BulkResult.Fail("This test is not open.");
        var entries = db.PromotionTestParticipants.Include(p => p.Athlete).Include(p => p.FeeCharge)
            .Where(p => p.PromotionTestId == testId).WhereIn(p => p.ParticipantId, participantIds).ToList();
        if (entries.Count == 0) return BulkResult.Fail("Pick at least one athlete.");
        var refused = entries.Where(p => p.Result == PromotionResults.Withdrawn || p.FeeCharge is not { Status: ChargeStatuses.Unpaid })
            .Select(p => (p.ParticipantId, p.Athlete!.FullName, "owes nothing")).ToList();
        if (refused.Count > 0) return BulkResult.Refuse(refused, "Nothing was saved:");
        foreach (var p in entries)
        {
            p.UnpaidAllowedBy = Session.UserId;
            p.UnpaidReason = why;
        }
        Audit(db, AuditActions.UnpaidAllowed, nameof(PromotionTestEvent), testId,
            $"\"{e.Name}\": {string.Join(", ", entries.Select(p => p.Athlete!.FullName))} may be tested unpaid: {why}");
        db.SaveChanges();
        return BulkResult.Done($"{entries.Count} athlete(s) may be tested without payment.", testId);
    }

    // ------------------------------------------------------------------ results

    /// <summary>
    /// Records everyone's result in one save and completes the test. All-or-nothing: every
    /// participant needs a result; an unpaid athlete needs a Manager's reason to pass or fail; a
    /// passed athlete's belt must still be the one they enlisted with. The event row is locked,
    /// so two Managers can't finalize it twice.
    /// </summary>
    public BulkResult RecordResults(Guid testId, IReadOnlyList<TestResultInput> results)
    {
        if (DenyManagerWrite(Features.PromotionTests, "record test results") is { } denied) return BulkResult.Fail(denied.Errors);
        var lookups = LoadLookups();
        BulkResult outcome = BulkResult.Fail("The results could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            if (LockOpen(db, testId, out var e) is { } problem) { outcome = BulkResult.Fail(problem); return false; }
            if (e!.EventDate > AppClock.Today) { outcome = BulkResult.Fail($"Results can be recorded on or after the test date ({AppClock.FormatDate(e.EventDate)})."); return false; }
            var entries = db.PromotionTestParticipants.Include(p => p.Athlete).Include(p => p.FeeCharge)
                .Where(p => p.PromotionTestId == testId && p.Result != PromotionResults.Withdrawn).ToList();
            if (entries.Count == 0) { outcome = BulkResult.Fail("This test has no participants."); return false; }
            var inputs = results.GroupBy(r => r.ParticipantId).ToDictionary(g => g.Key, g => g.Last());
            var refused = new List<(Guid, string, string)>();
            var left = MembershipLedger.Cancelled(db, lookups, entries.Select(p => p.AthleteId).ToList());
            foreach (var p in entries)
            {
                var name = p.Athlete!.FullName;
                if (!inputs.TryGetValue(p.ParticipantId, out var r) || !PromotionResults.Recordable.Contains(r.Result)) { refused.Add((p.ParticipantId, name, "no result chosen")); continue; }
                if (r.Result == PromotionResults.Absent) continue;
                if (MembershipLedger.EventBlock(p.Athlete, left) is { } block) { refused.Add((p.ParticipantId, name, block + " (or record Absent)")); continue; }
                if (p.FeeCharge is { Status: ChargeStatuses.Unpaid } && p.UnpaidAllowedBy is null && Clean(r.UnpaidReason) is null)
                    refused.Add((p.ParticipantId, name, $"the fee of {AppClock.FormatMoney(p.FeeCharge.Amount)} is unpaid: collect it, or give a reason to allow it"));
                else if (r.Result == PromotionResults.Passed && p.Athlete.BeltRankId != p.FromBeltRankId)
                    refused.Add((p.ParticipantId, name, $"the belt changed since enlisting (now {lookups.BeltRankName(p.Athlete.BeltRankId)}, enlisted as {lookups.BeltRankName(p.FromBeltRankId)}): record another result, or have an Admin correct the belt first"));
            }
            if (refused.Count > 0) { outcome = BulkResult.Refuse(refused, "Nothing was saved. Please check these athletes:"); return false; }

            var sessions = SessionCounter.Count(db, entries.Select(p => p.Athlete!));
            int passed = 0, failed = 0, absent = 0, emails = 0;
            foreach (var p in entries)
            {
                var r = inputs[p.ParticipantId];
                p.Result = r.Result;
                p.ResultNotes = Clean(r.Notes) is { } n ? (n.Length > 500 ? n[..500] : n) : null;
                p.ResultBy = Session.UserId;
                p.ResultAt = AppClock.UtcNow;
                if (r.Result == PromotionResults.Absent) { absent++; continue; }
                if (p.FeeCharge is { Status: ChargeStatuses.Unpaid } && p.UnpaidAllowedBy is null && Clean(r.UnpaidReason) is { } allow)
                {
                    p.UnpaidAllowedBy = Session.UserId;
                    p.UnpaidReason = allow.Length > 500 ? allow[..500] : allow;
                    Audit(db, AuditActions.UnpaidAllowed, nameof(PromotionTestParticipant), p.ParticipantId, $"{p.Athlete!.FullName}, \"{e.Name}\": {allow}");
                }
                if (r.Result == PromotionResults.Failed)
                {
                    failed++;
                    emails += EmailAutomationService.OnPromotionResult(db, Session, p.Athlete!, e, p, lookups, passed: false);
                    continue;
                }
                passed++;
                Promote(db, e, p, sessions[p.AthleteId], lookups);
                emails += EmailAutomationService.OnPromotionResult(db, Session, p.Athlete!, e, p, lookups, passed: true);
            }
            e.Status = PromotionTestStatuses.Completed;
            e.CompletedBy = Session.UserId;
            e.CompletedAt = AppClock.UtcNow;
            Audit(db, AuditActions.TestResults, nameof(PromotionTestEvent), testId, $"\"{e.Name}\": {passed} passed, {failed} failed, {absent} absent");
            db.SaveChanges();
            outcome = BulkResult.Done($"{passed} passed, {failed} failed, {absent} absent." +
                                      (emails > 0 ? $" {emails} email draft(s) are waiting in Leads → Emails." : ""), testId);
            return true;
        });
        return outcome;
    }

    /// <summary>The pass itself: belt, promotion date, promotion record and audit (caller saves).</summary>
    private void Promote(BranchDbContext db, PromotionTestEvent e, PromotionTestParticipant p, int sessions, TenantLookups lookups)
    {
        var athlete = p.Athlete!;
        var record = new BeltPromotionRecord
        {
            AthleteId = athlete.AthleteId,
            FromBeltRankId = p.FromBeltRankId,
            ToBeltRankId = p.TargetBeltRankId,
            PromotionDate = e.EventDate,
            RecordedBy = Session.UserId,
            PromotionTestId = e.PromotionTestId,
            SessionsCompleted = sessions
        };
        db.BeltPromotionRecords.Add(record);
        p.PromotionId = record.PromotionId;
        athlete.BeltRankId = p.TargetBeltRankId;
        athlete.LastPromotionDate = e.EventDate;
        Audit(db, AuditActions.Promotion, nameof(Athlete), athlete.AthleteId,
            $"{athlete.FullName}: {lookups.BeltRankName(p.FromBeltRankId)} → {lookups.BeltRankName(p.TargetBeltRankId)} at \"{e.Name}\", {sessions} session(s)");
    }

    /// <summary>
    /// Admin: a result was recorded wrongly. Passed → Failed/Absent takes the promotion back, only if
    /// it is the athlete's latest and the belt is still the one it gave. Failed/Absent → Passed applies
    /// the promotion, only if the belt is still the one enlisted with. The records are kept.
    /// </summary>
    public OperationResult CorrectResult(Guid participantId, string newResult, string reason)
    {
        if (DenyManagerWrite(Features.PromotionTests, "correct a test result") is { } denied) return denied;
        if (Deny(UserRoles.Admin, "correct a test result") is { } notAdmin) return notAdmin;
        if (!PromotionResults.Recordable.Contains(newResult)) return OperationResult.Fail("Choose Passed, Failed or Absent.");
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to correct a result.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        var lookups = LoadLookups();
        OperationResult result = OperationResult.Fail("The correction could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            var p = db.PromotionTestParticipants.Include(x => x.Athlete).Include(x => x.PromotionTest).Include(x => x.Promotion)
                .FirstOrDefault(x => x.ParticipantId == participantId);
            if (p is null) { result = OperationResult.Fail("Entry not found."); return false; }
            var e = p.PromotionTest!;
            if (e.Status != PromotionTestStatuses.Completed || !PromotionResults.Recordable.Contains(p.Result))
            {
                result = OperationResult.Fail("Only a recorded result of a completed test can be corrected.");
                return false;
            }
            if (p.Result == newResult) { result = OperationResult.Fail($"The result is already {newResult}."); return false; }
            var athlete = p.Athlete!;
            var before = p.Result;
            if (before == PromotionResults.Passed)
            {
                var promotions = db.BeltPromotionRecords.Where(r => r.AthleteId == athlete.AthleteId && !r.IsReversed).ToList();
                var latest = promotions.OrderByDescending(r => r.PromotionDate).ThenByDescending(r => r.CreatedAt).FirstOrDefault();
                if (p.Promotion is null || latest?.PromotionId != p.PromotionId || athlete.BeltRankId != p.TargetBeltRankId)
                {
                    result = OperationResult.Fail($"{athlete.FullName} has a later promotion or belt change, so this pass can't be taken back.");
                    return false;
                }
                athlete.BeltRankId = p.FromBeltRankId;
                athlete.LastPromotionDate = promotions.Where(r => r.PromotionId != p.PromotionId)
                    .OrderByDescending(r => r.PromotionDate).Select(r => (DateOnly?)r.PromotionDate).FirstOrDefault();
                p.Promotion.IsReversed = true;
                p.Promotion.ReversedBy = Session.UserId;
                p.Promotion.ReverseReason = why.Length > 500 ? why[..500] : why;
                p.PromotionId = null;
            }
            else if (newResult == PromotionResults.Passed)
            {
                if (athlete.BeltRankId != p.FromBeltRankId)
                {
                    result = OperationResult.Fail($"{athlete.FullName} is now {lookups.BeltRankName(athlete.BeltRankId)}, not {lookups.BeltRankName(p.FromBeltRankId)}, so the promotion can't be applied.");
                    return false;
                }
                Promote(db, e, p, p.SessionsAtEnlist, lookups);
            }
            p.Result = newResult;
            p.ResultNotes = ("Corrected: " + why) is var note && note.Length > 500 ? note[..500] : note;
            p.ResultBy = Session.UserId;
            p.ResultAt = AppClock.UtcNow;
            Audit(db, AuditActions.ResultCorrect, nameof(PromotionTestParticipant), participantId, $"{athlete.FullName}, \"{e.Name}\": {before} → {newResult}. {why}");
            db.SaveChanges();
            result = OperationResult.Ok();
            return true;
        });
        return result;
    }

    /// <summary>
    /// Cancels an open test: unpaid fees are cancelled; paid ones are listed for an Admin to refund.
    /// Once its start has passed, only an Admin can say it did not take place.
    /// </summary>
    public BulkResult Cancel(Guid testId, string reason)
    {
        if (DenyManagerWrite(Features.PromotionTests, "cancel a promotion test") is { } denied) return BulkResult.Fail(denied.Errors);
        if (Clean(reason) is not { } why) return BulkResult.Fail("A reason is required to cancel a test.");
        if (InputRules.Reason(why) is { } badReason) return BulkResult.Fail(badReason);
        BulkResult outcome = BulkResult.Fail("The test could not be cancelled. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            if (LockOpen(db, testId, out var e) is { } problem) { outcome = BulkResult.Fail(problem); return false; }
            if (EventFees.TooLateToCancel(e!.EventDate, "test") is { } tooLate) { outcome = BulkResult.Fail(tooLate + " Record the results instead (Absent for anyone who didn't come)."); return false; }
            if (EventRules.HasCommenced(e.EventDate, e.StartTime, AppClock.ToLocal(AppClock.UtcNow))
                && Deny(UserRoles.Admin, "cancel a test after its start time (it did not take place)") is { } late)
            {
                outcome = BulkResult.Fail(late.Errors);
                return false;
            }
            var entries = db.PromotionTestParticipants.Include(p => p.FeeCharge).Where(p => p.PromotionTestId == testId && p.Result != PromotionResults.Withdrawn).ToList();
            var cancelledFees = entries.Count(p => EventFees.VoidIfUnpaid(p.FeeCharge));
            var paid = entries.Count(p => p.FeeCharge is { Status: ChargeStatuses.Paid });
            e.Status = PromotionTestStatuses.Cancelled;
            e.CancelledBy = Session.UserId;
            e.CancelReason = why.Length > 500 ? why[..500] : why;
            Audit(db, AuditActions.EventCancel, nameof(PromotionTestEvent), testId,
                $"\"{e.Name}\" cancelled ({cancelledFees} unpaid fee(s) cancelled, {paid} paid): {why}");
            db.SaveChanges();
            outcome = BulkResult.Done($"Test cancelled. {cancelledFees} unpaid fee(s) cancelled." +
                                      (paid > 0 ? $" {paid} athlete(s) already paid: an Admin can refund them from this screen." : ""), testId);
            return true;
        });
        return outcome;
    }

    /// <summary>The participant list for PDF / Excel (internal: it shows payment and results).</summary>
    public OperationResult<TestListDocument> ListDocument(Guid testId)
    {
        var detail = Get(testId);
        if (!detail.Succeeded) return OperationResult<TestListDocument>.Fail(detail.Errors);
        var d = detail.Value!;
        var number = 0;
        return OperationResult<TestListDocument>.Ok(new TestListDocument
        {
            Club = Session.CompanyName, Branch = Session.BranchName, Event = d.Form.Name, Date = d.When, Venue = d.Form.Venue ?? "",
            Status = PromotionTestStatuses.Label(d.Status), PreparedBy = Session.FullName, PreparedOn = AppClock.FormatDateTime(AppClock.UtcNow),
            Rows = d.Participants.Where(p => p.IsActive || d.Status == PromotionTestStatuses.Cancelled)
                .Select(p => new TestListRow(++number, p.Athlete, p.FromBelt, p.TargetBelt, p.Sessions, p.Payment, p.Result)).ToList(),
            FileName = EventFees.SafeFileName($"{Session.CompanyName}-{d.Form.Name}-Participants-{d.Form.EventDate:yyyyMMdd}")
        });
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Locks the test row until commit and checks it is open. Returns the problem, if any.</summary>
    private static string? LockOpen(BranchDbContext db, Guid testId, out PromotionTestEvent? e)
    {
        db.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM PromotionTestEvents WITH (UPDLOCK, HOLDLOCK) WHERE PromotionTestId = {0}", testId);
        e = db.PromotionTestEvents.FirstOrDefault(x => x.PromotionTestId == testId);
        return e switch
        {
            null => "Promotion test not found.",
            { Status: PromotionTestStatuses.Completed } => "The results of this test were already recorded.",
            { Status: PromotionTestStatuses.Cancelled } => "This test was cancelled.",
            _ => null
        };
    }

    private static List<string> Validate(PromotionTestFormModel m, bool isNew)
    {
        var errors = new List<string>();
        var name = CleanRequired(m.Name);
        errors.AddIf(InputRules.Title(name, "Name", 150));
        if (m.EventDate == default) errors.Add("Date is required.");
        else if (isNew && m.EventDate < AppClock.Today) errors.Add("The test date can't be in the past.");
        if (m.PaymentDueDate > m.EventDate) errors.Add("Payment due date: on or before the test date.");
        else if (isNew && m.PaymentDueDate < AppClock.Today) errors.Add("Payment due date can't be in the past.");
        if (m.FeeAmount < 0 || m.FeeAmount > MaxFee) errors.Add("Fee: ₱0 (free) to ₱1,000,000.");
        errors.AddIf(InputRules.Address(m.Venue, "Venue", 200));
        errors.AddIf(InputRules.Text(m.Notes, "Notes", 1000));
        return errors;
    }

    private static void Copy(PromotionTestFormModel m, PromotionTestEvent e)
    {
        e.Name = CleanRequired(m.Name);
        e.EventDate = m.EventDate;
        e.StartTime = m.StartTime;
        e.Venue = Clean(m.Venue);
        e.FeeAmount = Math.Round(m.FeeAmount, 2);
        e.PaymentDueDate = m.PaymentDueDate;
        e.Notes = Clean(m.Notes);
    }

    private static PromotionTestFormModel ToForm(PromotionTestEvent e) => new()
    {
        PromotionTestId = e.PromotionTestId, Name = e.Name, EventDate = e.EventDate, StartTime = e.StartTime, Venue = e.Venue,
        FeeAmount = e.FeeAmount, PaymentDueDate = e.PaymentDueDate, Notes = e.Notes
    };
}
