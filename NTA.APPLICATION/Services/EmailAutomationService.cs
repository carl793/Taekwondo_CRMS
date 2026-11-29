using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>One drafting run: how many drafts were created, and how many were due but have no address.</summary>
public sealed record DraftRun(int Drafted, int NoAddress);

/// <summary>
/// Drafts the automatic emails (Configuration → Automatic emails). Every draft is
/// Draft-PendingReview: nothing is sent until staff review it in Leads → Emails.
/// Day kinds run at sign-in and whenever the Emails tab opens (no timer); event kinds draft in the
/// same save as the event. Each draft carries a SourceKey (what it is about), unique per email and
/// recipient in the database, so it is drafted once however many PCs sign in at the same moment,
/// and a discarded draft is not drafted again.
/// Athletes are emailed only if they have an address and agreed to email updates (EmailOptIn).
/// </summary>
public sealed class EmailAutomationService : ServiceBase
{
    private const string OncePerSituation = "IX_EmailLogs_TemplateType_RecipientType_RecipientId_SourceKey";
    /// <summary>A first run after an update doesn't email about old events: only this many days back.</summary>
    private const int LookBackDays = 30;

    public EmailAutomationService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    /// <summary>An active automatic email with its trigger, usable under the current plan.</summary>
    internal sealed record ActiveEmail(EmailTemplateConfig Template, RiskRuleConfig Rule, EmailTriggerKind Kind)
    {
        public int Days => (int)Rule.ThresholdValue;
    }

    /// <summary>A draft that is due. LegacySince: a draft from before SourceKeys existed counts if it is this recent.</summary>
    private sealed record Due(string RecipientType, Guid RecipientId, string Key, bool HasAddress, Func<Dictionary<string, string>> Values, DateTime? LegacySince = null);

    /// <summary>Active emails whose trigger kind the plan fully allows (write access: drafting is a change).</summary>
    internal static List<ActiveEmail> Active(BranchDbContext db, UserSession session, string? kindCode = null)
    {
        var rules = db.RiskRuleConfigs.AsNoTracking().ToList();
        return db.EmailTemplateConfigs.AsNoTracking().Where(t => t.IsActive && t.TriggerRuleId != null).ToList()
            .Select(t => (Template: t, Rule: rules.FirstOrDefault(r => r.RuleId == t.TriggerRuleId)))
            .Where(x => x.Rule is not null)
            .Select(x => (x.Template, Rule: x.Rule!, Kind: EmailTemplates.Kind(x.Rule!.RuleType)))
            .Where(x => x.Kind is not null && (kindCode is null || x.Kind.Code == kindCode) && x.Kind.Features.All(session.CanWrite))
            .Select(x => new ActiveEmail(x.Template, x.Rule, x.Kind!))
            .ToList();
    }

    /// <summary>Drafts everything that is due. Returns how many drafts were created.</summary>
    public int GenerateDue() => Run().Drafted;

    /// <summary>Drafts everything that is due, and counts who could not be emailed for lack of an address.</summary>
    public DraftRun Run()
    {
        // Another PC may draft the same email at the same moment: the unique index refuses the whole
        // save, so look again (its drafts are visible now) and add what is still missing.
        for (var attempt = 1; ; attempt++)
        {
            using var db = Databases.Branch();
            var (drafts, noAddress) = Collect(db);
            if (drafts.Count == 0) return new DraftRun(0, noAddress);
            db.EmailLogs.AddRange(drafts);
            try
            {
                db.SaveChanges();
                return new DraftRun(drafts.Count, noAddress);
            }
            catch (DbUpdateException ex) when (IsDuplicate(ex, OncePerSituation) && attempt < 5)
            {
                Thread.Sleep(20 * attempt);
            }
        }
    }

    private (List<EmailLog> Drafts, int NoAddress) Collect(BranchDbContext db)
    {
        var drafts = new List<EmailLog>();
        var noAddress = 0;
        var emails = Active(db, Session);
        if (emails.Count == 0) return (drafts, 0);
        var lookups = LoadLookups();
        foreach (var email in emails)
        {
            IEnumerable<Due> due = email.Kind.Code switch
            {
                RiskRuleTypes.TrialReminderLeadDays => TrialReminders(db, email),
                RiskRuleTypes.MembershipExpiringDays => Expiring(db, email, lookups),
                RiskRuleTypes.NoAttendanceDays => Absences(db, email),
                RiskRuleTypes.MembershipExpiredDays => Expired(db, email, lookups),
                RiskRuleTypes.PaymentDueDays => PaymentsDue(db, email, lookups),
                RiskRuleTypes.PaymentOverdueDays => PaymentsOverdue(db, email, lookups),
                RiskRuleTypes.LeadFollowUpDays => LeadFollowUps(db, email),
                RiskRuleTypes.PromotionEligible => Eligible(db, lookups),
                RiskRuleTypes.PromotionTestReminderDays => TestReminders(db, email, lookups),
                RiskRuleTypes.TournamentReminderDays => TournamentReminders(db, email, lookups),
                _ => []   // event kinds are drafted when the event happens
            };
            var list = due.ToList();
            if (list.Count == 0) continue;
            var existing = db.EmailLogs.AsNoTracking().IgnoreQueryFilters()
                .Where(e => e.TemplateType == email.Template.TemplateType)
                .Select(e => new { e.RecipientType, e.RecipientId, e.SourceKey, e.CreatedAt }).ToList()
                .ToLookup(e => (e.RecipientType, e.RecipientId));
            foreach (var d in list)
            {
                var earlier = existing[(d.RecipientType, d.RecipientId)].ToList();
                if (earlier.Any(e => e.SourceKey == d.Key)) continue;
                if (d.LegacySince is { } since && earlier.Any(e => e.SourceKey is null && e.CreatedAt >= since)) continue;
                if (!d.HasAddress) { noAddress++; continue; }
                drafts.Add(Draft(email, d.RecipientType, d.RecipientId, d.Key, d.Values()));
            }
        }
        return (drafts, noAddress);
    }

    // ------------------------------------------------------------------ event kinds (caller saves)

    /// <summary>Drafts the No-Show follow-ups for a trial just marked No-Show (same unit of work).</summary>
    internal static void OnTrialNoShow(BranchDbContext db, UserSession session, Lead lead, TrialSession trial)
    {
        if (string.IsNullOrWhiteSpace(lead.Email)) return;
        foreach (var email in Active(db, session, RiskRuleTypes.TrialNoShowFollowUp))
            AddOnce(db, email, EmailRecipientTypes.Lead, lead.LeadId, $"noshow:{trial.TrialId:N}", EmailTemplates.TrialValues(lead, trial, session.CompanyName));
    }

    /// <summary>Welcome email for an athlete just registered or converted.</summary>
    internal static void OnRegistered(BranchDbContext db, UserSession session, Athlete athlete)
    {
        if (!Reachable(athlete)) return;
        var emails = Active(db, session, RiskRuleTypes.Welcome);
        if (emails.Count == 0) return;
        var plan = db.MembershipPlans.AsNoTracking().Where(p => p.PlanId == athlete.MembershipPlanId).Select(p => p.Name).FirstOrDefault();
        var belt = db.BeltRanks.AsNoTracking().Where(b => b.BeltRankId == athlete.BeltRankId).Select(b => b.Name).FirstOrDefault();
        var values = EmailTemplates.AthleteValues(athlete, session.CompanyName);
        values["{PlanName}"] = plan ?? "";
        values["{BeltRank}"] = belt ?? "";
        values["{StartDate}"] = AppClock.FormatDate(athlete.MembershipStartDate);
        values["{ExpiryDate}"] = AppClock.FormatDate(athlete.MembershipExpiryDate);
        foreach (var email in emails)
            AddOnce(db, email, EmailRecipientTypes.Athlete, athlete.AthleteId, $"welcome:{athlete.AthleteId:N}", values);
    }

    /// <summary>Result email of a promotion test. Returns how many drafts were added.</summary>
    internal static int OnPromotionResult(BranchDbContext db, UserSession session, Athlete athlete, PromotionTestEvent e,
        PromotionTestParticipant p, TenantLookups lookups, bool passed)
    {
        if (!Reachable(athlete)) return 0;
        var values = EmailTemplates.AthleteValues(athlete, session.CompanyName);
        values["{EventName}"] = e.Name;
        values["{EventDate}"] = AppClock.FormatDate(e.EventDate);
        values["{BeltRank}"] = lookups.BeltRankName(p.FromBeltRankId);
        values["{NextBelt}"] = lookups.BeltRankName(p.TargetBeltRankId);
        return Active(db, session, passed ? RiskRuleTypes.PromotionPassed : RiskRuleTypes.PromotionFailed)
            .Count(email => AddOnce(db, email, EmailRecipientTypes.Athlete, athlete.AthleteId, $"result:{p.ParticipantId:N}", values));
    }

    /// <summary>
    /// At-risk email for a flag just opened, unless the athlete was already written to about the same
    /// absence or lapse (so one absence never produces two emails).
    /// </summary>
    internal static void OnFlagOpened(BranchDbContext db, UserSession session, Athlete athlete, RetentionFlag flag, DateTime episodeStart, DateTime? lastLetIn)
    {
        if (!Reachable(athlete)) return;
        var emails = Active(db, session, RiskRuleTypes.AtRiskFlagOpened);
        if (emails.Count == 0) return;
        string[] same = [EmailTemplateTypes.AbsenceFollowUp, EmailTemplateTypes.MembershipExpired];
        if (db.EmailLogs.AsNoTracking().Any(e => e.RecipientType == EmailRecipientTypes.Athlete && e.RecipientId == athlete.AthleteId
                                                 && same.Contains(e.TemplateType) && e.CreatedAt >= episodeStart && e.Status != EmailStatuses.Discarded)) return;
        var values = EmailTemplates.AthleteValues(athlete, session.CompanyName);
        values["{LastCheckIn}"] = lastLetIn is { } at ? AppClock.FormatDate(at) : "no check-ins yet";
        foreach (var email in emails)
            AddOnce(db, email, EmailRecipientTypes.Athlete, athlete.AthleteId, $"flag:{flag.FlagId:N}", values);
    }

    private static bool AddOnce(BranchDbContext db, ActiveEmail email, string recipientType, Guid recipientId, string key, Dictionary<string, string> values)
    {
        if (db.EmailLogs.AsNoTracking().IgnoreQueryFilters()
            .Any(e => e.TemplateType == email.Template.TemplateType && e.RecipientType == recipientType && e.RecipientId == recipientId && e.SourceKey == key)) return false;
        db.EmailLogs.Add(Draft(email, recipientType, recipientId, key, values));
        return true;
    }

    // ------------------------------------------------------------------ day kinds

    private IEnumerable<Due> TrialReminders(BranchDbContext db, ActiveEmail email)
    {
        var now = AppClock.UtcNow;
        var horizon = now.AddDays((double)email.Rule.ThresholdValue);
        foreach (var trial in db.TrialSessions.AsNoTracking().Include(t => t.Lead)
                     .Where(t => t.Status == TrialStatuses.Scheduled && t.ScheduledAt > now && t.ScheduledAt <= horizon).ToList())
            // Once per booking (a reschedule is a new booking).
            yield return new Due(EmailRecipientTypes.Lead, trial.LeadId, $"trial:{trial.TrialId:N}", HasAddress(trial.Lead!.Email),
                () => EmailTemplates.TrialValues(trial.Lead!, trial, Session.CompanyName), trial.CreatedAt);
    }

    private IEnumerable<Due> Expiring(BranchDbContext db, ActiveEmail email, TenantLookups lookups)
    {
        var today = AppClock.Today;
        foreach (var a in Consenting(db))
        {
            if (MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today) != MembershipStatuses.Active) continue;
            var expiry = a.MembershipExpiryDate!.Value;
            var left = expiry.DayNumber - today.DayNumber;
            if (left > email.Days) continue;
            // Once per expiry date: a renewal moves it and allows the next reminder.
            var period = a.MembershipStartDate ?? a.EnrollmentDate;
            var since = period < today.AddDays(-email.Days) ? period : today.AddDays(-email.Days);
            yield return new Due(EmailRecipientTypes.Athlete, a.AthleteId, $"expiring:{expiry:yyyyMMdd}", HasAddress(a.Email), () => Values(a,
                ("{ExpiryDate}", AppClock.FormatDate(expiry)), ("{DaysLeft}", left.ToString()), ("{PlanName}", lookups.PlanName(a.MembershipPlanId))),
                AppClock.StartOfDayUtc(since));
        }
    }

    private IEnumerable<Due> Absences(BranchDbContext db, ActiveEmail email)
    {
        var today = AppClock.Today;
        var lastIn = SessionCounter.LastLetIn(db);
        var atRisk = db.EmailLogs.AsNoTracking()
            .Where(e => e.TemplateType == EmailTemplateTypes.AtRiskCheckIn && e.RecipientType == EmailRecipientTypes.Athlete && e.Status != EmailStatuses.Discarded)
            .Select(e => new { e.RecipientId, e.CreatedAt }).ToList().ToLookup(e => e.RecipientId, e => e.CreatedAt);
        foreach (var a in Consenting(db))
        {
            if (MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today) != MembershipStatuses.Active) continue;
            // No check-in yet: count from the start of the membership.
            var hasCheckIn = lastIn.TryGetValue(a.AthleteId, out var last);
            var since = hasCheckIn ? last : AppClock.StartOfDayUtc(a.MembershipStartDate ?? a.EnrollmentDate);
            var absent = today.DayNumber - AppClock.ToLocalDate(since).DayNumber;
            if (absent < email.Days) continue;
            if (atRisk[a.AthleteId].Any(at => at > since)) continue;   // the at-risk email covered this absence
            // Once per absence: the next check-in starts a new one.
            yield return new Due(EmailRecipientTypes.Athlete, a.AthleteId, RetentionRules.AbsenceEpisode(AppClock.ToLocalDate(since)), HasAddress(a.Email), () => Values(a,
                ("{DaysAbsent}", absent.ToString()), ("{LastCheckIn}", hasCheckIn ? AppClock.FormatDate(last) : "no check-ins yet")), since);
        }
    }

    private IEnumerable<Due> Expired(BranchDbContext db, ActiveEmail email, TenantLookups lookups)
    {
        var today = AppClock.Today;
        foreach (var a in Consenting(db))
        {
            if (a.MembershipExpiryDate is not { } expiry) continue;
            if (MembershipRules.EffectiveStatus(a.MembershipStatus, expiry, today) != MembershipStatuses.Expired) continue;
            var since = today.DayNumber - expiry.DayNumber;
            if (since < email.Days || since > email.Days + LookBackDays) continue;
            yield return new Due(EmailRecipientTypes.Athlete, a.AthleteId, RetentionRules.LapseEpisode(expiry), HasAddress(a.Email), () => Values(a,
                ("{ExpiryDate}", AppClock.FormatDate(expiry)), ("{DaysSince}", since.ToString()), ("{PlanName}", lookups.PlanName(a.MembershipPlanId))));
        }
    }

    private IEnumerable<Due> PaymentsDue(BranchDbContext db, ActiveEmail email, TenantLookups lookups)
    {
        var today = AppClock.Today;
        var horizon = today.AddDays(email.Days);
        foreach (var c in UnpaidCharges(db).Where(c => c.DueDate >= today && c.DueDate <= horizon))
            yield return ChargeDue(c, $"due:{c.ChargeId:N}", lookups);
    }

    private IEnumerable<Due> PaymentsOverdue(BranchDbContext db, ActiveEmail email, TenantLookups lookups)
    {
        var latest = AppClock.Today.AddDays(-email.Days);
        var earliest = latest.AddDays(-LookBackDays);
        foreach (var c in UnpaidCharges(db).Where(c => c.DueDate <= latest && c.DueDate >= earliest))
            yield return ChargeDue(c, $"overdue:{c.ChargeId:N}", lookups);
    }

    private static List<Charge> UnpaidCharges(BranchDbContext db) =>
        db.Charges.AsNoTracking().Include(c => c.Athlete)
            .Where(c => c.Status == ChargeStatuses.Unpaid && c.DueDate != null && c.Amount > 0).ToList()
            .Where(c => c.Athlete is { } a && (a.EmailOptIn || !HasAddress(a.Email))).ToList();

    private Due ChargeDue(Charge c, string key, TenantLookups lookups) =>
        new(EmailRecipientTypes.Athlete, c.AthleteId, key, HasAddress(c.Athlete!.Email), () => Values(c.Athlete!,
            ("{ChargeFor}", PaymentService.ChargeLabel(c, lookups)), ("{Amount}", AppClock.FormatMoney(c.Amount)), ("{DueDate}", AppClock.FormatDate(c.DueDate))));

    private IEnumerable<Due> LeadFollowUps(BranchDbContext db, ActiveEmail email)
    {
        var now = AppClock.UtcNow;
        var latest = now.AddDays(-email.Days);
        var earliest = latest.AddDays(-2 * LookBackDays);
        string[] open = [LeadStatuses.New, LeadStatuses.Contacted, LeadStatuses.FollowUp];
        foreach (var lead in db.Leads.AsNoTracking().Include(l => l.TrialSessions).Where(l => open.Contains(l.Status)).ToList())
        {
            if (lead.TrialSessions.Any(t => t.Status == TrialStatuses.Scheduled && t.ScheduledAt > now)) continue;   // a trial is coming up
            var touched = lead.TrialSessions.Select(t => t.UpdatedAt).Append(lead.UpdatedAt).Max();
            if (touched > latest || touched < earliest) continue;
            yield return new Due(EmailRecipientTypes.Lead, lead.LeadId, $"followup:{lead.LeadId:N}:{lead.Status}", HasAddress(lead.Email),
                () => new() { ["{FirstName}"] = lead.FirstName, ["{LastName}"] = lead.LastName, ["{ClubName}"] = Session.CompanyName });
        }
    }

    private IEnumerable<Due> Eligible(BranchDbContext db, TenantLookups lookups)
    {
        foreach (var s in PromotionStanding.Load(db, lookups).Where(s => s.IsEligible))
        {
            var a = s.Athlete;
            if (!a.EmailOptIn && HasAddress(a.Email)) continue;
            yield return new Due(EmailRecipientTypes.Athlete, a.AthleteId, $"eligible:{a.BeltRankId:N}:{a.LastPromotionDate:yyyyMMdd}", HasAddress(a.Email), () => Values(a,
                ("{BeltRank}", s.Belt!.Name), ("{NextBelt}", s.Next!.Name), ("{Sessions}", s.Sessions.ToString())));
        }
    }

    private IEnumerable<Due> TestReminders(BranchDbContext db, ActiveEmail email, TenantLookups lookups)
    {
        var today = AppClock.Today;
        var horizon = today.AddDays(email.Days);
        foreach (var p in db.PromotionTestParticipants.AsNoTracking().Include(p => p.Athlete).Include(p => p.PromotionTest)
                     .Where(p => p.Result == PromotionResults.Pending && p.PromotionTest!.Status == PromotionTestStatuses.Open
                                 && p.PromotionTest.EventDate >= today && p.PromotionTest.EventDate <= horizon).ToList())
        {
            var (a, e) = (p.Athlete!, p.PromotionTest!);
            if (!a.EmailOptIn && HasAddress(a.Email)) continue;
            // A new date is a new reminder.
            yield return new Due(EmailRecipientTypes.Athlete, a.AthleteId, $"test:{p.ParticipantId:N}:{e.EventDate:yyyyMMdd}", HasAddress(a.Email), () => Values(a,
                ("{EventName}", e.Name), ("{EventDate}", EventFees.When(e.EventDate, e.StartTime)), ("{Venue}", e.Venue ?? "the club"),
                ("{BeltRank}", lookups.BeltRankName(p.FromBeltRankId)), ("{NextBelt}", lookups.BeltRankName(p.TargetBeltRankId)), ("{Fee}", FeeText(e.FeeAmount))));
        }
    }

    private IEnumerable<Due> TournamentReminders(BranchDbContext db, ActiveEmail email, TenantLookups lookups)
    {
        var today = AppClock.Today;
        var horizon = today.AddDays(email.Days);
        foreach (var r in db.TournamentRosters.AsNoTracking().Include(r => r.Athlete).Include(r => r.Tournament)
                     .Where(r => r.Status == RosterStatuses.Listed && r.Tournament!.Status != TournamentStatuses.Cancelled
                                 && r.Tournament.EventDate >= today && r.Tournament.EventDate <= horizon).ToList())
        {
            var (a, e) = (r.Athlete!, r.Tournament!);
            if (!a.EmailOptIn && HasAddress(a.Email)) continue;
            var belt = lookups.BeltRanks.FirstOrDefault(b => b.BeltRankId == a.BeltRankId);
            var division = r.DivisionText ?? DivisionRules.Derive(a.Birthdate, a.Gender, a.WeightKg, r.Discipline, e.EventDate, belt?.Name, belt?.CompetitionLevel,
                lookups.AgeCategories, lookups.WeightCategories).Text;
            yield return new Due(EmailRecipientTypes.Athlete, a.AthleteId, $"tournament:{r.RosterId:N}:{e.EventDate:yyyyMMdd}", HasAddress(a.Email), () => Values(a,
                ("{EventName}", e.Name), ("{EventDate}", EventFees.When(e.EventDate, e.StartTime)), ("{Venue}", e.Venue ?? "the venue"),
                ("{Division}", division), ("{Fee}", FeeText(e.FeeAmount))));
        }
    }

    // ------------------------------------------------------------------ helpers

    private static string FeeText(decimal fee) => fee > 0 ? AppClock.FormatMoney(fee) : "free";

    private static bool HasAddress(string? email) => !string.IsNullOrWhiteSpace(email);

    /// <summary>An athlete who can be emailed: an address on file and agreement to email updates.</summary>
    internal static bool Reachable(Athlete a) => a.EmailOptIn && HasAddress(a.Email);

    /// <summary>Athletes who agreed to email updates, and those with no address at all (they are counted, not emailed).</summary>
    private static List<Athlete> Consenting(BranchDbContext db) =>
        db.Athletes.AsNoTracking().Where(a => a.EmailOptIn || a.Email == null || a.Email == "").ToList();

    private Dictionary<string, string> Values(Athlete a, params (string Key, string Value)[] extra)
    {
        var values = EmailTemplates.AthleteValues(a, Session.CompanyName);
        foreach (var (key, value) in extra) values[key] = value;
        return values;
    }

    private static EmailLog Draft(ActiveEmail email, string recipientType, Guid recipientId, string key, IReadOnlyDictionary<string, string> values)
    {
        var (subject, body) = EmailTemplates.Render(email.Kind, email.Template.Subject, email.Template.Body, values);
        return new EmailLog
        {
            RecipientType = recipientType,
            RecipientId = recipientId,
            TemplateType = email.Template.TemplateType,
            Status = EmailStatuses.DraftPendingReview,
            Subject = subject.Length > 300 ? subject[..300] : subject,
            Body = body.Length > 4000 ? body[..4000] : body,
            SourceKey = key
        };
    }
}
