using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Entities.Branch;

// Day-to-day records. A branch = one database holding the full schema; locally it contains only
// its own rows, while the tenant's ONE cloud database holds the rows of every branch. BranchId
// tells them apart there (consolidated reports group by it). It is stamped automatically on
// insert from this database's BranchLicense and never typed or edited.
// Every entity is IBranchOwned → ISyncable (CreatedAt, UpdatedAt, IsDeleted, SyncedAt).
// Fields marked "Club" reference club-wide rows (users, catalogs) by plain Guid — validated in
// the application layer, not by foreign keys, because those rows are replicated from Main.

public abstract class BranchEntity : IBranchOwned
{
    public Guid BranchId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? SyncedAt { get; set; }
}

public class Athlete : BranchEntity
{
    public Guid AthleteId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly Birthdate { get; set; }
    public string Gender { get; set; } = string.Empty;
    public decimal WeightKg { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    /// <summary>Required for every athlete (validated in AthleteRules).</summary>
    public string? EmergencyContact { get; set; }
    /// <summary>Required when computed age &lt; 18 (domain rule, see AthleteRules).</summary>
    public string? GuardianName { get; set; }
    /// <summary>Required when computed age &lt; 18 (domain rule, see AthleteRules).</summary>
    public string? GuardianContactNumber { get; set; }
    public bool EmailOptIn { get; set; }

    public Guid BeltRankId { get; set; }          // Club catalog
    public Guid? WeightCategoryId { get; set; }   // Club catalog, derived from WeightKg
    public Guid? AgeCategoryId { get; set; }      // Club catalog, derived from Birthdate
    public Guid? MembershipPlanId { get; set; }   // Club catalog

    public DateOnly EnrollmentDate { get; set; }
    public DateOnly? MembershipStartDate { get; set; }
    public DateOnly? MembershipExpiryDate { get; set; }
    /// <summary>
    /// Snapshot written on save. Active/Expired are re-derived from MembershipExpiryDate on
    /// every read (MembershipRules.EffectiveStatus); only Suspended is a real manual value.
    /// </summary>
    public string MembershipStatus { get; set; } = MembershipStatuses.Active;
    public DateOnly? LastPromotionDate { get; set; }

    /// <summary>
    /// The athlete's photo on Cloudinary (uploaded through NTA.API; the desktop never holds the
    /// Cloudinary secret). Null = no photo. Optional at registration, added or changed later from the profile.
    /// </summary>
    public string? PhotoUrl { get; set; }
    /// <summary>Cloudinary's id for the photo, so a replaced or removed photo is deleted there too.</summary>
    public string? PhotoPublicId { get; set; }
    /// <summary>The athlete (or the guardian, for a minor) agreed to the photo being kept on file. True whenever a photo is on file.</summary>
    public bool PhotoConsent { get; set; }
    /// <summary>
    /// What the athlete's check-in QR code carries: random and unique, never the database id. Issued at
    /// registration; replacing it (a lost code) makes the old one stop working.
    /// </summary>
    public string? QrToken { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<Charge> Charges { get; set; } = new List<Charge>();
    public ICollection<BeltPromotionRecord> Promotions { get; set; } = new List<BeltPromotionRecord>();
    public ICollection<TournamentRoster> TournamentEntries { get; set; } = new List<TournamentRoster>();
    public ICollection<RetentionFlag> RetentionFlags { get; set; } = new List<RetentionFlag>();
    public ICollection<FeedbackComplaint> FeedbackFiled { get; set; } = new List<FeedbackComplaint>();
}

public class Lead : BranchEntity
{
    public Guid LeadId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    /// <summary>Who is inquiring, if not the prospective athlete.</summary>
    public string? GuardianName { get; set; }
    public string? ContactNumber { get; set; }
    public string? Email { get; set; }
    public string Source { get; set; } = LeadSources.WalkIn;
    public Guid InquiryReasonId { get; set; }     // Club catalog
    public string? InterestNotes { get; set; }
    /// <summary>Sales pipeline. Only ever changed by staff, never by trial outcome.</summary>
    public string Status { get; set; } = LeadStatuses.New;
    public Guid AssignedTo { get; set; }          // Club user
    public Guid? ConvertedAthleteId { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public Athlete? ConvertedAthlete { get; set; }
    public ICollection<TrialSession> TrialSessions { get; set; } = new List<TrialSession>();
}

public class TrialSession : BranchEntity
{
    public Guid TrialId { get; set; }
    public Guid LeadId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string Status { get; set; } = TrialStatuses.Scheduled;
    public string? Notes { get; set; }
    public Guid BookedBy { get; set; }            // Club user
    /// <summary>
    /// Set when this row was created by rescheduling an earlier one. The earlier row is
    /// moved to Status = Rescheduled and never edited again, so the chain is full history.
    /// </summary>
    public Guid? RescheduledFromId { get; set; }

    public Lead? Lead { get; set; }
    public TrialSession? RescheduledFrom { get; set; }
}

public class EmailLog : BranchEntity
{
    public Guid EmailId { get; set; }
    public string RecipientType { get; set; } = EmailRecipientTypes.Athlete;
    /// <summary>Polymorphic: LeadId or AthleteId depending on RecipientType. Not a FK.</summary>
    public Guid RecipientId { get; set; }
    public string TemplateType { get; set; } = string.Empty;
    public string Status { get; set; } = EmailStatuses.DraftPendingReview;
    public string? Subject { get; set; }
    public string? Body { get; set; }
    /// <summary>Null while the draft is waiting for review.</summary>
    public Guid? ReviewedBy { get; set; }         // Club user
    public DateTime? SentAt { get; set; }

    /// <summary>The address it was sent to (written when sending, so later edits don't rewrite history).</summary>
    public string? ToAddress { get; set; }
    /// <summary>
    /// What this draft is about, e.g. "trial:{TrialId}". One draft per template, recipient and
    /// key, whatever its status (a discarded draft is not drafted again). Null on older rows.
    /// </summary>
    public string? SourceKey { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public Guid? SentBy { get; set; }             // Club user
    public int SendAttempts { get; set; }
    public string? LastError { get; set; }
    /// <summary>Message id reported by the mail server (or "manual" when sent by hand).</summary>
    public string? ProviderMessageId { get; set; }
}

public class AttendanceRecord : BranchEntity
{
    public Guid AttendanceId { get; set; }
    public Guid AthleteId { get; set; }
    public DateTime CheckInDateTime { get; set; }
    public string Status { get; set; } = AttendanceStatuses.Allowed;
    public string? DenialReason { get; set; }
    public Guid RecordedBy { get; set; }          // Club user
    /// <summary>The Admin who decided an override request (approved or rejected). Club user.</summary>
    public Guid? OverrideBy { get; set; }         // Club user
    /// <summary>The Admin's reason for the decision. Required if OverrideBy is set.</summary>
    public string? OverrideReason { get; set; }
    /// <summary>
    /// OverrideStatuses: null (none), Requested, Approved, Rejected. Status stays the system's
    /// evaluation (Denied); only an Approved override means the athlete was let in.
    /// </summary>
    public string? OverrideStatus { get; set; }
    /// <summary>Staff member who asked an Admin to let the athlete in. Club user.</summary>
    public Guid? OverrideRequestedBy { get; set; }
    public string? OverrideRequestNote { get; set; }

    /// <summary>The athlete actually entered: allowed by the system, or let in by an approved override.</summary>
    public bool LetIn => Status == AttendanceStatuses.Allowed || OverrideStatus == OverrideStatuses.Approved;

    public Athlete? Athlete { get; set; }
}

public class Charge : BranchEntity
{
    public Guid ChargeId { get; set; }
    public Guid AthleteId { get; set; }
    public string ChargeType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    /// <summary>Stored: Unpaid / Paid / Void. "Overdue" is derived (Unpaid and DueDate passed).</summary>
    public string Status { get; set; } = ChargeStatuses.Unpaid;
    public DateOnly? DueDate { get; set; }
    /// <summary>Promo applied when the charge was raised (Club catalog, plain Guid). Null = no discount.</summary>
    public Guid? PromoId { get; set; }
    /// <summary>Pesos taken off the list price. Amount is already net of this (list price = Amount + DiscountAmount).</summary>
    public decimal DiscountAmount { get; set; }
    /// <summary>
    /// Membership charges only: the plan this period was bought on (Club catalog, plain Guid), so
    /// revenue stays grouped by the plan actually paid for even if the athlete changes plan later.
    /// </summary>
    public Guid? MembershipPlanId { get; set; }
    /// <summary>
    /// The club's catalog price when the charge was raised (plan price or fee list). Null = no
    /// catalog price, or raised before this was recorded. A list price (Amount + DiscountAmount)
    /// different from this means staff changed the price; that is flagged for audit.
    /// </summary>
    public decimal? StandardPrice { get; set; }
    /// <summary>What an event fee is for, e.g. the event's name. Shown in Payments, receipts and audit.</summary>
    public string? Description { get; set; }
    /// <summary>
    /// Membership charges only: the membership was cancelled on this date, so the paid period ends
    /// here instead of at its full length. The charge and its payment stay as they were recorded.
    /// </summary>
    public DateOnly? CancelledOn { get; set; }
    public Guid? CancelledBy { get; set; }        // Club user
    public string? CancelReason { get; set; }
    /// <summary>
    /// Membership charges only: the period this charge bought, fixed when it is raised. The athlete's
    /// start and expiry are always worked out from these periods (never typed), so a later edit of the
    /// plan's length in the Catalog doesn't change what was bought.
    /// </summary>
    public DateOnly? PeriodStart { get; set; }
    public DateOnly? PeriodEnd { get; set; }
    /// <summary>Event fees only: the event this fee belongs to, kept even if the entry later gets a new fee.</summary>
    public Guid? PromotionTestId { get; set; }
    public Guid? TournamentId { get; set; }

    public Athlete? Athlete { get; set; }
    public PromotionTestEvent? PromotionTest { get; set; }
    public TournamentEvent? Tournament { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

/// <summary>
/// Record-only. A payment fully settles its charge in one transaction (no partials).
/// At most one non-voided payment per charge; voided rows are kept for history.
/// </summary>
public class Payment : BranchEntity
{
    public Guid PaymentId { get; set; }
    public Guid ChargeId { get; set; }
    public decimal AmountDue { get; set; }
    public decimal AmountTendered { get; set; }
    public decimal ChangeGiven { get; set; }
    public string PaymentMethod { get; set; } = PaymentMethods.Cash;
    public DateOnly PaymentDate { get; set; }
    public Guid RecordedBy { get; set; }          // Club user
    public bool IsVoided { get; set; }
    public string? VoidReason { get; set; }
    public Guid? VoidedBy { get; set; }           // Club user
    /// <summary>Shared by payments recorded together on one "Collect fees" form. Null = recorded on its own.</summary>
    public Guid? BatchId { get; set; }

    public Charge? Charge { get; set; }
    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}

/// <summary>
/// Money given back. The payment it returns is never edited: it really was received, on its own
/// date, and this row records what was returned, when and why. At most one refund per payment.
/// </summary>
public class Refund : BranchEntity
{
    public Guid RefundId { get; set; }
    public Guid PaymentId { get; set; }
    /// <summary>RefundKinds: event withdrawal, event cancelled, membership cancelled.</summary>
    public string Kind { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string RefundMethod { get; set; } = PaymentMethods.Cash;
    public DateOnly RefundDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid RecordedBy { get; set; }          // Club user

    public Payment? Payment { get; set; }
}

public class FeedbackComplaint : BranchEntity
{
    public Guid FeedbackId { get; set; }
    public Guid? AthleteId { get; set; }
    /// <summary>The staff member it is about. Must never resolve to an Admin.</summary>
    public Guid SubjectStaffId { get; set; }      // Club user
    public string Type { get; set; } = FeedbackTypes.Complaint;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = FeedbackStatuses.Pending;
    public Guid RecordedBy { get; set; }          // Club user
    public Guid? ResolvedBy { get; set; }         // Club user, Admin only
    public string? ResolutionNotes { get; set; }
    public DateTime? ResolvedAt { get; set; }
    /// <summary>The Admin who moved it to Under Review, when, and why. Kept after it is closed.</summary>
    public Guid? ReviewStartedBy { get; set; }    // Club user
    public DateTime? ReviewStartedAt { get; set; }
    public string? ReviewNotes { get; set; }

    public Athlete? Athlete { get; set; }
}

public class BeltPromotionRecord : BranchEntity
{
    public Guid PromotionId { get; set; }
    public Guid AthleteId { get; set; }
    public Guid FromBeltRankId { get; set; }      // Club catalog
    public Guid ToBeltRankId { get; set; }        // Club catalog
    public DateOnly PromotionDate { get; set; }
    public Guid RecordedBy { get; set; }          // Club user
    /// <summary>The test that produced this promotion. Null = recorded before test events existed.</summary>
    public Guid? PromotionTestId { get; set; }
    /// <summary>Sessions counted when the test was passed (evidence for the record).</summary>
    public int? SessionsCompleted { get; set; }
    /// <summary>An Admin corrected the result: the promotion was taken back but the record is kept.</summary>
    public bool IsReversed { get; set; }
    public Guid? ReversedBy { get; set; }         // Club user
    public string? ReverseReason { get; set; }

    public Athlete? Athlete { get; set; }
    public PromotionTestEvent? PromotionTest { get; set; }
}

/// <summary>A belt promotion test: one date, many participants, results recorded together.</summary>
public class PromotionTestEvent : BranchEntity
{
    public Guid PromotionTestId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public string? Venue { get; set; }
    /// <summary>Charged to each participant; 0 = free (no charge is raised).</summary>
    public decimal FeeAmount { get; set; }
    /// <summary>Null = the event date.</summary>
    public DateOnly? PaymentDueDate { get; set; }
    public string Status { get; set; } = PromotionTestStatuses.Open;
    public string? Notes { get; set; }
    public Guid CreatedBy { get; set; }           // Club user
    public Guid? CompletedBy { get; set; }        // Club user
    public DateTime? CompletedAt { get; set; }
    public Guid? CancelledBy { get; set; }        // Club user
    public string? CancelReason { get; set; }

    public ICollection<PromotionTestParticipant> Participants { get; set; } = new List<PromotionTestParticipant>();
}

/// <summary>
/// One athlete on one test. The payment status is never stored here: it is read from FeeCharge,
/// so it can't disagree with Payments.
/// </summary>
public class PromotionTestParticipant : BranchEntity
{
    public Guid ParticipantId { get; set; }
    public Guid PromotionTestId { get; set; }
    public Guid AthleteId { get; set; }
    public Guid FromBeltRankId { get; set; }      // Club catalog
    public Guid TargetBeltRankId { get; set; }    // Club catalog
    public int SessionsAtEnlist { get; set; }
    public int? RequiredAtEnlist { get; set; }
    /// <summary>Set when a Manager enlisted the athlete without enough sessions.</summary>
    public string? ExceptionReason { get; set; }
    /// <summary>The fee raised at enlistment. Null = free test.</summary>
    public Guid? FeeChargeId { get; set; }
    /// <summary>A Manager allowed a result without payment, with a reason.</summary>
    public Guid? UnpaidAllowedBy { get; set; }    // Club user
    public string? UnpaidReason { get; set; }
    public string Result { get; set; } = PromotionResults.Pending;
    public string? ResultNotes { get; set; }
    public Guid? ResultBy { get; set; }           // Club user
    public DateTime? ResultAt { get; set; }
    /// <summary>The promotion this pass produced.</summary>
    public Guid? PromotionId { get; set; }

    public PromotionTestEvent? PromotionTest { get; set; }
    public Athlete? Athlete { get; set; }
    public Charge? FeeCharge { get; set; }
    public BeltPromotionRecord? Promotion { get; set; }
}

public class TournamentEvent : BranchEntity
{
    public Guid TournamentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public string? Venue { get; set; }
    public string? Organizer { get; set; }
    public DateOnly? RegistrationDeadline { get; set; }
    /// <summary>Charged to each entry; 0 = free (no charge is raised).</summary>
    public decimal FeeAmount { get; set; }
    public string Status { get; set; } = TournamentStatuses.Open;
    public string? Notes { get; set; }
    public Guid CreatedBy { get; set; }           // Club user
    public Guid? SubmittedBy { get; set; }        // Club user
    public DateTime? SubmittedAt { get; set; }
    public Guid? CancelledBy { get; set; }        // Club user
    public string? CancelReason { get; set; }

    public ICollection<TournamentRoster> Roster { get; set; } = new List<TournamentRoster>();
}

/// <summary>
/// One athlete's entry. The payment status is read from FeeCharge, never stored. The columns
/// below the line are a snapshot written when the roster is submitted, so later birthdays,
/// weigh-ins or promotions never change what was sent to the organizer.
/// </summary>
public class TournamentRoster : BranchEntity
{
    public Guid RosterId { get; set; }
    public Guid TournamentId { get; set; }
    public Guid AthleteId { get; set; }
    /// <summary>The fee raised at enlistment. Null = free event.</summary>
    public Guid? FeeChargeId { get; set; }
    /// <summary>Specializations code: Sparring, Poomsae or Both.</summary>
    public string Discipline { get; set; } = Specializations.Sparring;
    public string Status { get; set; } = RosterStatuses.Listed;
    /// <summary>A Manager allowed the entry on the submitted roster without payment, with a reason.</summary>
    public Guid? UnpaidAllowedBy { get; set; }    // Club user
    public string? UnpaidReason { get; set; }
    // ---- snapshot at submission
    public int? AgeAtEvent { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Gender { get; set; }
    public string? AgeCategoryName { get; set; }
    public string? WeightCategoryName { get; set; }
    public string? BeltRankName { get; set; }
    public string? CompetitionLevel { get; set; }
    public string? DivisionText { get; set; }

    public TournamentEvent? Tournament { get; set; }
    public Athlete? Athlete { get; set; }
    public Charge? FeeCharge { get; set; }
}

public class RetentionFlag : BranchEntity
{
    public Guid FlagId { get; set; }
    public Guid AthleteId { get; set; }
    public string FlagReason { get; set; } = string.Empty;
    public string Status { get; set; } = RetentionFlagStatuses.Open;
    public Guid? ActionBy { get; set; }           // Club user
    /// <summary>Required when Status = ActionTaken.</summary>
    public string? ActionNotes { get; set; }
    public DateTime? ActionAt { get; set; }
    /// <summary>The matched at-risk rules (RiskRuleTypes codes, comma-joined).</summary>
    public string ReasonCode { get; set; } = string.Empty;
    public DateOnly OpenedOn { get; set; }
    /// <summary>
    /// The absence, lapse or unpaid charge this flag is about, e.g. "absent:20261101" (several are
    /// joined with "|"). A closed flag is not opened again for the same one.
    /// </summary>
    public string EpisodeKey { get; set; } = string.Empty;
    public DateTime? ResolvedAt { get; set; }
    /// <summary>Who dismissed it. Null when the system closed it because the athlete recovered.</summary>
    public Guid? ResolvedBy { get; set; }         // Club user
    /// <summary>RetentionOutcomes code.</summary>
    public string? Outcome { get; set; }
    /// <summary>Required when Status = Dismissed.</summary>
    public string? ResolutionNotes { get; set; }

    public Athlete? Athlete { get; set; }
}

/// <summary>Stock on hand is the sum of movements — never stored or edited directly.</summary>
/// <summary>
/// One thing staff did about an at-risk athlete (Lab 2 revision, 2026-12-03). Typed, so the club can see which
/// responses bring athletes back. A flag can have several; the flag's ActionNotes keeps the same history as text.
/// </summary>
public class RetentionAction : BranchEntity
{
    public Guid ActionId { get; set; }
    public Guid FlagId { get; set; }
    public Guid AthleteId { get; set; }
    /// <summary>RetentionActionTypes code.</summary>
    public string ActionType { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime ActionAt { get; set; }
    public Guid ActionBy { get; set; }            // Club user
    /// <summary>Set when the action was part of a campaign.</summary>
    public Guid? CampaignId { get; set; }

    public RetentionFlag? Flag { get; set; }
}

/// <summary>
/// A planned response to a group, started from evidence in the data (Lab 2 revision, 2026-12-03). Basis keeps the
/// evidence as it was when the campaign was created, so anyone can later read why it was run. Its emails are drafts
/// in the usual Emails queue (reviewed and sent by a person); its results are measured against the group's own
/// earlier rate, and against a held-back comparison group when one was kept.
/// </summary>
public class Campaign : BranchEntity
{
    public Guid CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>CampaignGoals code.</summary>
    public string Goal { get; set; } = string.Empty;
    /// <summary>The evidence it was created from (frozen text).</summary>
    public string Basis { get; set; } = string.Empty;
    /// <summary>OpportunityCodes code when it came from an opportunity.</summary>
    public string? OpportunityCode { get; set; }
    /// <summary>EmailRecipientTypes code: athletes, or leads for a conversion campaign.</summary>
    public string Audience { get; set; } = EmailRecipientTypes.Athlete;
    /// <summary>How the people were chosen (JSON of the audience rule), or null when they came from an opportunity.</summary>
    public string? AudienceRule { get; set; }
    /// <summary>The audience in words ("Members whose membership ends within 30 days, on Monthly"), kept with the campaign.</summary>
    public string? AudienceText { get; set; }
    /// <summary>ReportFindingCodes code of the report finding it was planned from, or null.</summary>
    public string? FindingCode { get; set; }
    /// <summary>An offer from the club's catalog (Main creates promos), or null.</summary>
    public Guid? PromoId { get; set; }             // Club catalog
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>Days after the start within which a target's response counts.</summary>
    public int MeasureDays { get; set; } = 30;
    /// <summary>A random fifth of the targets is held back (no email) to compare with.</summary>
    public bool HoldOut { get; set; }
    /// <summary>The group's own rate before the campaign (0..1), fixed when it starts.</summary>
    public decimal? BaselineRate { get; set; }
    public string? BaselineText { get; set; }
    public string Status { get; set; } = CampaignStatuses.Draft;
    public Guid CreatedBy { get; set; }            // Club user
    public DateTime? StartedAt { get; set; }
    public Guid? StartedBy { get; set; }           // Club user
    public DateTime? EndedAt { get; set; }
    public string? CancelReason { get; set; }

    public ICollection<CampaignTarget> Targets { get; set; } = new List<CampaignTarget>();
}

/// <summary>One athlete or lead in a campaign, with the outcome kept when the campaign ends.</summary>
public class CampaignTarget : BranchEntity
{
    public Guid TargetId { get; set; }
    public Guid CampaignId { get; set; }
    /// <summary>EmailRecipientTypes code; RecipientId is an AthleteId or a LeadId (not a FK).</summary>
    public string RecipientType { get; set; } = EmailRecipientTypes.Athlete;
    public Guid RecipientId { get; set; }
    /// <summary>Held back for comparison: no email, no offer.</summary>
    public bool InHoldOut { get; set; }
    /// <summary>CampaignOutcomes code, written when the campaign ends (live results are worked out from the records).</summary>
    public string? Outcome { get; set; }
    public DateOnly? OutcomeOn { get; set; }

    public Campaign? Campaign { get; set; }
}

public class EquipmentItem : BranchEntity
{
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int ReorderThreshold { get; set; }
    /// <summary>Items are switched off, never deleted: their movements are history.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<EquipmentMovement> Movements { get; set; } = new List<EquipmentMovement>();
}

public class EquipmentMovement : BranchEntity
{
    public Guid MovementId { get; set; }
    public Guid ItemId { get; set; }
    public string MovementType { get; set; } = EquipmentMovementTypes.In;
    /// <summary>Signed: positive adds stock, negative removes it.</summary>
    public int Quantity { get; set; }
    public string? Reason { get; set; }
    public DateOnly MovementDate { get; set; }
    public Guid RecordedBy { get; set; }          // Club user

    public EquipmentItem? Item { get; set; }
}

public class AuditLog : BranchEntity
{
    public Guid AuditId { get; set; }
    public Guid UserId { get; set; }              // Club user
    public string ActionType { get; set; } = string.Empty;
    public string EntityAffected { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = Clock.UtcNow;
}
