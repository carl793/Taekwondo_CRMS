using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// "Flagged in this report" (QA round, 2026-12-16): the report reads its own key figures against fixed lines written
/// down here, and each figure that crosses one becomes a finding with the numbers behind it, the rule in words, and one
/// suggested action (plan a campaign, or set up an automatic email). Plain rules, not a black box: the same period's
/// figures as the report, compared with the period of equal length before it, with a minimum number of cases so one or
/// two people can't raise a flag. The findings print in the PDF snapshot too.
/// </summary>
public sealed partial class ReportService
{
    // The lines a figure must cross. Each finding prints its own rule, so these numbers are what staff read.
    private const int MinCases = 5;                               // memberships ended, leads, trials or flags before a rate is judged
    private const double RenewalLow = 0.70, RenewalCritical = 0.60, RenewalDrop = 0.10, RenewalDropCritical = 0.15;
    private const int LapsedCritical = 10;
    private const double LapsedShare = 0.20, LapsedShareCritical = 0.40;
    private const double ConversionLow = 0.20, ConversionCritical = 0.10;
    private const int ConversionMinDays = 28;                     // new leads need time to join
    private const double ShowLow = 0.60, ShowCritical = 0.50, ShowDrop = 0.15;
    private const int TrainingMinActive = 10;
    private const double TrainingDrop = 0.20, TrainingDropCritical = 0.35;
    private const double RecoveryLow = 0.40, RecoveryCritical = 0.25;
    private const int RecoveryMatureDays = 14;                    // a newer flag may still recover
    private const int OverdueMinCharges = 3, OverdueLateDays = 8, OverdueLongDays = 31;
    private const double CollectedDrop = 0.15, CollectedDropCritical = 0.30;

    private List<ReportFinding> Findings(BranchDbContext db, TenantLookups lookups, ReportFilter filter, Snapshot now, Snapshot before,
        int active, int liveFlags, IReadOnlyList<(decimal Amount, DateOnly? DueDate)> open, DateOnly today, bool thisBranch)
    {
        var found = new List<ReportFinding>();
        var month = today.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        var days = filter.To.DayNumber - filter.From.DayNumber + 1;

        // ---- Members: renewals
        if (now.PeriodsEnded >= MinCases)
        {
            var rate = Share(now.PeriodsRenewed, now.PeriodsEnded);
            double? previous = before.PeriodsEnded >= MinCases ? Share(before.PeriodsRenewed, before.PeriodsEnded) : null;
            var drop = previous - rate ?? 0;
            if (rate < RenewalLow || drop >= RenewalDrop)
                found.Add(Plan(FindingCodes.RenewalRate, "Members", rate < RenewalCritical || drop >= RenewalDropCritical,
                    "Fewer members renewed",
                    $"Renewal rate {rate:0%}: {now.PeriodsRenewed} of {now.PeriodsEnded} memberships that ended in the period were renewed within " +
                    $"{RenewalWindowDays} days ({Versus(rate, previous)}).",
                    $"Flagged when the renewal rate is under {RenewalLow:0%}, or {Points(RenewalDrop)} or more below the period before " +
                    $"(at least {MinCases} memberships ended). Needs attention under {RenewalCritical:0%}, or {Points(RenewalDropCritical)} down.",
                    "Remind members before their membership ends: an early-renewal campaign for members whose membership ends in the next 30 days, with an early-renewal offer.",
                    CampaignGoals.Renewal, new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Ending, Days = 30 }, $"Early renewals, {month}"));
        }

        // ---- Members: who left
        var lapsed = now.PeriodsEnded - now.PeriodsRenewed;
        if (lapsed >= MinCases && lapsed >= now.PeriodsEnded * LapsedShare)
        {
            var lapsedBefore = before.PeriodsEnded - before.PeriodsRenewed;
            found.Add(Plan(FindingCodes.Lapsed, "Members", lapsed >= LapsedCritical || lapsed >= now.PeriodsEnded * LapsedShareCritical,
                "Members left without renewing",
                $"{lapsed} of {now.PeriodsEnded} memberships that ended in the period were not renewed within {RenewalWindowDays} days" +
                (before.PeriodsEnded > 0 ? $" (the period before: {lapsedBefore} of {before.PeriodsEnded})." : "."),
                $"Flagged when {MinCases} or more memberships end without a renewal and they are at least {LapsedShare:0%} of those that ended. " +
                $"Needs attention at {LapsedCritical} or more, or {LapsedShareCritical:0%} or more.",
                "Invite them back while it is recent: a welcome-back campaign for members whose membership ended in the last 90 days, with a welcome-back offer.",
                CampaignGoals.WinBack, new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Ended, Days = 90 }, $"Welcome back, {month}"));
        }

        // ---- Leads: joining
        if (now.Leads >= MinCases && days >= ConversionMinDays)
        {
            var rate = Share(now.LeadsConverted, now.Leads);
            double? previous = before.Leads >= MinCases ? Share(before.LeadsConverted, before.Leads) : null;
            if (rate < ConversionLow)
                found.Add(Plan(FindingCodes.LeadConversion, "Leads", rate < ConversionCritical,
                    "Few leads became members",
                    $"Lead conversion {rate:0%}: {now.LeadsConverted} of {now.Leads} leads recorded in the period joined ({Versus(rate, previous)}); " +
                    $"{now.LeadsBooked} booked a trial and {now.LeadsAttended} attended one.",
                    $"Flagged when under {ConversionLow:0%} of the period's leads join (at least {MinCases} leads, in a period of {ConversionMinDays} days " +
                    $"or more, since new leads need time). Needs attention under {ConversionCritical:0%}.",
                    "Follow up the open leads (new, contacted, follow-up) with a welcome offer for new members.",
                    CampaignGoals.Conversion, new AudienceRule { Kind = AudienceKinds.Leads }, $"New member welcome, {month}"));
        }

        // ---- Leads: trials kept
        var trials = now.TrialsAttended + now.TrialsNoShow;
        if (trials >= MinCases)
        {
            var rate = Share(now.TrialsAttended, trials);
            var trialsBefore = before.TrialsAttended + before.TrialsNoShow;
            double? previous = trialsBefore >= MinCases ? Share(before.TrialsAttended, trialsBefore) : null;
            var drop = previous - rate ?? 0;
            if (rate < ShowLow || drop >= ShowDrop)
            {
                var email = EmailState(db, RiskRuleTypes.TrialReminderLeadDays);
                found.Add(Email(FindingCodes.TrialShowRate, "Leads", rate < ShowCritical,
                    "Booked trials were missed",
                    $"{now.TrialsNoShow} of {trials} booked trials were no-shows (show rate {rate:0%}, {Versus(rate, previous)}). {email.State}",
                    $"Flagged when under {ShowLow:0%} of booked trials are attended, or {Points(ShowDrop)} or more below the period before " +
                    $"(at least {MinCases} trials). Needs attention under {ShowCritical:0%}.",
                    email.TemplateType is null ? "Set up the reminder before a booked free trial (for example 1 day before), so one is drafted for every booking."
                    : email.Active ? "The reminder is on: draft it earlier, or make its wording clearer (what to bring, where to go, how to change the time)."
                    : "Switch the reminder before a booked free trial back on.",
                    RiskRuleTypes.TrialReminderLeadDays, email.TemplateType));
            }
        }

        // ---- Training
        if (active >= TrainingMinActive && before.LetIns > 0)
        {
            var fewer = Share(before.LetIns - now.LetIns, before.LetIns);
            if (fewer >= TrainingDrop)
                found.Add(Plan(FindingCodes.Training, "Training", fewer >= TrainingDropCritical,
                    "Members trained less",
                    $"{now.LetIns:#,##0} let-ins in the period, {fewer:0%} fewer than the period before ({before.LetIns:#,##0}); {active:#,##0} active members today.",
                    $"Flagged when let-ins fall {TrainingDrop:0%} or more against the period before (at least {TrainingMinActive} active members). " +
                    $"Needs attention at {TrainingDropCritical:0%} or more.",
                    "Reach the members who stopped coming before they leave: a campaign for active members with no check-in for 14 days or more.",
                    CampaignGoals.AtRisk, new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Active, NoCheckInDays = 14 }, $"Back to training, {month}"));
        }

        // ---- Retention: flags that recovered (only flags old enough to have had the chance)
        var settled = now.FlagRows.Where(f => f.Opened >= filter.From && f.Opened <= filter.To && f.Opened <= today.AddDays(-RecoveryMatureDays)).ToList();
        if (settled.Count >= MinCases)
        {
            var back = settled.Count(f => f.RecoveredOn is not null);
            var rate = Share(back, settled.Count);
            if (rate < RecoveryLow)
                found.Add(Plan(FindingCodes.AtRiskRecovery, "Retention", rate < RecoveryCritical,
                    "Few at-risk athletes came back",
                    $"{back} of {settled.Count} athletes flagged at risk in the period (at least {RecoveryMatureDays} days ago) came back, renewed or settled ({rate:0%}); " +
                    $"{liveFlags:#,##0} are flagged now.",
                    $"Flagged when under {RecoveryLow:0%} of the period's flags recover (flags at least {RecoveryMatureDays} days old, at least {MinCases}). " +
                    $"Needs attention under {RecoveryCritical:0%}.",
                    "Contact the athletes flagged at risk now with a loyalty offer, alongside the calls staff log on the At-Risk list.",
                    CampaignGoals.AtRisk, new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Any, AtRiskOnly = true }, $"Loyalty check-in, {month}"));
        }

        // ---- Money: overdue balances (as of today)
        var late = open.Where(c => c.DueDate is { } due && today.DayNumber - due.DayNumber >= OverdueLateDays).ToList();
        var longLate = late.Where(c => today.DayNumber - c.DueDate!.Value.DayNumber >= OverdueLongDays).ToList();
        if (late.Count >= OverdueMinCharges || longLate.Count > 0)
        {
            var email = EmailState(db, RiskRuleTypes.PaymentOverdueDays);
            found.Add(Email(FindingCodes.Overdue, "Money", longLate.Count > 0,
                "Payments are overdue",
                $"{late.Count} unpaid charge{(late.Count == 1 ? " is" : "s are")} {OverdueLateDays} days late or more ({AppClock.FormatMoney(late.Sum(c => c.Amount))})" +
                (longLate.Count > 0 ? $", {longLate.Count} of them {OverdueLongDays} days or more ({AppClock.FormatMoney(longLate.Sum(c => c.Amount))})" : "") +
                $", as of today. {email.State}",
                $"Flagged when {OverdueMinCharges} or more charges are {OverdueLateDays}+ days late, or any is {OverdueLongDays}+ days late. " +
                $"Needs attention when any is {OverdueLongDays}+ days late.",
                (email.TemplateType is null ? "Set up the automatic \"Payment overdue\" email"
                    : email.Active ? "The overdue email is on: draft it sooner after the due date" : "Switch the \"Payment overdue\" email back on") +
                ", and follow up the oldest balances at the front desk (Payments, Overdue).",
                RiskRuleTypes.PaymentOverdueDays, email.TemplateType));
        }

        // ---- Money: collected
        if (before.Collected > 0)
        {
            var less = (double)((before.Collected - now.Collected) / before.Collected);
            if (less >= CollectedDrop)
                found.Add(Plan(FindingCodes.Collected, "Money", less >= CollectedDropCritical,
                    "Less money came in",
                    $"{AppClock.FormatMoney(now.Collected)} collected in the period, {less:0%} less than the period before ({AppClock.FormatMoney(before.Collected)}); " +
                    $"{now.Renewals} renewals and {now.Enrolments} new enrolments.",
                    $"Flagged when collections fall {CollectedDrop:0%} or more against the period before. Needs attention at {CollectedDropCritical:0%} or more.",
                    "Lift the slow period: a limited-time seasonal offer for every active member, measured against the period before.",
                    CampaignGoals.Seasonal, new AudienceRule { Kind = AudienceKinds.Everyone }, $"Seasonal offer, {month}"));
        }

        // An email suggestion needs the email to exist in the club's plan.
        found.RemoveAll(f => f.Action == FindingActions.AutomaticEmail && EmailTemplates.Kind(f.TriggerKind) is { } kind && !kind.Features.All(CanRead));

        // This branch's report: how many each suggested group finds today, and what is already planned from it.
        if (thisBranch)
        {
            var planned = db.Campaigns.AsNoTracking()
                .Where(c => c.FindingCode != null && (c.Status == CampaignStatuses.Draft || c.Status == CampaignStatuses.Active))
                .OrderByDescending(c => c.CreatedAt).Select(c => new { c.FindingCode, c.Name, c.Status }).ToList();
            found = found.Select(f => new ReportFinding
            {
                Code = f.Code, Area = f.Area, Level = f.Level, Title = f.Title, Evidence = f.Evidence, Rule = f.Rule, Suggestion = f.Suggestion,
                Action = f.Action, ActionText = f.ActionText, Goal = f.Goal, Audience = f.Audience, SuggestedName = f.SuggestedName,
                TriggerKind = f.TriggerKind, TemplateType = f.TemplateType,
                Matches = f.Audience is { } rule ? CampaignAudience.Resolve(db, lookups, rule, today, today).Count : null,
                PlannedAs = planned.FirstOrDefault(p => p.FindingCode == f.Code) is { } p ? $"{p.Name} ({p.Status.ToLowerInvariant()})" : null
            }).ToList();
        }
        return found.OrderBy(f => f.Level == FindingLevels.NeedsAttention ? 0 : 1).ToList();
    }

    private static ReportFinding Plan(string code, string area, bool serious, string title, string evidence, string rule, string suggestion,
        string goal, AudienceRule audience, string name) => new()
    {
        Code = code, Area = area, Level = serious ? FindingLevels.NeedsAttention : FindingLevels.WorthWatching, Title = title, Evidence = evidence,
        Rule = rule, Suggestion = suggestion, Action = FindingActions.Campaign, ActionText = "Plan campaign", Goal = goal, Audience = audience, SuggestedName = name
    };

    private static ReportFinding Email(string code, string area, bool serious, string title, string evidence, string rule, string suggestion,
        string triggerKind, string? templateType) => new()
    {
        Code = code, Area = area, Level = serious ? FindingLevels.NeedsAttention : FindingLevels.WorthWatching, Title = title, Evidence = evidence,
        Rule = rule, Suggestion = suggestion, Action = FindingActions.AutomaticEmail, ActionText = templateType is null ? "Set up the email" : "Adjust the email",
        TriggerKind = triggerKind, TemplateType = templateType
    };

    /// <summary>The club's automatic email for a trigger (an active one first), in a sentence.</summary>
    private static (string? TemplateType, bool Active, string State) EmailState(BranchDbContext db, string triggerKind)
    {
        var kind = EmailTemplates.Kind(triggerKind);
        var emails = db.EmailTemplateConfigs.AsNoTracking()
            .Join(db.RiskRuleConfigs.AsNoTracking().Where(r => r.RuleType == triggerKind), t => t.TriggerRuleId, r => (Guid?)r.RuleId, (t, r) => new { Email = t, r.ThresholdValue })
            .ToList();
        var on = emails.FirstOrDefault(e => e.Email.IsActive);
        if ((on ?? emails.FirstOrDefault()) is not { } pick) return (null, false, $"No automatic email is set up for \"{kind?.Name.ToLowerInvariant()}\".");
        var name = EmailTemplates.DisplayName(pick.Email);
        return on is not null
            ? (pick.Email.TemplateType, true, $"The automatic email \"{name}\" is on: drafted {kind?.Describe(pick.ThresholdValue).ToLowerInvariant()}.")
            : (pick.Email.TemplateType, false, $"The automatic email \"{name}\" is switched off.");
    }

    private static double Share(int part, int whole) => whole == 0 ? 0 : part / (double)whole;

    private static string Points(double share) => $"{share * 100:0} points";

    private static string Versus(double now, double? before) => before switch
    {
        null => "too few the period before to compare",
        { } b when Math.Abs(now - b) < 0.005 => $"the same as the period before",
        { } b => $"{(now < b ? "down" : "up")} from {b:0%} the period before"
    };

    // ------------------------------------------------------------------ the PDF snapshot's reference

    /// <summary>"RPT-20261216-1432-7Q4K": printed on every page of an export and kept in the audit log.</summary>
    public static string NewReference(DateTime utcNow)
    {
        const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // no 0/O or 1/I to misread
        var code = new char[4];
        for (var i = 0; i < code.Length; i++) code[i] = letters[RandomNumberGenerator.GetInt32(letters.Length)];
        return $"RPT-{AppClock.ToLocal(utcNow):yyyyMMdd-HHmm}-{new string(code)}";
    }

    /// <summary>An exported report is kept in the audit log by its reference (what period, which branches, who, when).</summary>
    public OperationResult RecordExport(ReportData d, string reference)
    {
        if (!CanView) return OperationResult.Fail("Reports are for Admins, from the Standard plan.");
        using var db = Databases.Branch();
        Audit(db, AuditActions.ReportExport, "Report", Guid.Empty,
            $"{reference}: {d.Period} ({d.Branch}), compared with {d.ComparedWith}. {d.Findings.Count} finding{(d.Findings.Count == 1 ? "" : "s")} flagged. Locked PDF.");
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
