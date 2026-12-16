using NTA.DOMAIN.Common;

namespace NTA.APPLICATION.Common;

/// <summary>A dropdown entry: stored value + label shown to staff. Value null = "All" / none.</summary>
public sealed record ListOption(object? Value, string Label)
{
    public override string ToString() => Label;

    public static List<ListOption> FromCodes(IEnumerable<string> codes, Func<string, string> label) =>
        codes.Select(c => new ListOption(c, label(c))).ToList();

    public static List<ListOption> WithAll(IEnumerable<ListOption> options, string allLabel = "All")
    {
        var list = new List<ListOption> { new(null, allLabel) };
        list.AddRange(options);
        return list;
    }
}

/// <summary>Human-readable labels for stored codes (e.g. "WalkIn" → "Walk-in").</summary>
public static class Labels
{
    public static string Role(string code) => code switch
    {
        UserRoles.DeskStaff => "Desk Staff",
        _ => code
    };

    public static string LeadSource(string code) => code == LeadSources.WalkIn ? "Walk-in" : code;

    public static string LeadStatus(string code) => code == LeadStatuses.FollowUp ? "Follow-up" : code;

    public static string TrialStatus(string code) => code == TrialStatuses.NoShow ? "No-Show" : code;

    public static string ChargeType(string code) => code switch
    {
        ChargeTypes.WalkIn => "Walk-in",
        ChargeTypes.PromotionTest => "Promotion Test",
        _ => code
    };

    public static string DenialReason(string? code) => code switch
    {
        null => "",
        DenialReasons.ExpiredMembership => "Expired / suspended membership",
        DenialReasons.UnpaidBalance => "Unpaid balance",
        DenialReasons.Both => "Expired membership + unpaid balance",
        _ => code
    };

    public static string FeedbackStatus(string code) => code == FeedbackStatuses.UnderReview ? "Under Review" : code;

    public static string EmailStatus(string code) => code == EmailStatuses.DraftPendingReview ? "Draft - Pending Review" : code;

    public static string LicenceStatus(NTA.DOMAIN.Licensing.LicenceStatus status) => status switch
    {
        NTA.DOMAIN.Licensing.LicenceStatus.Grace => "subscription ended, grace period",
        NTA.DOMAIN.Licensing.LicenceStatus.Lapsed => "subscription lapsed",
        NTA.DOMAIN.Licensing.LicenceStatus.Suspended => "account suspended by the provider",
        _ => "active"
    };

    public static string AuditAction(string code) => code switch
    {
        AuditActions.ConvertLead => "Lead converted",
        AuditActions.CheckInOverride => "Override approved",
        AuditActions.OverrideRequest => "Override requested",
        AuditActions.OverrideReject => "Override rejected",
        AuditActions.PaymentVoid => "Payment voided",
        AuditActions.ChargeVoid => "Charge voided",
        AuditActions.FeedbackResolve => "Feedback closed",
        AuditActions.MembershipSuspend => "Membership suspended",
        AuditActions.MembershipReinstate => "Membership reinstated",
        AuditActions.Create => "Created",
        AuditActions.Update => "Updated",
        AuditActions.Activate => "Activated",
        AuditActions.Deactivate => "Deactivated",
        AuditActions.PasswordReset => "Password reset",
        AuditActions.PriceChange => "Price changed",
        AuditActions.PaymentRecord => "Payment recorded",
        AuditActions.RefundRecord => "Refund recorded",
        AuditActions.MembershipCancel => "Membership cancelled",
        AuditActions.EventCreate => "Event created",
        AuditActions.EventUpdate => "Event updated",
        AuditActions.EventCancel => "Event cancelled",
        AuditActions.EventEnlist => "Athletes enlisted",
        AuditActions.EventWithdraw => "Athlete withdrawn",
        AuditActions.FeeWaive => "Fee waived",
        AuditActions.UnpaidAllowed => "Unpaid entry allowed",
        AuditActions.TestResults => "Test results recorded",
        AuditActions.Promotion => "Athlete promoted",
        AuditActions.ResultCorrect => "Test result corrected",
        AuditActions.BeltCorrect => "Belt corrected",
        AuditActions.RosterSubmit => "Roster submitted",
        AuditActions.RosterReopen => "Roster reopened",
        AuditActions.RetentionAction => "Retention action logged",
        AuditActions.RetentionDismiss => "Retention flag dismissed",
        AuditActions.StockMove => "Stock movement",
        AuditActions.EmailApprove => "Email approved",
        AuditActions.EmailSend => "Email sent",
        AuditActions.EmailFail => "Email failed",
        AuditActions.EmailDiscard => "Email discarded",
        AuditActions.FeedbackReview => "Feedback under review",
        AuditActions.RuleSuggestionApplied => "Rule set from evidence",
        AuditActions.CampaignCreate => "Campaign created",
        AuditActions.CampaignStart => "Campaign started",
        AuditActions.CampaignEnd => "Campaign ended",
        AuditActions.CampaignCancel => "Campaign cancelled",
        AuditActions.ReportExport => "Report exported",
        AuditActions.BranchRequest => "Branch requested",
        AuditActions.BranchRequestCancel => "Branch request withdrawn",
        AuditActions.PhotoAdd => "Photo added",
        AuditActions.PhotoChange => "Photo changed",
        AuditActions.PhotoRemove => "Photo removed",
        AuditActions.QrReplace => "QR code replaced",
        AuditActions.QrCheck => "QR codes checked",
        _ => code
    };

    public static string EmailTemplate(string code) => code switch
    {
        EmailTemplateTypes.LeadFollowUp => "Lead Follow-up",
        EmailTemplateTypes.MembershipRenewal => "Membership Renewal Reminder",
        EmailTemplateTypes.AtRiskCheckIn => "At-Risk Check-in",
        EmailTemplateTypes.PromotionEligibility => "Promotion Eligibility",
        EmailTemplateTypes.TournamentReminder => "Tournament Reminder",
        EmailTemplateTypes.TrialReminder => "Trial Reminder",
        EmailTemplateTypes.TrialNoShowFollowUp => "Trial No-Show Follow-up",
        EmailTemplateTypes.AbsenceFollowUp => "We Miss You (Absence)",
        EmailTemplateTypes.Welcome => "Welcome",
        EmailTemplateTypes.MembershipExpired => "Membership Expired",
        EmailTemplateTypes.PaymentDue => "Payment Due Soon",
        EmailTemplateTypes.PaymentOverdue => "Payment Overdue",
        EmailTemplateTypes.PromotionTestReminder => "Promotion Test Reminder",
        EmailTemplateTypes.PromotionPassed => "Promotion Passed",
        EmailTemplateTypes.PromotionFailed => "Promotion Not Passed",
        EmailTemplateTypes.Campaign => "Campaign",
        _ => code
    };

    public static string RefundKind(string code) => code switch
    {
        RefundKinds.EventWithdrawal => "Withdrawn from event",
        RefundKinds.EventCancelled => "Event cancelled",
        RefundKinds.MembershipCancelled => "Membership cancelled",
        _ => code
    };

    public static string RetentionStatus(string code) => code == RetentionFlagStatuses.ActionTaken ? "Action taken" : code;

    public static string RetentionOutcome(string? code) => code switch
    {
        null => "",
        RetentionOutcomes.Returned => "Came back to class",
        RetentionOutcomes.Renewed => "Renewed",
        RetentionOutcomes.ReturnedAndRenewed => "Came back and renewed",
        RetentionOutcomes.Settled => "Balance settled",
        RetentionOutcomes.NoLongerMatches => "No longer matches a rule",
        RetentionOutcomes.MembershipCancelled => "Membership cancelled (left the club)",
        _ => code
    };

    public static string AtRiskRule(string code) => code switch
    {
        RiskRuleTypes.AtRiskNoAttendance => "No attendance",
        RiskRuleTypes.AtRiskNotRenewed => "Membership not renewed",
        RiskRuleTypes.AtRiskUnpaid => "Unpaid balance",
        RiskRuleTypes.AtRiskAttendanceDrop => "Attendance dropping",
        RiskRuleTypes.AtRiskStopAfter => "Stop flagging after",
        _ => code
    };

    public static string RetentionActionType(string code) => code switch
    {
        RetentionActionTypes.Call => "Phone call",
        RetentionActionTypes.Message => "Text / chat message",
        RetentionActionTypes.Email => "Email",
        RetentionActionTypes.InPerson => "Talked in person",
        RetentionActionTypes.PromoOffer => "Offered a promo",
        RetentionActionTypes.ScheduleChange => "Changed class schedule",
        _ => code
    };

    /// <summary>The sort of deal a promo is (PromoKinds).</summary>
    public static string PromoKind(string? code) => code switch
    {
        PromoKinds.Seasonal => "Seasonal or holiday",
        PromoKinds.Loyalty => "Loyalty reward",
        PromoKinds.EarlyRenewal => "Early renewal",
        PromoKinds.WinBack => "Welcome back (lapsed members)",
        PromoKinds.Welcome => "New member welcome",
        PromoKinds.Event => "Special event",
        _ => "General discount"
    };

    /// <summary>Who may use a promo (PromoEligibility).</summary>
    public static string OfferWho(string? code) =>
        code == DOMAIN.Common.PromoEligibility.CampaignOnly ? "Only people a campaign sends it to" : "Everyone";

    public static string CampaignGoal(string code) => code switch
    {
        CampaignGoals.Renewal => "Get renewals",
        CampaignGoals.WinBack => "Win back lapsed athletes",
        CampaignGoals.Conversion => "Convert leads",
        CampaignGoals.AtRisk => "Keep at-risk athletes",
        CampaignGoals.Seasonal => "Lift a slow month",
        _ => code
    };

    public static string CampaignOutcome(string? code) => code switch
    {
        null => "Waiting",
        CampaignOutcomes.Returned => "Came back to class",
        CampaignOutcomes.UsedPromo => "Used the offer",
        CampaignOutcomes.NoResponse => "No response",
        _ => code
    };

    public static string Opportunity(string code) => code switch
    {
        OpportunityCodes.RenewalRisk => "Renewals due soon",
        OpportunityCodes.PlanSlipping => "A plan is renewing less",
        OpportunityCodes.WeakLeadSource => "A lead source converts poorly",
        OpportunityCodes.WinBack => "Recently lapsed athletes",
        OpportunityCodes.SeasonalDip => "A slow month is coming",
        OpportunityCodes.AtRiskCluster => "Several flags for the same reason",
        _ => code
    };

    public static string MovementType(string code) => code == EquipmentMovementTypes.In ? "Stock in" : code;
}
