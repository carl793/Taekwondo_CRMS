using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Development &amp; Retention → Retention Insights (Standard, Manager+). Lab 2 revision (2026-12-03): every
/// retention rule, email trigger and campaign is backed by what the club's own records show.
///   - Evidence: for each at-risk rule and retention email, the setting that best told leavers from stayers
///     over the past 12 months, with "Apply suggestion" (Admin, Main branch: the rules are club-wide).
///   - Opportunities: situations in the data worth a response, each with the numbers behind it.
///   - Which actions work: recovery after each kind of action staff logged.
/// Nothing here changes anything by itself; a person applies a suggestion or starts a campaign.
/// </summary>
public sealed class RetentionInsightsService : ServiceBase
{
    public RetentionInsightsService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsManager(Features.RetentionInsights);
    public bool CanWrite => CanView && Session.CanWrite(Features.RetentionInsights);

    private static string Pct(double share) => $"{share * 100:0}%";
    private static string Days(int n) => $"{n} day{(n == 1 ? "" : "s")}";

    // ------------------------------------------------------------------ evidence

    public EvidenceSummary Evidence()
    {
        if (!CanView) return new EvidenceSummary { Text = "" };
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var h = RetentionHistory.Load(db, LoadLookups(), today);
        var rules = db.RiskRuleConfigs.AsNoTracking().ToList();
        var templates = db.EmailTemplateConfigs.AsNoTracking().ToList();
        var rows = new List<EvidenceRow>();

        var enough = h.LeaverCount >= RetentionEvidence.MinGroup && h.StayerCount >= RetentionEvidence.MinGroup;
        var groups = $"{h.LeaverCount} leavers, {h.StayerCount} stayers";
        var method =
            $"Leavers: membership periods that ended between {AppClock.FormatDate(h.From)} and {AppClock.FormatDate(h.To)} with no new period within {RetentionHistory.GraceDays} days ({h.LeaverCount}). " +
            $"Stayers: periods that ended in the same months and were renewed within {RetentionHistory.GraceDays} days ({h.StayerCount}).\r\n" +
            $"For each period, the {RetentionHistory.WindowDays} days before it ended were replayed: would the rule, at each setting, have flagged the athlete?";

        // ---- at-risk rules (Catalog → At-risk rules)
        if (CanRead(Features.RetentionActions))
        {
            rows.Add(Separating(h, enough, groups, method, rules, RiskRuleTypes.AtRiskNoAttendance, false, "days", RetentionEvidence.AbsenceSteps,
                (e, n) => RetentionEvidence.AbsenceFires(e, h.Days(e.Athlete.AthleteId), n), 1, 180,
                v => $"no check-in for {Days(v)}"));
            rows.Add(Separating(h, enough, groups, method, rules, RiskRuleTypes.AtRiskAttendanceDrop, false, "%", RetentionEvidence.DropSteps,
                (e, n) => RetentionEvidence.DropFires(e, h.Days(e.Athlete.AthleteId), n), 10, 90,
                v => $"2-week attendance below {v}% of their usual"));
            rows.Add(Separating(h, enough, groups, method, rules, RiskRuleTypes.AtRiskUnpaid, false, "days", RetentionEvidence.UnpaidSteps,
                (e, n) => RetentionEvidence.UnpaidFires(e, h.Billable[e.Athlete.AthleteId], n, today), 1, 180,
                v => $"a charge unpaid {Days(v)} after its due date"));
            rows.Add(LateRenewal(h, rules, RiskRuleTypes.AtRiskNotRenewed, false, 0.75, 1, 180));
            rows.Add(StopAfter(h, rules));
        }

        // ---- the retention emails (Business Management → Configuration), when the plan has them
        if (EmailTemplates.Kind(RiskRuleTypes.NoAttendanceDays) is { } absence && absence.Features.All(CanRead) && BuiltInRule(templates, rules, EmailTemplateTypes.AbsenceFollowUp) is { } absenceRule)
            rows.Add(Separating(h, enough, groups, method, [absenceRule], RiskRuleTypes.NoAttendanceDays, true, "days", RetentionEvidence.AbsenceSteps,
                (e, n) => RetentionEvidence.AbsenceFires(e, h.Days(e.Athlete.AthleteId), n), absence.MinDays, absence.MaxDays,
                v => $"no check-in for {Days(v)}", Labels.EmailTemplate(EmailTemplateTypes.AbsenceFollowUp)));
        if (EmailTemplates.Kind(RiskRuleTypes.MembershipExpiringDays) is { } expiring && expiring.Features.All(CanRead) && BuiltInRule(templates, rules, EmailTemplateTypes.MembershipRenewal) is { } expiringRule)
            rows.Add(Reminder(h, expiringRule, expiring));
        if (EmailTemplates.Kind(RiskRuleTypes.MembershipExpiredDays) is { } expired && expired.Features.All(CanRead) && BuiltInRule(templates, rules, EmailTemplateTypes.MembershipExpired) is { } expiredRule)
            rows.Add(LateRenewal(h, [expiredRule], RiskRuleTypes.MembershipExpiredDays, true, 0.5, expired.MinDays, expired.MaxDays));

        var text = h.Episodes.Count == 0
            ? "No membership period has ended in the past 12 months yet, so there is nothing to compare."
            : $"Compared: {h.LeaverCount + h.StayerCount} membership periods that ended between {AppClock.FormatDate(h.From)} and {AppClock.FormatDate(h.To)}. " +
              $"{h.LeaverCount} were leavers (no new period within {RetentionHistory.GraceDays} days), {h.StayerCount} were stayers (renewed)." +
              (enough ? "" : $" At least {RetentionEvidence.MinGroup} of each are needed before a rule setting is suggested.");
        return new EvidenceSummary { Leavers = h.LeaverCount, Stayers = h.StayerCount, From = h.From, To = h.To, Text = text, Rows = rows };
    }

    private static RiskRuleConfig? BuiltInRule(List<EmailTemplateConfig> templates, List<RiskRuleConfig> rules, string templateType) =>
        templates.FirstOrDefault(t => t.TemplateType == templateType)?.TriggerRuleId is { } id ? rules.FirstOrDefault(r => r.RuleId == id) : null;

    private bool MayApply(bool email) =>
        Session.IsAdmin && Session.CanWrite(email ? Features.Configuration : Features.Catalog) && Session.CanWrite(Features.RetentionInsights);

    private static string RuleName(string ruleType, bool email, RiskRuleConfig? rule, string? emailName) =>
        email ? $"Email: {emailName}" : $"At-risk: {rule?.Name ?? Labels.AtRiskRule(ruleType)}";

    /// <summary>A rule judged by how well it tells leavers from stayers.</summary>
    private EvidenceRow Separating(RetentionHistory h, bool enough, string groups, string method, List<RiskRuleConfig> rules, string ruleType, bool email,
        string unit, int[] steps, Func<Episode, int, DateOnly?> fires, int min, int max, Func<int, string> describe, string? emailName = null)
    {
        var rule = rules.Where(r => r.RuleType == ruleType).OrderByDescending(r => r.IsActive).FirstOrDefault();
        int? current = rule is null ? null : (int)rule.ThresholdValue;
        var on = rule?.IsActive ?? false;
        var name = RuleName(ruleType, email, rule, emailName);
        var currentText = rule is null ? "—" : $"{current}{(unit == "%" ? "%" : unit == "days" ? " days" : "")}" + (on ? "" : " (off)");
        var tried = steps.Contains(current ?? -1) || current is null ? steps : [.. steps.Append(current!.Value).Where(v => v >= min && v <= max).Distinct().OrderBy(v => v)];
        if (!enough)
            return new EvidenceRow
            {
                RuleType = ruleType, IsEmailTrigger = email, CurrentValue = current, IsOn = on, Unit = unit, Rule = name, Current = currentText,
                Suggestion = "—", Finding = "Not enough history yet to compare settings.", Sample = groups, Verdict = "Need more data",
                Details = method + $"\r\n\r\nAt least {RetentionEvidence.MinGroup} leavers and {RetentionEvidence.MinGroup} stayers are needed; there are {groups}."
            };

        var scores = RetentionEvidence.Score(h, tried, fires);
        var best = RetentionEvidence.Best(scores);
        int? suggested = best is null ? null : Math.Clamp(best.Value, min, max);
        var now = scores.FirstOrDefault(s => s.Value == current);
        string Line(RetentionEvidence.Scored s) =>
            $"{describe(s.Value)}: {Pct(s.Caught)} of leavers flagged" + (s.MedianLead is { } lead ? $" (typically {lead:0} days before their end date)" : "") +
            $", {Pct(s.FalseAlarm)} of stayers flagged for nothing";
        var finding = best is null
            ? "No setting flags more leavers than stayers: this rule does not predict leaving in this club's records."
            : $"At {best.Value}{(unit == "%" ? "%" : " days")}: {Pct(best.Caught)} of leavers caught, {Pct(best.FalseAlarm)} false alarms" +
              (best.MedianLead is { } l ? $", about {l:0} days' warning." : ".");
        var differs = suggested is not null && (suggested != current || (!on && !email));
        return new EvidenceRow
        {
            RuleType = ruleType, IsEmailTrigger = email, CurrentValue = current, IsOn = on, Unit = unit, Suggested = suggested,
            CanApply = differs && rule is not null && MayApply(email),
            Rule = name, Current = currentText,
            Suggestion = suggested is { } v ? $"{v}{(unit == "%" ? "%" : " days")}" + (!on && !email ? ", switched on" : "") : "—",
            Finding = finding, Sample = groups,
            Verdict = suggested is null ? "No signal" : differs ? (!on && !email && suggested == current ? "Switch on" : "Change") : "Keep",
            MeasureA = "Leavers flagged", MeasureB = "Stayers flagged (false alarms)",
            Points = scores.Select(s => new EvidencePoint(s.Value, s.Caught, s.FalseAlarm, s.MedianLead, s.Value == current, s.Value == best?.Value)).ToList(),
            Details = method + "\r\n\r\n" + string.Join("\r\n", scores.Select(s => "• " + Line(s))) +
                      "\r\n\r\nThe suggestion is the setting with the biggest gap between leavers caught and stayers flagged (a tie goes to the earlier warning)." +
                      (now is not null ? $"\r\n\r\nNow ({currentText}): {Pct(now.Caught)} of leavers caught, {Pct(now.FalseAlarm)} false alarms." : "")
        };
    }

    /// <summary>
    /// "Not renewed" flag (75th percentile) and the "expired" email (median): judged on how long late renewers
    /// took to come back on their own, so the club doesn't chase people who were going to renew anyway.
    /// </summary>
    private EvidenceRow LateRenewal(RetentionHistory h, List<RiskRuleConfig> rules, string ruleType, bool email, double share, int min, int max)
    {
        var rule = rules.Where(r => r.RuleType == ruleType).OrderByDescending(r => r.IsActive).FirstOrDefault();
        int? current = rule is null ? null : (int)rule.ThresholdValue;
        var on = rule?.IsActive ?? false;
        var name = RuleName(ruleType, email, rule, Labels.EmailTemplate(EmailTemplateTypes.MembershipExpired));
        var late = h.Episodes.Where(e => e.LateDays is not null && !e.Cancelled).Select(e => e.LateDays!.Value).ToList();
        var sample = $"{late.Count} late renewals";
        var currentText = rule is null ? "—" : Days(current!.Value) + (on ? "" : " (off)");
        var method = $"Late renewals: members whose period ended between {AppClock.FormatDate(h.From)} and {AppClock.FormatDate(h.To)} and who renewed AFTER the end date ({late.Count}). " +
                     "For each, the number of days it took them.";
        if (late.Count < 10)
            return new EvidenceRow
            {
                RuleType = ruleType, IsEmailTrigger = email, CurrentValue = current, IsOn = on, Rule = name, Current = currentText, Suggestion = "—",
                Finding = "Not enough late renewals yet to see how long people take.", Sample = sample, Verdict = "Need more data",
                Details = method + "\r\n\r\nAt least 10 late renewals are needed."
            };
        var point = RetentionEvidence.Percentile(late, share);
        var suggested = Math.Clamp(point, min, max);
        var differs = suggested != current || (!on && !email);
        var steps = RetentionEvidence.LateSteps.Append(current ?? 0).Where(v => v >= min && v <= max).Distinct().OrderBy(v => v).ToList();
        var purpose = email
            ? $"Half of late renewers are back by day {point} on their own; a reminder then nudges the other half."
            : $"{Pct(share)} of late renewers are back by day {point} on their own; someone still out after that is unlikely to return without a call.";
        return new EvidenceRow
        {
            RuleType = ruleType, IsEmailTrigger = email, CurrentValue = current, IsOn = on, Suggested = suggested,
            CanApply = differs && rule is not null && MayApply(email),
            Rule = name, Current = currentText, Suggestion = Days(suggested) + (!on && !email ? ", switched on" : ""),
            Finding = purpose, Sample = sample,
            Verdict = differs ? "Change" : "Keep",
            MeasureA = "Late renewers already back", MeasureB = "",
            Points = steps.Select(v => new EvidencePoint(v, (double)late.Count(d => d <= v) / late.Count, double.NaN, null, v == current, v == suggested)).ToList(),
            Details = method + "\r\n\r\n" + string.Join("\r\n", steps.Select(v => $"• By day {v}: {Pct((double)late.Count(d => d <= v) / late.Count)} of late renewers were back")) +
                      "\r\n\r\n" + purpose
        };
    }

    /// <summary>"Stop flagging after": the shortest absence after which almost nobody (under 5%) came back.</summary>
    private EvidenceRow StopAfter(RetentionHistory h, List<RiskRuleConfig> rules)
    {
        var rule = rules.FirstOrDefault(r => r.RuleType == RiskRuleTypes.AtRiskStopAfter);
        int? current = rule is null ? null : (int)rule.ThresholdValue;
        var on = rule?.IsActive ?? false;
        var (closed, open) = RetentionEvidence.Gaps(h);
        var steps = RetentionEvidence.StopSteps.Append(current ?? 90).Where(v => v >= 14 && v <= 730).Distinct().OrderBy(v => v).ToList();
        var points = steps.Select(d =>
        {
            var back = closed.Count(g => g >= d);
            var reached = back + open.Count(g => g >= d);
            return (Days: d, Reached: reached, Back: back, Share: reached == 0 ? 0 : (double)back / reached);
        }).ToList();
        var pick = points.FirstOrDefault(p => p.Reached >= 10 && p.Share < 0.05);
        int? suggested = pick.Reached >= 10 ? pick.Days : null;
        var currentText = rule is null ? "—" : Days(current!.Value) + (on ? "" : " (off)");
        var differs = suggested is not null && (suggested != current || !on);
        return new EvidenceRow
        {
            RuleType = RiskRuleTypes.AtRiskStopAfter, CurrentValue = current, IsOn = on, Suggested = suggested,
            CanApply = differs && rule is not null && MayApply(false),
            Rule = $"At-risk: {rule?.Name ?? Labels.AtRiskRule(RiskRuleTypes.AtRiskStopAfter)}", Current = currentText,
            Suggestion = suggested is { } s ? Days(s) + (on ? "" : ", switched on") : "—",
            Finding = suggested is { } d2
                ? $"Of {pick.Reached} absences that reached {d2} days, only {pick.Back} came back ({Pct(pick.Share)}): after that, the athlete has left."
                : "No absence length yet after which almost nobody comes back.",
            Sample = $"{closed.Count + open.Count} absences",
            Verdict = suggested is null ? "No signal" : differs ? "Change" : "Keep",
            MeasureA = "Came back after this long", MeasureB = "",
            Points = points.Select(p => new EvidencePoint(p.Days, p.Share, double.NaN, null, p.Days == current, p.Days == suggested)).ToList(),
            Details = "Every gap between two check-ins in the past year (they came back), and every athlete's current gap since their last check-in (not back yet).\r\n\r\n" +
                      string.Join("\r\n", points.Select(p => $"• Gone {p.Days} days or more: {p.Reached} absences, {p.Back} came back ({Pct(p.Share)})")) +
                      "\r\n\r\nThe suggestion is the shortest absence after which fewer than 5% came back (at least 10 absences that long)."
        };
    }

    /// <summary>The renewal reminder: early enough to reach most on-time renewers before they renew by themselves.</summary>
    private EvidenceRow Reminder(RetentionHistory h, RiskRuleConfig rule, EmailTriggerKind kind)
    {
        var current = (int)rule.ThresholdValue;
        var leads = h.Episodes.Where(e => e.LeadDays is not null).Select(e => e.LeadDays!.Value).ToList();
        var name = $"Email: {Labels.EmailTemplate(EmailTemplateTypes.MembershipRenewal)}";
        var sample = $"{leads.Count} on-time renewals";
        var method = $"On-time renewals: members whose period ended between {AppClock.FormatDate(h.From)} and {AppClock.FormatDate(h.To)} and who renewed on or before the end date ({leads.Count}). " +
                     "For each, how many days before the end they renewed.";
        if (leads.Count < RetentionEvidence.MinGroup)
            return new EvidenceRow
            {
                RuleType = kind.Code, IsEmailTrigger = true, CurrentValue = current, IsOn = true, Rule = name, Current = Days(current), Suggestion = "—",
                Finding = "Not enough on-time renewals yet.", Sample = sample, Verdict = "Need more data",
                Details = method + $"\r\n\r\nAt least {RetentionEvidence.MinGroup} are needed."
            };
        var p80 = RetentionEvidence.Percentile(leads, 0.8);
        var suggested = Math.Clamp(p80 + 1, Math.Max(1, kind.MinDays), Math.Min(30, kind.MaxDays));
        var steps = RetentionEvidence.ReminderSteps.Append(current).Where(v => v >= kind.MinDays && v <= kind.MaxDays).Distinct().OrderBy(v => v).ToList();
        double Reached(int v) => (double)leads.Count(l => l < v) / leads.Count;
        return new EvidenceRow
        {
            RuleType = kind.Code, IsEmailTrigger = true, CurrentValue = current, IsOn = true, Suggested = suggested,
            CanApply = suggested != current && MayApply(true),
            Rule = name, Current = Days(current), Suggestion = Days(suggested),
            Finding = $"80% of on-time renewers renew within {Days(p80)} of the end date; a reminder {suggested} days before reaches them first.",
            Sample = sample,
            Verdict = suggested != current ? "Change" : "Keep",
            MeasureA = "On-time renewers not yet renewed", MeasureB = "",
            Points = steps.Select(v => new EvidencePoint(v, Reached(v), double.NaN, null, v == current, v == suggested)).ToList(),
            Details = method + "\r\n\r\n" + string.Join("\r\n", steps.Select(v => $"• A reminder {Days(v)} before the end reaches {Pct(Reached(v))} of them before they renew")) +
                      "\r\n\r\nThe suggestion is one day earlier than the point by which 80% have renewed (kept between 1 and 30 days)."
        };
    }

    /// <summary>Sets a rule or email trigger to the value its evidence points to (and switches an at-risk rule on).</summary>
    public OperationResult ApplySuggestion(string ruleType)
    {
        var row = Evidence().Rows.FirstOrDefault(r => r.RuleType == ruleType);
        if (row is null) return OperationResult.Fail("Rule not found.");
        var denied = row.IsEmailTrigger
            ? DenyAdminWrite(Features.Configuration, "change an automatic email's timing")
            : DenyAdminWrite(Features.Catalog, "change an at-risk rule");
        if (denied is not null) return denied;
        if (DenyWrite(Features.RetentionInsights) is { } locked) return locked;
        if (row.Suggested is not { } value) return OperationResult.Fail("There is no suggestion for this rule yet.");
        if (!row.CanApply) return OperationResult.Fail("The rule is already set as the evidence suggests.");

        using var db = Databases.Branch();
        RiskRuleConfig? rule;
        if (row.IsEmailTrigger)
        {
            var builtIn = EmailTemplates.BuiltIns.FirstOrDefault(b => b.TriggerKind == ruleType);
            var template = builtIn is null ? null : db.EmailTemplateConfigs.FirstOrDefault(t => t.TemplateType == builtIn.TemplateType);
            rule = template?.TriggerRuleId is { } id ? db.RiskRuleConfigs.FirstOrDefault(r => r.RuleId == id) : null;
        }
        else rule = db.RiskRuleConfigs.Where(r => r.RuleType == ruleType).OrderByDescending(r => r.IsActive).FirstOrDefault();
        if (rule is null) return OperationResult.Fail("Rule not found.");

        var before = $"{rule.ThresholdValue:0}{(row.Unit == "%" ? "%" : " days")}{(rule.IsActive || row.IsEmailTrigger ? "" : " (off)")}";
        rule.ThresholdValue = value;
        if (!row.IsEmailTrigger) rule.IsActive = true;
        ClubAudit(db, AuditActions.RuleSuggestionApplied, nameof(RiskRuleConfig), rule.RuleId,
            $"{row.Rule}: {before} → {row.Suggestion}. Evidence: {row.Finding} ({row.Sample})");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ what works (the "Learn" step)

    private static readonly string[] Recovered =
        [RetentionOutcomes.Returned, RetentionOutcomes.Renewed, RetentionOutcomes.ReturnedAndRenewed, RetentionOutcomes.Settled];

    /// <summary>How many days after a flag closes the athlete must still be a member to count as kept.</summary>
    public const int KeptDays = 30;

    /// <summary>
    /// For flags that have closed: after each kind of action (and with none logged), how many athletes came back, and
    /// how many were still members 30 days later (or today, if that is sooner). "Came back" alone can be one last visit
    /// before leaving; "kept" is the share that counts.
    /// </summary>
    public List<ActionEffectRow> ActionEffectiveness()
    {
        if (!CanView) return new();
        using var db = Databases.Branch();
        var h = RetentionHistory.Load(db, LoadLookups(), AppClock.Today);
        return Effectiveness(db, h).Select(x => new ActionEffectRow
        {
            Action = x.Action, Flags = x.Flags, Recovered = x.Recovered, Kept = x.Kept, Rate = x.Flags == 0 ? "—" : Pct((double)x.Kept / x.Flags)
        }).ToList();
    }

    internal static List<(string Action, int Flags, int Recovered, int Kept)> Effectiveness(BranchDbContext db, RetentionHistory h)
    {
        var closed = db.RetentionFlags.AsNoTracking().Where(f => f.Status == RetentionFlagStatuses.Resolved && f.Outcome != RetentionOutcomes.MembershipCancelled)
            .Select(f => new { f.FlagId, f.AthleteId, f.Outcome, f.ResolvedAt }).ToList()
            .Select(f =>
            {
                var back = Recovered.Contains(f.Outcome);
                var check = f.ResolvedAt is { } at ? AppClock.ToLocalDate(at).AddDays(KeptDays) : h.Today;
                if (check > h.Today) check = h.Today;
                var kept = back && h.Periods.TryGetValue(f.AthleteId, out var periods) && periods.Any(p => p.Start <= check && p.EffectiveEnd >= check);
                return (f.FlagId, Back: back, Kept: kept);
            }).ToList();
        var actions = db.RetentionActions.AsNoTracking().Select(a => new { a.FlagId, a.ActionType }).ToList().ToLookup(a => a.FlagId, a => a.ActionType);
        var result = RetentionActionTypes.All
            .Select(type =>
            {
                var flags = closed.Where(f => actions[f.FlagId].Contains(type)).ToList();
                return (Action: Labels.RetentionActionType(type), Flags: flags.Count, Recovered: flags.Count(f => f.Back), Kept: flags.Count(f => f.Kept));
            })
            .Where(x => x.Flags > 0).OrderByDescending(x => (double)x.Kept / x.Flags).ToList();
        var none = closed.Where(f => !actions[f.FlagId].Any()).ToList();
        if (none.Count > 0) result.Add(("No action logged", none.Count, none.Count(f => f.Back), none.Count(f => f.Kept)));
        return result;
    }

    // ------------------------------------------------------------------ opportunities

    public List<OpportunityItem> Opportunities()
    {
        if (!CanView) return new();
        var today = AppClock.Today;
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var h = RetentionHistory.Load(db, lookups, today);
        var left = MembershipLedger.Cancelled(db, lookups);
        var list = new List<OpportunityItem>();
        var athletes = h.Athletes.Where(a => !left.Contains(a.AthleteId)).ToList();
        string Status(Athlete a) => MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today);
        bool TrainingLess(Athlete a, DateOnly asOf) =>
            RetentionRules.IsDrop(RetentionRules.AttendanceRates(h.Days(a.AthleteId), asOf, a.EnrollmentDate), 70);

        // 1. Renewals due soon (and who among them is training less)
        var expiring = athletes.Where(a => Status(a) == MembershipStatuses.Active && a.MembershipExpiryDate is { } e && e.DayNumber - today.DayNumber is >= 0 and <= 14).ToList();
        if (expiring.Count >= 3)
        {
            var slipping = expiring.Where(a => TrainingLess(a, today)).ToList();
            var withDrop = h.Episodes.Where(e => TrainingLess(e.Athlete, e.End.AddDays(-7))).ToList();
            var withoutDrop = h.Episodes.Except(withDrop).ToList();
            var compare = withDrop.Count >= 5 && withoutDrop.Count >= 5
                ? $" In the past year, members training less than usual before their end date renewed {Pct(Share(withDrop, e => !e.Left))} of the time ({withDrop.Count} periods), against {Pct(Share(withoutDrop, e => !e.Left))} for the rest ({withoutDrop.Count})."
                : "";
            list.Add(new OpportunityItem
            {
                Code = OpportunityCodes.RenewalRisk, Goal = CampaignGoals.Renewal, Audience = EmailRecipientTypes.Athlete,
                TargetIds = (slipping.Count >= 3 ? slipping : expiring).Select(a => a.AthleteId).ToList(),
                Title = Labels.Opportunity(OpportunityCodes.RenewalRisk),
                Finding = $"{expiring.Count} memberships end in the next 14 days; {slipping.Count} of these athletes are training less than usual.{compare}",
                Size = slipping.Count >= 3 ? $"{slipping.Count} athletes (training less)" : $"{expiring.Count} athletes",
                Suggestion = "A renewal reminder, with a call to those training less.",
                SuggestedName = $"Renewals {AppClock.FormatDate(today)}"
            });
        }

        // 2. A plan renewing less than it used to
        var byPlan = h.Episodes.Where(e => e.Period.Charge.MembershipPlanId is not null).GroupBy(e => e.Period.Charge.MembershipPlanId!.Value);
        foreach (var plan in byPlan)
        {
            var recent = plan.Where(e => e.End >= today.AddDays(-90)).ToList();
            var before = plan.Where(e => e.End < today.AddDays(-90)).ToList();
            if (recent.Count < 8 || before.Count < 8) continue;
            double r = Share(recent, e => !e.Left), b = Share(before, e => !e.Left);
            if (r > b - 0.15) continue;
            var targets = athletes.Where(a => a.MembershipPlanId == plan.Key && Status(a) == MembershipStatuses.Active
                                              && a.MembershipExpiryDate is { } e && e.DayNumber - today.DayNumber is >= 0 and <= 30).ToList();
            if (targets.Count == 0) continue;
            var planName = lookups.PlanName(plan.Key);
            list.Add(new OpportunityItem
            {
                Code = OpportunityCodes.PlanSlipping, Goal = CampaignGoals.Renewal, Audience = EmailRecipientTypes.Athlete,
                TargetIds = targets.Select(a => a.AthleteId).ToList(),
                Title = $"{Labels.Opportunity(OpportunityCodes.PlanSlipping)}: {planName}",
                Finding = $"{planName}: {Pct(r)} renewed in the last 90 days ({recent.Count} periods), down from {Pct(b)} in the 9 months before ({before.Count}).",
                Size = $"{targets.Count} athletes on {planName} ending within 30 days",
                Suggestion = "A renewal offer for this plan (a promo from the Catalog), measured against the plan's recent rate.",
                SuggestedName = $"{planName} renewals"
            });
        }

        // 3. A lead source that converts poorly
        var leads = db.Leads.AsNoTracking().Where(l => l.CreatedAt >= AppClock.StartOfDayUtc(today.AddDays(-180))).Select(l => new { l.LeadId, l.Source, l.Status }).ToList();
        if (leads.Count >= 20)
        {
            var overall = (double)leads.Count(l => l.Status == LeadStatuses.Converted) / leads.Count;
            foreach (var source in leads.GroupBy(l => l.Source).Where(g => g.Count() >= 10))
            {
                var rate = (double)source.Count(l => l.Status == LeadStatuses.Converted) / source.Count();
                if (rate > overall - 0.15) continue;
                var open = db.Leads.AsNoTracking()
                    .Where(l => l.Source == source.Key && (l.Status == LeadStatuses.New || l.Status == LeadStatuses.Contacted || l.Status == LeadStatuses.FollowUp))
                    .Select(l => l.LeadId).ToList();
                if (open.Count == 0) continue;
                var label = Labels.LeadSource(source.Key);
                list.Add(new OpportunityItem
                {
                    Code = OpportunityCodes.WeakLeadSource, Goal = CampaignGoals.Conversion, Audience = EmailRecipientTypes.Lead, TargetIds = open,
                    Title = $"{Labels.Opportunity(OpportunityCodes.WeakLeadSource)}: {label}",
                    Finding = $"Leads from {label} in the last 180 days: {Pct(rate)} became athletes ({source.Count()} leads), against {Pct(overall)} for all sources ({leads.Count}).",
                    Size = $"{open.Count} open leads from {label}",
                    Suggestion = "Invite them to a free trial class; compare their conversion with the source's rate.",
                    SuggestedName = $"{label} leads"
                });
            }
        }

        // 4. Recently lapsed (ran out, not cancelled)
        var lapsed = athletes.Where(a => Status(a) == MembershipStatuses.Expired && a.MembershipExpiryDate is { } e && today.DayNumber - e.DayNumber is >= 1 and <= 60).ToList();
        if (lapsed.Count >= 3)
        {
            var past = h.Episodes.Where(e => e.Left && !e.Cancelled && e.End <= today.AddDays(-60)).ToList();
            var cameBack = past.Count(e => e.LateDays is { } d && d <= 60);
            list.Add(new OpportunityItem
            {
                Code = OpportunityCodes.WinBack, Goal = CampaignGoals.WinBack, Audience = EmailRecipientTypes.Athlete,
                TargetIds = lapsed.Select(a => a.AthleteId).ToList(),
                Title = Labels.Opportunity(OpportunityCodes.WinBack),
                Finding = $"{lapsed.Count} memberships ran out in the last 60 days without a renewal." +
                          (past.Count >= 5 ? $" On their own, {cameBack} of {past.Count} lapsed members in the past year came back within 60 days ({Pct((double)cameBack / past.Count)})." : ""),
                Size = $"{lapsed.Count} athletes",
                Suggestion = "A \"we miss you\" message with a comeback offer; measured against the share who return on their own.",
                SuggestedName = $"Win-back {AppClock.FormatDate(today)}"
            });
        }

        // 5. A slow month coming (needs a full year of check-ins)
        var firstDay = h.LetIns.Values.Where(d => d.Length > 0).Select(d => d[0]).DefaultIfEmpty(today).Min();
        if (firstDay <= today.AddDays(-365))
        {
            var months = Enumerable.Range(1, 12).Select(i => new DateOnly(today.Year, today.Month, 1).AddMonths(-i)).ToList();
            double PerMember(DateOnly month)
            {
                var end = month.AddMonths(1).AddDays(-1);
                var members = h.Periods.Count(p => p.Value.Any(x => x.Start <= end && x.EffectiveEnd >= month));
                var visits = h.LetIns.Values.Sum(d => d.Count(x => x >= month && x <= end));
                return members == 0 ? 0 : (double)visits / members;
            }
            var rates = months.ToDictionary(m => m, PerMember);
            var average = rates.Values.Average();
            foreach (var ahead in new[] { 0, 1 })
            {
                var lastYear = new DateOnly(today.Year, today.Month, 1).AddMonths(ahead - 12);
                if (!rates.TryGetValue(lastYear, out var rate) || average <= 0 || rate > average * 0.85) continue;
                var active = athletes.Where(a => Status(a) == MembershipStatuses.Active).Select(a => a.AthleteId).ToList();
                var monthName = lastYear.ToString("MMMM");
                list.Add(new OpportunityItem
                {
                    Code = OpportunityCodes.SeasonalDip, Goal = CampaignGoals.Seasonal, Audience = EmailRecipientTypes.Athlete, TargetIds = active,
                    Title = $"{Labels.Opportunity(OpportunityCodes.SeasonalDip)}: {monthName}",
                    Finding = $"Last {monthName}, members trained {rate:0.0} times each, {Pct(1 - rate / average)} below the monthly average of the past year ({average:0.0}).",
                    Size = $"{active.Count} active athletes",
                    Suggestion = "Plan ahead: an early-renewal promo or a class event before the slow month.",
                    SuggestedName = $"{monthName} push"
                });
                break;
            }
        }

        // 6. Several open flags for the same reason
        var live = db.RetentionFlags.AsNoTracking().Where(f => f.Status == RetentionFlagStatuses.Open || f.Status == RetentionFlagStatuses.ActionTaken)
            .Select(f => new { f.AthleteId, f.ReasonCode }).ToList();
        var effect = Effectiveness(db, h).Where(x => x.Flags >= 3 && x.Action != "No action logged").OrderByDescending(x => (double)x.Kept / x.Flags).FirstOrDefault();
        foreach (var reason in RiskRuleTypes.AtRisk)
        {
            var group = live.Where(f => RetentionRules.Split(f.ReasonCode, RetentionRules.ReasonSeparator).Contains(reason)).Select(f => f.AthleteId).Distinct().ToList();
            if (group.Count < 3) continue;
            list.Add(new OpportunityItem
            {
                Code = OpportunityCodes.AtRiskCluster, Goal = CampaignGoals.AtRisk, Audience = EmailRecipientTypes.Athlete, TargetIds = group,
                Title = $"{Labels.Opportunity(OpportunityCodes.AtRiskCluster)}: {Labels.AtRiskRule(reason)}",
                Finding = $"{group.Count} athletes are flagged for \"{Labels.AtRiskRule(reason)}\" right now." +
                          (effect.Action is { } best ? $" So far, \"{best}\" has worked best: {effect.Kept} of {effect.Flags} athletes were still members {KeptDays} days after their flag closed ({Pct((double)effect.Kept / effect.Flags)})." : ""),
                Size = $"{group.Count} athletes",
                Suggestion = effect.Action is { } a2 ? $"Handle them together; start with \"{a2}\"." : "Handle them together and log what you do, so the club learns what works.",
                SuggestedName = $"{Labels.AtRiskRule(reason)} {AppClock.FormatDate(today)}"
            });
        }

        return list.Select(item =>
        {
            var (subject, body) = CampaignService.DefaultText(item.Goal);
            return new OpportunityItem
            {
                Code = item.Code, Goal = item.Goal, Audience = item.Audience, TargetIds = item.TargetIds, Title = item.Title, Finding = item.Finding,
                Size = item.Size, Suggestion = item.Suggestion, SuggestedName = item.SuggestedName, SuggestedSubject = subject, SuggestedBody = body,
                Basis = $"{item.Title} (found {AppClock.FormatDate(today)}): {item.Finding}",
                Details = $"{item.Finding}\r\n\r\nWho: {item.Size}.\r\nSuggested response: {item.Suggestion}\r\nGoal: {Labels.CampaignGoal(item.Goal)}."
            };
        }).ToList();
    }

    private static double Share<T>(IReadOnlyCollection<T> items, Func<T, bool> test) => items.Count == 0 ? 0 : (double)items.Count(test) / items.Count;
}
