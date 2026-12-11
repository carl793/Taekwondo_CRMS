using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;

namespace NTA.APPLICATION.Services;

/// <summary>
/// A kind of event that makes the system draft an email (stored as RiskRuleConfig.RuleType; the
/// condition, e.g. "3 days", is RiskRuleConfig.ThresholdValue). Each automatic email owns one
/// trigger. <paramref name="Features"/> must all be in the plan for the kind to be offered.
/// </summary>
public sealed record EmailTriggerKind(
    string Code, string Name, string[] Features, string Recipient,
    bool HasDays, int DefaultDays, int MinDays, int MaxDays, string DaysFormat, string EventText,
    string[] Placeholders, string DefaultSubject, string DefaultBody)
{
    /// <summary>About a lead (a Basic club may add its own emails for these; athlete emails need the Standard plan).</summary>
    public bool ForLeads => Recipient == EmailRecipientTypes.Lead;

    /// <summary>"3 days before a membership expires", "When a trial is marked No-Show"…</summary>
    public string Describe(decimal days) => HasDays ? string.Format(DaysFormat, (int)days, (int)days == 1 ? "" : "s") : EventText;
}

/// <summary>A built-in automatic email (seeded for every club; its wording falls back to the kind's text).</summary>
public sealed record BuiltInEmail(string TemplateType, string TriggerKind);

/// <summary>
/// The automatic-email catalog: trigger kinds, built-in emails and their default wording, and the
/// placeholder rendering. Drafts are NEVER sent automatically — staff review each in Leads → Emails.
/// Kinds from the Standard plan list a Standard feature, so they don't exist for a Basic club.
/// In every athlete email {Recipient} is the guardian's name for minors, else the first name.
/// </summary>
public static class EmailTemplates
{
    private static readonly string Nl = Environment.NewLine;
    private static readonly string[] TrialPlaceholders = ["{FirstName}", "{LastName}", "{TrialDateTime}", "{ClubName}"];

    public static readonly IReadOnlyList<EmailTriggerKind> Kinds =
    [
        new(RiskRuleTypes.TrialReminderLeadDays, "Before a booked free trial", [Features.TrialBookings, Features.Emails],
            EmailRecipientTypes.Lead, true, 1, 1, 14, "{0} day{1} before a booked free trial", "",
            TrialPlaceholders,
            "Reminder: your free trial class",
            $"Hi {{FirstName}},{Nl}{Nl}This is a friendly reminder of your free trial class on {{TrialDateTime}}.{Nl}{Nl}" +
            $"Please wear comfortable clothes and arrive about 10 minutes early. If you need to change the time, just reply to this email.{Nl}{Nl}" +
            $"See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.TrialNoShowFollowUp, "Trial marked No-Show", [Features.TrialBookings, Features.Emails],
            EmailRecipientTypes.Lead, false, 0, 0, 0, "", "When a free trial is marked No-Show",
            TrialPlaceholders,
            "We missed you at your free trial class",
            $"Hi {{FirstName}},{Nl}{Nl}We had you booked for a free trial class on {{TrialDateTime}}, but it looks like you weren't able to make it. No problem at all!{Nl}{Nl}" +
            $"Reply to this email or give us a call and we'll find another time that works for you.{Nl}{Nl}" +
            $"See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.MembershipExpiringDays, "Membership expiring", [Features.Registration, Features.Emails],
            EmailRecipientTypes.Athlete, true, 3, 1, 60, "{0} day{1} before a membership expires", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{ExpiryDate}", "{DaysLeft}", "{PlanName}", "{ClubName}"],
            "Your membership expires on {ExpiryDate}",
            $"Hi {{FirstName}},{Nl}{Nl}Your {{PlanName}} membership expires on {{ExpiryDate}} ({{DaysLeft}} day(s) from now).{Nl}{Nl}" +
            $"Renew at the front desk before then to keep training without interruption. After the expiry date, check-in is no longer allowed until the membership is renewed.{Nl}{Nl}" +
            $"See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.NoAttendanceDays, "No attendance", [Features.Attendance, Features.Emails],
            EmailRecipientTypes.Athlete, true, 7, 1, 90, "No check-in for {0} day{1} (active members)", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{DaysAbsent}", "{LastCheckIn}", "{ClubName}"],
            "We miss you on the mat, {FirstName}",
            $"Hi {{FirstName}},{Nl}{Nl}We haven't seen you in class for {{DaysAbsent}} days (last check-in: {{LastCheckIn}}).{Nl}{Nl}" +
            $"Is everything all right? Your membership is still active, so you're welcome back any time. Reply to this email if there's anything we can help with.{Nl}{Nl}" +
            $"See you on the mat,{Nl}{{ClubName}}"),

        // ---- Standard plan and up
        new(RiskRuleTypes.Welcome, "Athlete registered", [Features.Registration, Features.Emails, Features.RetentionActions],
            EmailRecipientTypes.Athlete, false, 0, 0, 0, "", "When an athlete is registered or converted from a lead",
            ["{FirstName}", "{LastName}", "{Recipient}", "{PlanName}", "{StartDate}", "{ExpiryDate}", "{BeltRank}", "{ClubName}"],
            "Welcome to {ClubName}, {FirstName}!",
            $"Hi {{Recipient}},{Nl}{Nl}Welcome to {{ClubName}}! {{FirstName}} is enrolled on the {{PlanName}} plan ({{StartDate}} to {{ExpiryDate}}) and starts as a {{BeltRank}} belt.{Nl}{Nl}" +
            $"Please bring a water bottle and arrive 10 minutes before class. Check in at the front desk each time you train by showing the QR code in this email: every session counts toward the next belt test.{Nl}{Nl}" +
            $"Questions? Just reply to this email.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.MembershipExpiredDays, "Membership expired", [Features.Registration, Features.Emails, Features.RetentionActions],
            EmailRecipientTypes.Athlete, true, 3, 1, 60, "{0} day{1} after a membership expired without renewal", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{ExpiryDate}", "{DaysSince}", "{PlanName}", "{ClubName}"],
            "{FirstName}'s membership has expired",
            $"Hi {{Recipient}},{Nl}{Nl}{{FirstName}}'s {{PlanName}} membership expired on {{ExpiryDate}}, {{DaysSince}} day(s) ago.{Nl}{Nl}" +
            $"We'd love to have {{FirstName}} back. Renew at the front desk any time, and earlier sessions toward the next belt still count.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.PaymentDueDays, "Payment due soon", [Features.Payments, Features.Emails, Features.RetentionActions],
            EmailRecipientTypes.Athlete, true, 3, 1, 30, "{0} day{1} before an unpaid charge is due", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{ChargeFor}", "{Amount}", "{DueDate}", "{ClubName}"],
            "Payment due on {DueDate}: {ChargeFor}",
            $"Hi {{Recipient}},{Nl}{Nl}A friendly reminder that {{Amount}} for {{ChargeFor}} ({{FirstName}}) is due on {{DueDate}}.{Nl}{Nl}" +
            $"You can pay at the front desk. If you already paid, please disregard this message.{Nl}{Nl}Thank you,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.PaymentOverdueDays, "Payment overdue", [Features.Payments, Features.Emails, Features.RetentionActions],
            EmailRecipientTypes.Athlete, true, 3, 1, 60, "{0} day{1} after an unpaid charge was due", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{ChargeFor}", "{Amount}", "{DueDate}", "{ClubName}"],
            "Overdue payment: {ChargeFor}",
            $"Hi {{Recipient}},{Nl}{Nl}Our records show that {{Amount}} for {{ChargeFor}} ({{FirstName}}) was due on {{DueDate}} and is still unpaid.{Nl}{Nl}" +
            $"Please settle it at the front desk, or reply to this email if you think this is a mistake.{Nl}{Nl}Thank you,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.LeadFollowUpDays, "Lead without contact", [Features.Leads, Features.Emails, Features.RetentionActions],
            EmailRecipientTypes.Lead, true, 5, 1, 60, "A lead untouched for {0} day{1}", "",
            ["{FirstName}", "{LastName}", "{ClubName}"],
            "Still interested in taekwondo, {FirstName}?",
            $"Hi {{FirstName}},{Nl}{Nl}Thank you for your interest in {{ClubName}}. We haven't heard from you in a while and wanted to check whether you still have questions about our classes.{Nl}{Nl}" +
            $"Your first class is free. Reply to this email and we'll book a time that suits you.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.PromotionEligible, "Ready for a promotion test", [Features.PromotionTests, Features.Emails],
            EmailRecipientTypes.Athlete, false, 0, 0, 0, "", "When an athlete reaches the sessions needed for the next belt",
            ["{FirstName}", "{LastName}", "{Recipient}", "{BeltRank}", "{NextBelt}", "{Sessions}", "{ClubName}"],
            "{FirstName} is ready to test for {NextBelt}",
            $"Hi {{Recipient}},{Nl}{Nl}Great work! {{FirstName}} has completed {{Sessions}} sessions as a {{BeltRank}} belt and can now test for {{NextBelt}}.{Nl}{Nl}" +
            $"Ask at the front desk about the next promotion test.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.PromotionTestReminderDays, "Before a promotion test", [Features.PromotionTests, Features.Emails],
            EmailRecipientTypes.Athlete, true, 3, 1, 30, "{0} day{1} before a promotion test (each participant)", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{EventName}", "{EventDate}", "{Venue}", "{BeltRank}", "{NextBelt}", "{Fee}", "{ClubName}"],
            "Promotion test on {EventDate}",
            $"Hi {{Recipient}},{Nl}{Nl}{{FirstName}} is listed for {{EventName}} on {{EventDate}} at {{Venue}}, testing from {{BeltRank}} to {{NextBelt}}.{Nl}{Nl}" +
            $"Fee: {{Fee}}. Please arrive 30 minutes early in full uniform.{Nl}{Nl}Good luck!{Nl}{{ClubName}}"),
        new(RiskRuleTypes.PromotionPassed, "Promotion test passed", [Features.PromotionTests, Features.Emails],
            EmailRecipientTypes.Athlete, false, 0, 0, 0, "", "When an athlete passes a promotion test",
            ["{FirstName}", "{LastName}", "{Recipient}", "{EventName}", "{EventDate}", "{BeltRank}", "{NextBelt}", "{ClubName}"],
            "Congratulations, {FirstName}: {NextBelt} belt!",
            $"Hi {{Recipient}},{Nl}{Nl}Congratulations! {{FirstName}} passed {{EventName}} on {{EventDate}} and is now a {{NextBelt}} belt.{Nl}{Nl}" +
            $"We are proud of the hard work behind this promotion. Session counting for the next belt starts again today.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.PromotionFailed, "Promotion test not passed", [Features.PromotionTests, Features.Emails],
            EmailRecipientTypes.Athlete, false, 0, 0, 0, "", "When an athlete does not pass a promotion test",
            ["{FirstName}", "{LastName}", "{Recipient}", "{EventName}", "{EventDate}", "{BeltRank}", "{NextBelt}", "{ClubName}"],
            "About {FirstName}'s promotion test",
            $"Hi {{Recipient}},{Nl}{Nl}Thank you for taking part in {{EventName}} on {{EventDate}}. {{FirstName}} did not pass for {{NextBelt}} this time.{Nl}{Nl}" +
            $"All sessions so far are kept, so {{FirstName}} can test again at the next event. Please talk to the coach about what to work on.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.TournamentReminderDays, "Before a tournament", [Features.TournamentRosters, Features.Emails],
            EmailRecipientTypes.Athlete, true, 3, 1, 30, "{0} day{1} before a tournament (each roster entry)", "",
            ["{FirstName}", "{LastName}", "{Recipient}", "{EventName}", "{EventDate}", "{Venue}", "{Division}", "{Fee}", "{ClubName}"],
            "{EventName} on {EventDate}",
            $"Hi {{Recipient}},{Nl}{Nl}{{FirstName}} is on our roster for {{EventName}} on {{EventDate}} at {{Venue}}.{Nl}Division: {{Division}}.{Nl}Fee: {{Fee}}.{Nl}{Nl}" +
            $"Please arrive early for the weigh-in and bring a valid ID.{Nl}{Nl}See you there,{Nl}{{ClubName}}"),
        new(RiskRuleTypes.AtRiskFlagOpened, "Athlete at risk", [Features.RetentionActions, Features.Emails],
            EmailRecipientTypes.Athlete, false, 0, 0, 0, "", "When an athlete is flagged in At-Risk & Retention",
            ["{FirstName}", "{LastName}", "{Recipient}", "{LastCheckIn}", "{ClubName}"],
            "How is {FirstName} doing?",
            $"Hi {{Recipient}},{Nl}{Nl}We noticed {{FirstName}} hasn't been with us lately (last check-in: {{LastCheckIn}}) and wanted to see how things are going.{Nl}{Nl}" +
            $"If a different schedule, a pause or anything else would help, reply to this email and we'll work it out together.{Nl}{Nl}See you on the mat,{Nl}{{ClubName}}")
    ];

    /// <summary>Seeded for every club; each gets its own trigger.</summary>
    public static readonly IReadOnlyList<BuiltInEmail> BuiltIns =
    [
        new(EmailTemplateTypes.TrialReminder, RiskRuleTypes.TrialReminderLeadDays),
        new(EmailTemplateTypes.TrialNoShowFollowUp, RiskRuleTypes.TrialNoShowFollowUp),
        new(EmailTemplateTypes.MembershipRenewal, RiskRuleTypes.MembershipExpiringDays),
        new(EmailTemplateTypes.AbsenceFollowUp, RiskRuleTypes.NoAttendanceDays),
        new(EmailTemplateTypes.Welcome, RiskRuleTypes.Welcome),
        new(EmailTemplateTypes.MembershipExpired, RiskRuleTypes.MembershipExpiredDays),
        new(EmailTemplateTypes.PaymentDue, RiskRuleTypes.PaymentDueDays),
        new(EmailTemplateTypes.PaymentOverdue, RiskRuleTypes.PaymentOverdueDays),
        new(EmailTemplateTypes.LeadFollowUp, RiskRuleTypes.LeadFollowUpDays),
        new(EmailTemplateTypes.PromotionEligibility, RiskRuleTypes.PromotionEligible),
        new(EmailTemplateTypes.PromotionTestReminder, RiskRuleTypes.PromotionTestReminderDays),
        new(EmailTemplateTypes.PromotionPassed, RiskRuleTypes.PromotionPassed),
        new(EmailTemplateTypes.PromotionFailed, RiskRuleTypes.PromotionFailed),
        new(EmailTemplateTypes.TournamentReminder, RiskRuleTypes.TournamentReminderDays),
        new(EmailTemplateTypes.AtRiskCheckIn, RiskRuleTypes.AtRiskFlagOpened)
    ];

    public const string CustomPrefix = "Custom-";

    public static EmailTriggerKind? Kind(string? code) => Kinds.FirstOrDefault(k => k.Code == code);
    public static BuiltInEmail? BuiltIn(string? templateType) => BuiltIns.FirstOrDefault(b => b.TemplateType == templateType);

    /// <summary>The name staff see: the club's own name, else the built-in label.</summary>
    public static string DisplayName(EmailTemplateConfig t) => string.IsNullOrWhiteSpace(t.Name) ? Labels.EmailTemplate(t.TemplateType) : t.Name!;

    /// <summary>Subject and body: the email's own wording, else its trigger kind's default text.</summary>
    public static (string Subject, string Body) Render(EmailTriggerKind kind, string? subject, string? body, IReadOnlyDictionary<string, string> values)
    {
        var s = string.IsNullOrWhiteSpace(subject) ? kind.DefaultSubject : subject!;
        var b = string.IsNullOrWhiteSpace(body) ? kind.DefaultBody : body!;
        foreach (var (key, value) in values)
        {
            s = s.Replace(key, value);
            b = b.Replace(key, value);
        }
        return (s, b);
    }

    public static Dictionary<string, string> TrialValues(Lead lead, TrialSession trial, string clubName) => new()
    {
        ["{FirstName}"] = lead.FirstName,
        ["{LastName}"] = lead.LastName,
        ["{TrialDateTime}"] = AppClock.FormatDateTime(trial.ScheduledAt),
        ["{ClubName}"] = clubName
    };

    /// <summary>Who an athlete email speaks to: the guardian of a minor, else the athlete.</summary>
    public static string RecipientName(Athlete a) =>
        a.GuardianName is { Length: > 0 } guardian && AthleteRules.RequiresGuardian(a.Birthdate, AppClock.Today) ? guardian : a.FirstName;

    /// <summary>The placeholders every athlete email has.</summary>
    public static Dictionary<string, string> AthleteValues(Athlete a, string clubName) => new()
    {
        ["{FirstName}"] = a.FirstName,
        ["{LastName}"] = a.LastName,
        ["{Recipient}"] = RecipientName(a),
        ["{ClubName}"] = clubName
    };

    /// <summary>Sample values for the editor's preview.</summary>
    public static Dictionary<string, string> SampleValues(string clubName) => new()
    {
        ["{FirstName}"] = "Maria",
        ["{LastName}"] = "Santos",
        ["{TrialDateTime}"] = AppClock.FormatDateTime(AppClock.UtcNow.Date.AddDays(1).AddHours(9)),
        ["{ExpiryDate}"] = AppClock.FormatDate(AppClock.Today.AddDays(3)),
        ["{DaysLeft}"] = "3",
        ["{PlanName}"] = "Monthly",
        ["{DaysAbsent}"] = "9",
        ["{LastCheckIn}"] = AppClock.FormatDate(AppClock.Today.AddDays(-9)),
        ["{Recipient}"] = "Mrs. Santos",
        ["{StartDate}"] = AppClock.FormatDate(AppClock.Today),
        ["{BeltRank}"] = "White",
        ["{NextBelt}"] = "Yellow",
        ["{Sessions}"] = "20",
        ["{DaysSince}"] = "3",
        ["{ChargeFor}"] = "Tournament: Davao Open",
        ["{Amount}"] = AppClock.FormatMoney(1500m),
        ["{DueDate}"] = AppClock.FormatDate(AppClock.Today.AddDays(3)),
        ["{EventName}"] = "Davao Open",
        ["{EventDate}"] = AppClock.FormatDate(AppClock.Today.AddDays(10)),
        ["{Venue}"] = "City Gym",
        ["{Division}"] = "Adults Women's Advanced - Bantam",
        ["{Fee}"] = AppClock.FormatMoney(1500m),
        ["{ClubName}"] = clubName
    };
}
