using System.ComponentModel;
using NTA.DOMAIN.Common;

namespace NTA.APPLICATION.Models;

// ============================================================================ picking athletes

/// <summary>
/// One athlete in a one-to-many picker (promotion tests, tournament rosters). Which columns are
/// shown depends on the screen. Selection is kept by AthleteId, never by name.
/// </summary>
public sealed class AthletePickRow
{
    [Browsable(false)] public Guid AthleteId { get; init; }
    /// <summary>Meets every requirement; others can be added only with a reason (tests).</summary>
    [Browsable(false)] public bool IsEligible { get; init; }
    /// <summary>Why this athlete can't be added at all (e.g. already listed, no active membership).</summary>
    [Browsable(false)] public string? Blocked { get; init; }
    [Browsable(false)] public Guid BeltRankId { get; init; }
    [Browsable(false)] public string? AgeCategory { get; init; }

    public string Athlete { get; init; } = "";
    [DisplayName("Belt")] public string Belt { get; init; } = "";
    [DisplayName("Testing for")] public string NextBelt { get; init; } = "";
    public string Sessions { get; init; } = "";
    public string Gender { get; init; } = "";
    public string Age { get; init; } = "";
    public string Weight { get; init; } = "";
    public string Discipline { get; init; } = "";
    public string Division { get; init; } = "";
    public string Membership { get; init; } = "";
    public string Note { get; init; } = "";
}

/// <summary>An athlete picked for a promotion test. Reason = required without enough sessions.</summary>
public sealed record PromotionPick(Guid AthleteId, string? Reason = null);

/// <summary>An athlete picked for a tournament. Discipline null = the athlete's specialization.</summary>
public sealed record RosterPick(Guid AthleteId, string? Discipline = null);

// ============================================================================ promotion tests

public sealed class PromotionTestItem
{
    [Browsable(false)] public Guid PromotionTestId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";

    public string Test { get; init; } = "";
    public string Date { get; init; } = "";
    public string Athletes { get; init; } = "";
    public string Status { get; init; } = "";
}

public sealed class PromotionTestFormModel
{
    public Guid? PromotionTestId { get; set; }
    public string Name { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public string? Venue { get; set; }
    public decimal FeeAmount { get; set; }
    public DateOnly? PaymentDueDate { get; set; }
    public string? Notes { get; set; }
}

public sealed class PromotionTestDetail
{
    public PromotionTestFormModel Form { get; init; } = new();
    public string Status { get; init; } = "";
    public string When { get; init; } = "";
    public string CreatedBy { get; init; } = "";
    /// <summary>"Completed by … on …" or "Cancelled by …: reason".</summary>
    public string Outcome { get; init; } = "";
    public bool HasCommenced { get; init; }
    /// <summary>Results may be recorded from the event date on.</summary>
    public bool CanRecordResults { get; init; }
    public List<PromotionParticipantRow> Participants { get; init; } = new();
    public EventMoney Money { get; init; } = new();

    public bool IsOpen => Status == PromotionTestStatuses.Open;
    public bool IsCompleted => Status == PromotionTestStatuses.Completed;
}

public sealed class PromotionParticipantRow
{
    [Browsable(false)] public Guid ParticipantId { get; init; }
    [Browsable(false)] public Guid AthleteId { get; init; }
    [Browsable(false)] public Guid? FeeChargeId { get; init; }
    [Browsable(false)] public string ResultCode { get; init; } = "";
    /// <summary>Still taking part (not withdrawn, event not cancelled).</summary>
    [Browsable(false)] public bool IsActive { get; init; }
    [Browsable(false)] public bool IsOwed { get; init; }
    [Browsable(false)] public bool UnpaidAllowed { get; init; }
    [Browsable(false)] public bool CanRefund { get; init; }
    [Browsable(false)] public decimal Fee { get; init; }
    [Browsable(false)] public string FromBelt { get; init; } = "";
    [Browsable(false)] public string TargetBelt { get; init; } = "";

    public string Athlete { get; init; } = "";
    [DisplayName("Testing for")] public string Belts { get; init; } = "";
    public string Sessions { get; init; } = "";
    public string Payment { get; init; } = "";
    public string Result { get; init; } = "";
    public string Note { get; init; } = "";
}

/// <summary>One athlete's result. UnpaidReason = a Manager lets an unpaid athlete's result count.</summary>
public sealed record TestResultInput(Guid ParticipantId, string Result, string? Notes = null, string? UnpaidReason = null);

public sealed record TestResultSummary(int Passed, int Failed, int Absent, int EmailsDrafted);

// ============================================================================ tournaments

public sealed class TournamentItem
{
    [Browsable(false)] public Guid TournamentId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";

    public string Tournament { get; init; } = "";
    public string Date { get; init; } = "";
    public string Entries { get; init; } = "";
    public string Status { get; init; } = "";
}

public sealed class TournamentFormModel
{
    public Guid? TournamentId { get; set; }
    public string Name { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public string? Venue { get; set; }
    public string? Organizer { get; set; }
    public DateOnly? RegistrationDeadline { get; set; }
    public decimal FeeAmount { get; set; }
    public string? Notes { get; set; }
}

public sealed class TournamentDetail
{
    public TournamentFormModel Form { get; init; } = new();
    /// <summary>Stored status (Open, Submitted, Cancelled).</summary>
    public string Status { get; init; } = "";
    public string DisplayStatus { get; init; } = "";
    public string When { get; init; } = "";
    public string CreatedBy { get; init; } = "";
    public string Outcome { get; init; } = "";
    public bool HasCommenced { get; init; }
    public bool DeadlinePassed { get; init; }
    public List<RosterEntryRow> Entries { get; init; } = new();
    public EventMoney Money { get; init; } = new();

    public bool IsOpen => Status == TournamentStatuses.Open;
    public bool IsSubmitted => Status == TournamentStatuses.Submitted;
}

public sealed class RosterEntryRow
{
    [Browsable(false)] public Guid RosterId { get; init; }
    [Browsable(false)] public Guid AthleteId { get; init; }
    [Browsable(false)] public Guid? FeeChargeId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";
    [Browsable(false)] public bool IsActive { get; init; }
    [Browsable(false)] public bool IsOwed { get; init; }
    [Browsable(false)] public bool UnpaidAllowed { get; init; }
    [Browsable(false)] public bool CanRefund { get; init; }
    [Browsable(false)] public decimal Fee { get; init; }
    [Browsable(false)] public DateOnly Birthdate { get; init; }
    [Browsable(false)] public decimal WeightKg { get; init; }

    public string Athlete { get; init; } = "";
    public int Age { get; init; }
    public string Gender { get; init; } = "";
    public string Belt { get; init; } = "";
    public string Level { get; init; } = "";
    public string Weight { get; init; } = "";
    [DisplayName("Weight class")] public string WeightClass { get; init; } = "";
    public string Discipline { get; init; } = "";
    public string Division { get; init; } = "";
    public string Payment { get; init; } = "";
    /// <summary>What blocks submission, or why the entry is marked.</summary>
    public string Problems { get; init; } = "";
}

/// <summary>An event's money, always read from the linked charges.</summary>
public sealed class EventMoney
{
    public int Active { get; init; }
    public int Settled { get; init; }
    public int Owed { get; init; }
    public decimal Collected { get; init; }
    public decimal Outstanding { get; init; }
    public decimal Refunded { get; init; }
    /// <summary>Paid entries that were withdrawn (or whose event was cancelled) and can still be refunded.</summary>
    public int Refundable { get; init; }
}

// ============================================================================ official roster (exports)

/// <summary>What the roster PDF and Excel files print. Holds no phone numbers, addresses or payments unless internal.</summary>
public sealed class RosterDocument
{
    public string Club { get; init; } = "";
    public string Branch { get; init; } = "";
    public string Event { get; init; } = "";
    public string Date { get; init; } = "";
    public string Venue { get; init; } = "";
    public string Organizer { get; init; } = "";
    public string PreparedBy { get; init; } = "";
    public string PreparedOn { get; init; } = "";
    /// <summary>False prints "DRAFT, not submitted".</summary>
    public bool IsSubmitted { get; init; }
    public string SubmittedText { get; init; } = "";
    /// <summary>Internal copy: payment status included. Never for organizers.</summary>
    public bool Internal { get; init; }
    public List<RosterDocumentRow> Rows { get; init; } = new();
    /// <summary>"{Club}-{Event}-Roster-{yyyyMMdd}" with unsafe characters removed (no extension).</summary>
    public string FileName { get; init; } = "";
}

public sealed record RosterDocumentRow(
    int Number, string Athlete, DateOnly Birthdate, int Age, string Gender, string Belt, string Level,
    decimal WeightKg, string WeightClass, string Discipline, string Division, string Payment);

/// <summary>A promotion test's participant list (internal).</summary>
public sealed class TestListDocument
{
    public string Club { get; init; } = "";
    public string Branch { get; init; } = "";
    public string Event { get; init; } = "";
    public string Date { get; init; } = "";
    public string Venue { get; init; } = "";
    public string Status { get; init; } = "";
    public string PreparedBy { get; init; } = "";
    public string PreparedOn { get; init; } = "";
    public List<TestListRow> Rows { get; init; } = new();
    public string FileName { get; init; } = "";
}

public sealed record TestListRow(int Number, string Athlete, string FromBelt, string TargetBelt, string Sessions, string Payment, string Result);

// ============================================================================ collecting and refunding

/// <summary>An unpaid event fee in the "Collect fees" form.</summary>
public sealed class FeeToCollectRow
{
    [Browsable(false)] public Guid ChargeId { get; init; }
    [Browsable(false)] public decimal AmountValue { get; init; }

    public string Athlete { get; init; } = "";
    [DisplayName("For")] public string Description { get; init; } = "";
    public string Amount { get; init; } = "";
    [DisplayName("Due")] public string DueDate { get; init; } = "";
    public string Status { get; init; } = "";
}

public sealed class CollectFeesModel
{
    public IReadOnlyList<Guid> ChargeIds { get; set; } = [];
    public string? PaymentMethod { get; set; }
    public DateOnly PaymentDate { get; set; }
    public decimal? AmountTendered { get; set; }
    /// <summary>Required (Admin) when the fees were received more than 7 days ago.</summary>
    public string? LateReason { get; set; }
}

public sealed record CollectFeesReceipt(Guid BatchId, int Payments, decimal Total, decimal Tendered, decimal Change);

/// <summary>What cancelling an athlete's membership would do, before it is done.</summary>
public sealed class MembershipCancellation
{
    public Guid AthleteId { get; init; }
    public string Athlete { get; init; } = "";
    public string Plan { get; init; } = "";
    public string Expires { get; init; } = "";
    public List<MembershipPeriodRow> Periods { get; init; } = new();
    /// <summary>True when a renewal was paid ahead and only that part can be cancelled too.</summary>
    public bool HasFuturePeriod { get; init; }
    public decimal MaximumRefund => Periods.Sum(p => p.MaximumRefund);
    /// <summary>The athlete's open test and tournament entries ("Tournament \"Cup\", Dec 5: fee paid ₱1,500.00").</summary>
    public List<string> OpenEntries { get; init; } = new();
    /// <summary>What the running period still owes, if it was never paid (0 = nothing).</summary>
    public decimal UnpaidRunning { get; init; }
}

public sealed class MembershipPeriodRow
{
    public Guid ChargeId { get; init; }
    public bool IsFuture { get; init; }
    public bool IsPaid { get; init; }
    public decimal Paid { get; init; }
    public decimal MaximumRefund { get; init; }
    public string Period { get; init; } = "";
    public string Explanation { get; init; } = "";
}

public sealed class CancelMembershipModel
{
    public Guid AthleteId { get; set; }
    /// <summary>Keep the running period and cancel only the renewal paid ahead.</summary>
    public bool FutureOnly { get; set; }
    /// <summary>Refund per charge (0 = none). A charge left out is refunded nothing.</summary>
    public Dictionary<Guid, decimal> Refunds { get; set; } = new();
    public string? RefundMethod { get; set; }
    public string Reason { get; set; } = "";
    /// <summary>Also take the athlete off every open test and tournament that hasn't started (default yes).</summary>
    public bool WithdrawFromEvents { get; set; } = true;
    /// <summary>When withdrawing: give back event fees already paid (in full, the event hasn't started).</summary>
    public bool RefundEventFees { get; set; } = true;
    /// <summary>The running period was never paid: keep it as owed instead of cancelling the charge (default no).</summary>
    public bool KeepUnpaidOwed { get; set; }
}
