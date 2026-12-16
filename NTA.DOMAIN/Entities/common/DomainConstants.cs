namespace NTA.DOMAIN.Common;

// String constants (stored as nvarchar) for the status / type columns.
// Values follow NTA_CRMS_DataCollectionModules_Detailed.md, which supersedes the
// earlier Requirements doc where they conflict.

public static class UserRoles
{
    public const string DeskStaff = "DeskStaff";
    public const string Manager = "Manager";
    public const string Admin = "Admin";

    /// <summary>Role inheritance: Admin includes Manager includes DeskStaff.</summary>
    public static int Rank(string? role) => role switch
    {
        DeskStaff => 1,
        Manager => 2,
        Admin => 3,
        _ => 0
    };

    public static bool HasAtLeast(string? userRole, string requiredRole) =>
        Rank(userRole) > 0 && Rank(userRole) >= Rank(requiredRole);
}

public static class Genders
{
    public const string Male = "Male";
    public const string Female = "Female";
    public static readonly string[] All = [Male, Female];
}

public static class Specializations
{
    public const string Sparring = "Sparring";
    public const string Poomsae = "Poomsae";
    public const string Both = "Both";
    public static readonly string[] All = [Sparring, Poomsae, Both];
}

public static class MembershipStatuses
{
    /// <summary>Derived: MembershipExpiryDate is in the future.</summary>
    public const string Active = "Active";
    /// <summary>Derived: MembershipExpiryDate has passed.</summary>
    public const string Expired = "Expired";
    /// <summary>Manual, Admin-only override. Never derived.</summary>
    public const string Suspended = "Suspended";
    public static readonly string[] All = [Active, Expired, Suspended];
}

public static class LeadSources
{
    public const string Facebook = "Facebook";
    public const string Instagram = "Instagram";
    public const string Telegram = "Telegram";
    public const string WalkIn = "WalkIn";
    public const string Other = "Other";
    public static readonly string[] All = [Facebook, Instagram, Telegram, WalkIn, Other];
}

public static class LeadStatuses
{
    public const string New = "New";
    public const string Contacted = "Contacted";
    public const string FollowUp = "FollowUp";
    /// <summary>Only ever set by the Convert-to-Athlete action — never selectable by hand.</summary>
    public const string Converted = "Converted";
    public const string Lost = "Lost";
    public static readonly string[] All = [New, Contacted, FollowUp, Converted, Lost];
    public static readonly string[] ManuallySelectable = [New, Contacted, FollowUp, Lost];
}

public static class TrialStatuses
{
    public const string Scheduled = "Scheduled";
    public const string Attended = "Attended";
    public const string NoShow = "NoShow";
    /// <summary>Superseded by a newer linked row (TrialSession.RescheduledFromId).</summary>
    public const string Rescheduled = "Rescheduled";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = [Scheduled, Attended, NoShow, Rescheduled, Cancelled];
}

public static class EmailRecipientTypes
{
    public const string Lead = "Lead";
    public const string Athlete = "Athlete";
}

public static class EmailTemplateTypes
{
    public const string LeadFollowUp = "LeadFollowUp";
    public const string MembershipRenewal = "MembershipRenewal";
    public const string AtRiskCheckIn = "AtRiskCheckIn";
    public const string PromotionEligibility = "PromotionEligibility";
    public const string TournamentReminder = "TournamentReminder";
    public const string TrialReminder = "TrialReminder";
    public const string TrialNoShowFollowUp = "TrialNoShowFollowUp";
    /// <summary>Basic: drafted when an active member has not checked in for a while.</summary>
    public const string AbsenceFollowUp = "AbsenceFollowUp";
    // Standard plan and up (Lab 2).
    public const string Welcome = "Welcome";
    public const string MembershipExpired = "MembershipExpired";
    public const string PaymentDue = "PaymentDue";
    public const string PaymentOverdue = "PaymentOverdue";
    public const string PromotionTestReminder = "PromotionTestReminder";
    public const string PromotionPassed = "PromotionPassed";
    public const string PromotionFailed = "PromotionFailed";
    public static readonly string[] All =
        [LeadFollowUp, MembershipRenewal, AtRiskCheckIn, PromotionEligibility, TournamentReminder, TrialReminder, TrialNoShowFollowUp, AbsenceFollowUp,
         Welcome, MembershipExpired, PaymentDue, PaymentOverdue, PromotionTestReminder, PromotionPassed, PromotionFailed];
    /// <summary>A campaign's own email (its wording is stored on the campaign, not in Configuration).</summary>
    public const string Campaign = "Campaign";
}

public static class EmailStatuses
{
    /// <summary>Every system-generated email starts here. Never auto-sent.</summary>
    public const string DraftPendingReview = "Draft-PendingReview";
    public const string Approved = "Approved";
    /// <summary>Handed to the cloud; the answer hasn't come back (or the app closed before it did).</summary>
    public const string Sending = "Sending";
    public const string Sent = "Sent";
    /// <summary>The cloud refused or couldn't send it (reason kept); it can be retried.</summary>
    public const string Failed = "Failed";
    public const string Discarded = "Discarded";
    public static readonly string[] All = [DraftPendingReview, Approved, Sending, Failed, Sent, Discarded];
}

public static class AttendanceStatuses
{
    public const string Allowed = "Allowed";
    /// <summary>Kept as Denied even after an Admin override (audit honesty).</summary>
    public const string Denied = "Denied";
    public static readonly string[] All = [Allowed, Denied];
}

/// <summary>
/// Display-only (never stored): what happened at the door, combining the system's verdict
/// (AttendanceRecord.Status) with an Admin's override decision. Only a denial with no approved
/// override shows as Denied; an approved override shows as allowed.
/// </summary>
public static class AttendanceDisplayStatuses
{
    public const string Allowed = AttendanceStatuses.Allowed;
    public const string AllowedByOverride = "Allowed (override)";
    public const string OverridePending = "Override pending";
    public const string Denied = AttendanceStatuses.Denied;
    public static readonly string[] All = [Allowed, AllowedByOverride, OverridePending, Denied];
}

/// <summary>Override workflow on a denied check-in: desk requests, an Admin approves or rejects.</summary>
public static class OverrideStatuses
{
    public const string Requested = "Requested";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class DenialReasons
{
    /// <summary>Membership is Expired or Suspended.</summary>
    public const string ExpiredMembership = "ExpiredMembership";
    public const string UnpaidBalance = "UnpaidBalance";
    public const string Both = "Both";
    public static readonly string[] All = [ExpiredMembership, UnpaidBalance, Both];
}

public static class ChargeTypes
{
    public const string Membership = "Membership";
    public const string WalkIn = "WalkIn";
    public const string PromotionTest = "PromotionTest";
    public const string Tournament = "Tournament";
    public static readonly string[] All = [Membership, WalkIn, PromotionTest, Tournament];
}

public static class ChargeStatuses
{
    public const string Unpaid = "Unpaid";
    public const string Paid = "Paid";
    public const string Void = "Void";
    /// <summary>Display-only: an Unpaid charge whose DueDate has passed. Never stored.</summary>
    public const string Overdue = "Overdue";
    /// <summary>Display-only: a Paid charge whose payment was given back (see Refund). Never stored.</summary>
    public const string Refunded = "Refunded";
    public static readonly string[] Stored = [Unpaid, Paid, Void];
    public static readonly string[] Displayed = [Unpaid, Overdue, Paid, Refunded, Void];
}

/// <summary>Display-only: the payment status of an event entry, read from its charge.</summary>
public static class EventFeeStates
{
    public const string NoFee = "No fee";
    public const string Unpaid = ChargeStatuses.Unpaid;
    public const string Overdue = ChargeStatuses.Overdue;
    public const string Paid = ChargeStatuses.Paid;
    public const string Refunded = ChargeStatuses.Refunded;
    /// <summary>An Admin gave the entry up its fee, with a reason.</summary>
    public const string Waived = "Waived";
    /// <summary>The fee was cancelled with the entry or the event.</summary>
    public const string Cancelled = "Fee cancelled";
}

public static class RefundKinds
{
    public const string EventWithdrawal = "EventWithdrawal";
    public const string EventCancelled = "EventCancelled";
    public const string MembershipCancelled = "MembershipCancelled";
    public static readonly string[] All = [EventWithdrawal, EventCancelled, MembershipCancelled];
}

public static class PromotionTestStatuses
{
    public const string Open = "Open";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = [Open, Completed, Cancelled];

    /// <summary>What a status is called on screen and in exports: an open test reads "Upcoming" (Angga, 2026-11-30).
    /// The stored code stays "Open".</summary>
    public static string Label(string status) => status == Open ? "Upcoming" : status;
}

public static class PromotionResults
{
    public const string Pending = "Pending";
    public const string Passed = "Passed";
    public const string Failed = "Failed";
    public const string Absent = "Absent";
    public const string Withdrawn = "Withdrawn";
    public static readonly string[] All = [Pending, Passed, Failed, Absent, Withdrawn];
    /// <summary>What a Manager may record when finalizing a test.</summary>
    public static readonly string[] Recordable = [Passed, Failed, Absent];
}

public static class TournamentStatuses
{
    public const string Open = "Open";
    public const string Submitted = "Submitted";
    public const string Cancelled = "Cancelled";
    /// <summary>Display-only: a submitted roster whose event date has passed.</summary>
    public const string Completed = "Completed";
    /// <summary>Display-only: the event date passed but the roster was never submitted.</summary>
    public const string Missed = "Not submitted";
    /// <summary>Display-only: an open roster whose event is still ahead (stored as Open; Angga, 2026-11-30).</summary>
    public const string Upcoming = "Upcoming";
    public static readonly string[] Stored = [Open, Submitted, Cancelled];
    public static readonly string[] Displayed = [Upcoming, Submitted, Completed, Missed, Cancelled];
}

public static class RosterStatuses
{
    public const string Listed = "Listed";
    public const string Withdrawn = "Withdrawn";
    public static readonly string[] All = [Listed, Withdrawn];
}

/// <summary>Belt groups used in tournament divisions (editable per belt in the Catalog).</summary>
public static class CompetitionLevels
{
    public const string Novice = "Novice";
    public const string Intermediate = "Intermediate";
    public const string Advanced = "Advanced";
    public static readonly string[] All = [Novice, Intermediate, Advanced];
}

public static class PromoDiscountTypes
{
    public const string Percentage = "Percentage";
    public const string FixedAmount = "FixedAmount";
    public static readonly string[] All = [Percentage, FixedAmount];
}

/// <summary>The sort of deal a promo is (QA round, 2026-12-16): shown in the catalog and used for suggestions.</summary>
public static class PromoKinds
{
    public const string General = "General";
    public const string Seasonal = "Seasonal";
    public const string Loyalty = "Loyalty";
    public const string EarlyRenewal = "EarlyRenewal";
    public const string WinBack = "WinBack";
    public const string Welcome = "Welcome";
    public const string Event = "Event";
    public static readonly string[] All = [General, Seasonal, Loyalty, EarlyRenewal, WinBack, Welcome, Event];

    /// <summary>The deal that suits a campaign goal (the wizard's suggestion for a new offer).</summary>
    public static string ForGoal(string goal) => goal switch
    {
        CampaignGoals.Renewal => EarlyRenewal,
        CampaignGoals.WinBack => WinBack,
        CampaignGoals.Conversion => Welcome,
        CampaignGoals.AtRisk => Loyalty,
        CampaignGoals.Seasonal => Seasonal,
        _ => General
    };
}

/// <summary>Who may use a promo.</summary>
public static class PromoEligibility
{
    /// <summary>Staff may apply it to anyone (at registration and at the payment counter).</summary>
    public const string Everyone = "Everyone";
    /// <summary>Only the people a running campaign sent it to (not held back), between the campaign's start and end.</summary>
    public const string CampaignOnly = "CampaignOnly";
    public static readonly string[] All = [Everyone, CampaignOnly];
}

/// <summary>How a campaign's people are chosen (QA round, 2026-12-16).</summary>
public static class AudienceKinds
{
    /// <summary>Every active member.</summary>
    public const string Everyone = "Everyone";
    /// <summary>Members who match rules (membership state, plan, belt, age group, tenure, training, at risk, birthday).</summary>
    public const string Members = "Members";
    /// <summary>Leads (people who asked but haven't joined), by status and source.</summary>
    public const string Leads = "Leads";
    /// <summary>Athletes picked one by one.</summary>
    public const string Chosen = "Chosen";
    /// <summary>The group an opportunity found (Retention Insights → Decide).</summary>
    public const string Opportunity = "Opportunity";
    public static readonly string[] All = [Everyone, Members, Leads, Chosen, Opportunity];
}

/// <summary>The membership part of a member audience rule.</summary>
public static class AudienceMemberships
{
    public const string Active = "Active";
    /// <summary>Active, and the membership ends within the rule's days.</summary>
    public const string Ending = "Ending";
    /// <summary>Expired within the last rule's days (lapsed).</summary>
    public const string Ended = "Ended";
    /// <summary>Active or expired (never suspended).</summary>
    public const string Any = "Any";
    public static readonly string[] All = [Active, Ending, Ended, Any];
}

public static class PaymentMethods
{
    public const string Cash = "Cash";
    public const string Other = "Other";
    public static readonly string[] All = [Cash, Other];
}

public static class FeedbackTypes
{
    public const string Complaint = "Complaint";
    public const string Suggestion = "Suggestion";
    public const string Compliment = "Compliment";
    public static readonly string[] All = [Complaint, Suggestion, Compliment];
}

public static class FeedbackStatuses
{
    /// <summary>Every new entry starts here; not settable by whoever logs it.</summary>
    public const string Pending = "Pending";
    public const string UnderReview = "UnderReview";
    public const string Resolved = "Resolved";
    public const string Dismissed = "Dismissed";
    public static readonly string[] All = [Pending, UnderReview, Resolved, Dismissed];
}

public static class RetentionFlagStatuses
{
    public const string Open = "Open";
    /// <summary>Staff did something about it (notes required); still watched until the athlete recovers.</summary>
    public const string ActionTaken = "ActionTaken";
    /// <summary>Closed by the system: the athlete came back, renewed or settled.</summary>
    public const string Resolved = "Resolved";
    /// <summary>Closed by a person, with a reason.</summary>
    public const string Dismissed = "Dismissed";
    public static readonly string[] All = [Open, ActionTaken, Resolved, Dismissed];
    /// <summary>Still being watched: at most one per athlete.</summary>
    public static readonly string[] Live = [Open, ActionTaken];
}

public static class RetentionOutcomes
{
    public const string Returned = "Returned";
    public const string Renewed = "Renewed";
    public const string ReturnedAndRenewed = "ReturnedAndRenewed";
    public const string Settled = "Settled";
    /// <summary>The rule was changed or switched off, or the athlete was suspended: not a recovery.</summary>
    public const string NoLongerMatches = "NoLongerMatches";
    /// <summary>The athlete's membership was cancelled: they left on purpose, not a recovery.</summary>
    public const string MembershipCancelled = "MembershipCancelled";
    public const string Dismissed = "Dismissed";
    /// <summary>Outcomes that count as a recovered athlete.</summary>
    public static readonly string[] Recoveries = [Returned, Renewed, ReturnedAndRenewed, Settled];
}

public static class EquipmentMovementTypes
{
    public const string In = "In";
    public const string Discard = "Discard";
    public const string Adjustment = "Adjustment";
    public const string Correction = "Correction";
    public static readonly string[] All = [In, Discard, Adjustment, Correction];
}

public static class RiskRuleTypes
{
    /// <summary>Days before TrialSession.ScheduledAt that a TrialReminder draft is generated.</summary>
    public const string TrialReminderLeadDays = "TrialReminderLeadDays";
    /// <summary>On/off switch (1 / 0): draft a TrialNoShowFollowUp when a trial is marked No-Show.</summary>
    public const string TrialNoShowFollowUp = "TrialNoShowFollowUp";
    /// <summary>Days before the membership expiry date that a renewal reminder is drafted.</summary>
    public const string MembershipExpiringDays = "MembershipExpiringDays";
    /// <summary>Days without a recorded (let-in) check-in before an absence email is drafted.</summary>
    public const string NoAttendanceDays = "NoAttendanceDays";

    // ---- Email triggers from the Standard plan (Lab 2)
    public const string Welcome = "Welcome";
    public const string MembershipExpiredDays = "MembershipExpiredDays";
    public const string PaymentDueDays = "PaymentDueDays";
    public const string PaymentOverdueDays = "PaymentOverdueDays";
    public const string LeadFollowUpDays = "LeadFollowUpDays";
    public const string PromotionEligible = "PromotionEligible";
    public const string PromotionTestReminderDays = "PromotionTestReminderDays";
    public const string PromotionPassed = "PromotionPassed";
    public const string PromotionFailed = "PromotionFailed";
    public const string TournamentReminderDays = "TournamentReminderDays";
    public const string AtRiskFlagOpened = "AtRiskFlagOpened";

    // ---- At-risk rules (Catalog → At-risk rules); separate from the email triggers
    /// <summary>Active member with no let-in for N days after the last one.</summary>
    public const string AtRiskNoAttendance = "AtRiskNoAttendance";
    /// <summary>Membership expired N days ago and was not renewed.</summary>
    public const string AtRiskNotRenewed = "AtRiskNotRenewed";
    /// <summary>A membership or walk-in charge unpaid for N days after its due date.</summary>
    public const string AtRiskUnpaid = "AtRiskUnpaid";
    /// <summary>
    /// Lab 2 revision: an active member whose last 14 days fall below N% of their own usual weekly attendance
    /// (the 8 weeks before). A personal baseline: fair to the five-times-a-week teen and the once-a-week adult alike.
    /// </summary>
    public const string AtRiskAttendanceDrop = "AtRiskAttendanceDrop";
    public static readonly string[] AtRisk = [AtRiskNoAttendance, AtRiskNotRenewed, AtRiskUnpaid, AtRiskAttendanceDrop];
    /// <summary>Not a reason: an athlete gone longer than this many days is no longer flagged.</summary>
    public const string AtRiskStopAfter = "AtRiskStopAfter";
    /// <summary>Everything in Catalog → At-risk rules: the reasons, then the stop limit.</summary>
    public static readonly string[] AtRiskSettings = [.. AtRisk, AtRiskStopAfter];
}

public static class AuditActions
{
    public const string Create = "Create";
    public const string Update = "Update";
    public const string ConvertLead = "ConvertLead";
    public const string CheckInOverride = "CheckInOverride";
    public const string PaymentVoid = "PaymentVoid";
    public const string ChargeVoid = "ChargeVoid";
    public const string FeedbackResolve = "FeedbackResolve";
    public const string MembershipSuspend = "MembershipSuspend";
    public const string MembershipReinstate = "MembershipReinstate";
    public const string Activate = "Activate";
    public const string Deactivate = "Deactivate";
    public const string PasswordReset = "PasswordReset";
    public const string OverrideRequest = "OverrideRequest";
    public const string OverrideReject = "OverrideReject";
    /// <summary>A new charge was priced differently from the club catalog.</summary>
    public const string PriceChange = "PriceChange";
    /// <summary>Money received: enrollment, renewal, fee, or an open charge paid.</summary>
    public const string PaymentRecord = "PaymentRecord";

    // ---- Lab 2
    public const string RefundRecord = "RefundRecord";
    public const string MembershipCancel = "MembershipCancel";
    public const string MembershipCorrect = "MembershipCorrect";
    public const string EventCreate = "EventCreate";
    public const string EventUpdate = "EventUpdate";
    public const string EventCancel = "EventCancel";
    public const string EventEnlist = "EventEnlist";
    public const string EventWithdraw = "EventWithdraw";
    public const string FeeWaive = "FeeWaive";
    public const string UnpaidAllowed = "UnpaidAllowed";
    public const string TestResults = "TestResults";
    public const string Promotion = "Promotion";
    public const string ResultCorrect = "ResultCorrect";
    public const string BeltCorrect = "BeltCorrect";
    public const string RosterSubmit = "RosterSubmit";
    public const string RosterReopen = "RosterReopen";
    public const string RetentionAction = "RetentionAction";
    public const string RetentionDismiss = "RetentionDismiss";
    public const string StockMove = "StockMove";
    public const string EmailApprove = "EmailApprove";
    public const string EmailSend = "EmailSend";
    public const string EmailFail = "EmailFail";
    public const string EmailDiscard = "EmailDiscard";
    public const string FeedbackReview = "FeedbackReview";

    // ---- Lab 2 revision: retention based on evidence (2026-12-03)
    /// <summary>An Admin applied the suggested threshold of a rule or automatic email, with the evidence it rested on.</summary>
    public const string RuleSuggestionApplied = "RuleSuggestionApplied";
    public const string CampaignCreate = "CampaignCreate";
    public const string CampaignStart = "CampaignStart";
    public const string CampaignEnd = "CampaignEnd";
    public const string CampaignCancel = "CampaignCancel";
    /// <summary>QA round (2026-12-16): a report was exported as a locked PDF; Details carry its reference number.</summary>
    public const string ReportExport = "ReportExport";
    // Lab 3: branch expansion (requests go to the provider; only the Provider Console creates branches)
    public const string BranchRequest = "BranchRequest";
    public const string BranchRequestCancel = "BranchRequestCancel";
    // Athlete photo and check-in QR code (2026-12-07)
    public const string PhotoAdd = "PhotoAdd";
    public const string PhotoChange = "PhotoChange";
    public const string PhotoRemove = "PhotoRemove";
    public const string QrReplace = "QrReplace";
    /// <summary>Once per branch (2026-12-11): every code issued before 2026-12-07 was checked with the scanner's reader.</summary>
    public const string QrCheck = "QrCheck";
}

/// <summary>What staff did about an at-risk athlete (Lab 2 revision: actions are typed so their results can be compared).</summary>
public static class RetentionActionTypes
{
    public const string Call = "Call";
    public const string Message = "Message";
    public const string Email = "Email";
    public const string InPerson = "InPerson";
    public const string PromoOffer = "PromoOffer";
    public const string ScheduleChange = "ScheduleChange";
    public const string Other = "Other";
    public static readonly string[] All = [Call, Message, Email, InPerson, PromoOffer, ScheduleChange, Other];
}

/// <summary>What a campaign is for; it decides which outcome counts as its success.</summary>
public static class CampaignGoals
{
    /// <summary>Members whose period ends soon: success = renewed.</summary>
    public const string Renewal = "Renewal";
    /// <summary>Members who lapsed: success = renewed or came back.</summary>
    public const string WinBack = "WinBack";
    /// <summary>Open leads: success = became an athlete.</summary>
    public const string Conversion = "Conversion";
    /// <summary>Members at risk now: success = came back or renewed.</summary>
    public const string AtRisk = "AtRisk";
    /// <summary>Everyone, ahead of a slow month: success = came back, renewed or used the promo.</summary>
    public const string Seasonal = "Seasonal";
    public static readonly string[] All = [Renewal, WinBack, Conversion, AtRisk, Seasonal];
}

public static class CampaignStatuses
{
    public const string Draft = "Draft";
    public const string Active = "Active";
    /// <summary>Its measurement window is over; each target's outcome is kept as it was then.</summary>
    public const string Ended = "Ended";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = [Draft, Active, Ended, Cancelled];
}

public static class CampaignOutcomes
{
    public const string Renewed = "Renewed";
    public const string Returned = "Returned";
    public const string Converted = "Converted";
    public const string UsedPromo = "UsedPromo";
    public const string NoResponse = "NoResponse";
    public static readonly string[] All = [Renewed, Returned, Converted, UsedPromo, NoResponse];
}

/// <summary>Situations in the data that suggest a campaign (worked out live, never stored).</summary>
public static class OpportunityCodes
{
    public const string RenewalRisk = "RenewalRisk";
    public const string PlanSlipping = "PlanSlipping";
    public const string WeakLeadSource = "WeakLeadSource";
    public const string WinBack = "WinBack";
    public const string SeasonalDip = "SeasonalDip";
    public const string AtRiskCluster = "AtRiskCluster";
}
