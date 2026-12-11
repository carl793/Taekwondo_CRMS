using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Event fees (promotion tests, tournaments): enlisting raises ONE charge per entry, linked by the
/// entry's FeeChargeId, and that charge is the only source of payment truth. Nothing about
/// payment is copied to the event, so the event screens can never disagree with Payments.
/// </summary>
internal static class EventFees
{
    /// <summary>"Tournament: Davao Open" (what Payments, receipts and audit show).</summary>
    public static string Describe(string chargeType, string eventName)
    {
        var text = $"{(chargeType == ChargeTypes.Tournament ? "Tournament" : "Promotion test")}: {eventName}";
        return text.Length > 200 ? text[..200] : text;
    }

    /// <summary>The entry's unpaid charge, or null for a free event. The charge keeps its event for good.</summary>
    public static Charge? Raise(BranchDbContext db, Guid athleteId, string chargeType, decimal fee, DateOnly due, string eventName, Guid eventId)
    {
        if (fee <= 0) return null;
        var charge = new Charge
        {
            AthleteId = athleteId,
            ChargeType = chargeType,
            Amount = fee,
            StandardPrice = fee,      // the event sets its own price: not a "price change"
            DueDate = due < AppClock.Today ? AppClock.Today : due,
            Description = Describe(chargeType, eventName),
            Status = ChargeStatuses.Unpaid,
            PromotionTestId = chargeType == ChargeTypes.PromotionTest ? eventId : null,
            TournamentId = chargeType == ChargeTypes.Tournament ? eventId : null
        };
        db.Charges.Add(charge);
        return charge;
    }

    /// <summary>The charges whose payment was given back.</summary>
    public static HashSet<Guid> Refunded(BranchDbContext db, IReadOnlyCollection<Guid> chargeIds) =>
        chargeIds.Count == 0 ? [] : db.Refunds.AsNoTracking()
            .Where(r => !r.Payment!.IsVoided).WhereIn(r => r.Payment!.ChargeId, chargeIds)
            .Select(r => r.Payment!.ChargeId).ToHashSet();

    /// <summary>Voids the entry's charge if it is still unpaid. Returns true when it did.</summary>
    public static bool VoidIfUnpaid(Charge? charge)
    {
        if (charge is not { Status: ChargeStatuses.Unpaid }) return false;
        charge.Status = ChargeStatuses.Void;
        return true;
    }

    /// <summary>One entry's fee, for the totals.</summary>
    public sealed record Line(Charge? Charge, bool Active, string State, bool CanRefund);

    /// <summary>
    /// Fees of this event that no entry points to any more (an athlete refunded, then added again with a
    /// new fee): still part of the event's money, so its totals keep the refund.
    /// </summary>
    public static List<Line> Earlier(BranchDbContext db, IReadOnlyCollection<Guid> current, Guid? testId, Guid? tournamentId, DateOnly today)
    {
        // The event's own fees (tens of rows); the entries' current fees are left out here, not sent to SQL Server as a list.
        var currentFees = current.ToHashSet();
        var earlier = db.Charges.AsNoTracking()
            .Where(c => (testId != null && c.PromotionTestId == testId) || (tournamentId != null && c.TournamentId == tournamentId))
            .Where(c => c.Status != ChargeStatuses.Void).ToList()
            .Where(c => !currentFees.Contains(c.ChargeId)).ToList();
        var refunded = Refunded(db, earlier.Select(c => c.ChargeId).ToList());
        return earlier.Select(c => new Line(c, false, EventRules.FeeState(c, refunded.Contains(c.ChargeId), false, today), false)).ToList();
    }

    public static EventMoney Summarize(IReadOnlyCollection<Line> lines) => new()
    {
        Active = lines.Count(l => l.Active),
        Settled = lines.Count(l => l.Active && EventRules.IsSettled(l.State)),
        Owed = lines.Count(l => l.Active && EventRules.IsOwed(l.State)),
        Collected = lines.Where(l => l.State == EventFeeStates.Paid).Sum(l => l.Charge!.Amount),
        Outstanding = lines.Where(l => l.Active && EventRules.IsOwed(l.State)).Sum(l => l.Charge!.Amount),
        Refunded = lines.Where(l => l.State == EventFeeStates.Refunded).Sum(l => l.Charge!.Amount),
        Refundable = lines.Count(l => l.CanRefund)
    };

    /// <summary>
    /// A changed event fee: refused once anyone has paid; unpaid charges are updated, a free event
    /// that gets a fee charges its entries, and a fee set to 0 cancels the unpaid charges.
    /// </summary>
    public static string? ChangeFee(BranchDbContext db, IEnumerable<(Charge? Charge, Guid AthleteId, Action<Guid?> Link)> entries,
        string chargeType, decimal newFee, DateOnly due, string eventName, Guid eventId, IReadOnlySet<Guid> refunded)
    {
        var list = entries.ToList();
        var paid = list.Count(e => e.Charge is { Status: ChargeStatuses.Paid } c && !refunded.Contains(c.ChargeId));
        if (paid > 0) return $"The fee can't be changed any more: {paid} athlete(s) already paid it.";
        foreach (var (charge, athleteId, link) in list)
        {
            if (charge is { Status: ChargeStatuses.Unpaid })
            {
                if (newFee > 0) charge.Amount = newFee;
                else
                {
                    charge.Status = ChargeStatuses.Void;
                    link(null);
                }
                charge.StandardPrice = charge.Amount;
            }
            else if (charge is null && newFee > 0)
                link(Raise(db, athleteId, chargeType, newFee, due, eventName, eventId)!.ChargeId);
        }
        return null;
    }

    /// <summary>Events may be cancelled as "did not take place" until this many days after their date.</summary>
    public const int CancelGraceDays = 3;

    /// <summary>Why the event can't be cancelled any more, or null.</summary>
    public static string? TooLateToCancel(DateOnly eventDate, string what) =>
        AppClock.Today > eventDate.AddDays(CancelGraceDays)
            ? $"This {what} was on {AppClock.FormatDate(eventDate)}. It can be cancelled (as not taking place) until {CancelGraceDays} days after its date, so it can't be cancelled any more."
            : null;

    /// <summary>"10:30 AM" etc. for the event header.</summary>
    public static string When(DateOnly date, TimeOnly? start) =>
        AppClock.FormatDate(date) + (start is { } t ? $", {t:h:mm tt}" : "");

    public static string SafeFileName(string text)
    {
        var bad = Path.GetInvalidFileNameChars();
        var clean = new string(text.Select(c => bad.Contains(c) || char.IsControl(c) ? '-' : c == ' ' ? '_' : c).ToArray());
        return clean.Trim('-', '_', '.');
    }
}

/// <summary>One open test or tournament entry of an athlete.</summary>
internal sealed class OpenEntry
{
    public PromotionTestParticipant? Test { get; init; }
    public TournamentRoster? Roster { get; init; }
    public Charge? Fee => Test?.FeeCharge ?? Roster?.FeeCharge;
    public string Name => Test is not null ? $"promotion test \"{Test.PromotionTest!.Name}\"" : $"tournament \"{Roster!.Tournament!.Name}\"";
    private DateOnly Date => Test?.PromotionTest!.EventDate ?? Roster!.Tournament!.EventDate;
    private TimeOnly? Start => Test is not null ? Test.PromotionTest!.StartTime : Roster!.Tournament!.StartTime;
    private bool Submitted => Roster?.Tournament!.Status == TournamentStatuses.Submitted;
    public string Outcome { get; private set; } = "";

    public bool HasCommenced(DateTime localNow) => EventRules.HasCommenced(Date, Start, localNow);

    public string Describe(DateTime localNow)
    {
        var fee = Fee switch
        {
            null => "no fee",
            { Status: ChargeStatuses.Paid } c => $"fee paid {AppClock.FormatMoney(c.Amount)}",
            { Status: ChargeStatuses.Unpaid } c => $"fee unpaid {AppClock.FormatMoney(c.Amount)}",
            _ => "fee settled"
        };
        var text = $"{char.ToUpperInvariant(Name[0])}{Name[1..]}, {AppClock.FormatDate(Date)}: {fee}";
        if (HasCommenced(localNow)) text += " (already started: left as it is)";
        else if (Submitted) text += " (roster already submitted: export it again)";
        return text;
    }

    /// <summary>Takes the athlete off (caller saves): unpaid fee cancelled; a paid one refunded when asked.</summary>
    public string? Withdraw(BranchDbContext db, UserSession session, string why, bool refund, string? refundMethod)
    {
        var note = why.Length > 500 ? why[..500] : why;
        if (Test is { } p)
        {
            p.Result = PromotionResults.Withdrawn;
            p.ResultNotes = note;
            p.ResultBy = session.UserId;
            p.ResultAt = AppClock.UtcNow;
        }
        else Roster!.Status = RosterStatuses.Withdrawn;
        var money = EventFees.VoidIfUnpaid(Fee) ? "unpaid fee cancelled" : Fee is { Status: ChargeStatuses.Paid } ? "fee stays paid" : "no fee";
        if (refund && Fee is { Status: ChargeStatuses.Paid } paid && !EventFees.Refunded(db, [paid.ChargeId]).Contains(paid.ChargeId))
        {
            if (RefundService.Add(db, session, paid.ChargeId, RefundKinds.EventWithdrawal, refundMethod, why, out var text) is { } problem) return $"{Name}: {problem}";
            money = text;
        }
        Outcome = $"withdrawn from {Name} ({money}){(Submitted ? ", roster already submitted: export it again" : "")}";
        var details = $"{(Test?.Athlete ?? Roster!.Athlete)!.FullName} {Outcome}: {why}";
        db.AuditLogs.Add(new AuditLog
        {
            UserId = session.UserId, ActionType = AuditActions.EventWithdraw,
            EntityAffected = Test is not null ? nameof(PromotionTestParticipant) : nameof(TournamentRoster),
            EntityId = Test?.ParticipantId ?? Roster!.RosterId,
            Details = details.Length > 1000 ? details[..1000] : details, Timestamp = AppClock.UtcNow
        });
        return null;
    }
}

internal static class EventEntries
{
    /// <summary>The athlete's entries still waiting: pending in an open test, listed on an open or submitted roster.</summary>
    public static List<OpenEntry> Open(BranchDbContext db, Guid athleteId, bool tracking)
    {
        var tests = db.PromotionTestParticipants.Include(p => p.PromotionTest).Include(p => p.FeeCharge).Include(p => p.Athlete)
            .Where(p => p.AthleteId == athleteId && p.Result == PromotionResults.Pending && p.PromotionTest!.Status == PromotionTestStatuses.Open);
        var rosters = db.TournamentRosters.Include(r => r.Tournament).Include(r => r.FeeCharge).Include(r => r.Athlete)
            .Where(r => r.AthleteId == athleteId && r.Status == RosterStatuses.Listed
                        && (r.Tournament!.Status == TournamentStatuses.Open || r.Tournament.Status == TournamentStatuses.Submitted));
        if (!tracking) { tests = tests.AsNoTracking(); rosters = rosters.AsNoTracking(); }
        return [.. tests.ToList().Select(p => new OpenEntry { Test = p }), .. rosters.ToList().Select(r => new OpenEntry { Roster = r })];
    }
}
