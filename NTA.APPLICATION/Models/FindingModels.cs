namespace NTA.APPLICATION.Models;

/// <summary>What a report finding suggests doing (QA round, 2026-12-16).</summary>
public static class FindingActions
{
    /// <summary>Plan a campaign: the planner opens with the goal, the group and the evidence filled in (saved as a draft).</summary>
    public const string Campaign = "Campaign";
    /// <summary>Set up or adjust an automatic email (Configuration → Automatic emails).</summary>
    public const string AutomaticEmail = "AutomaticEmail";
}

/// <summary>The report's rules (ReportService.Findings), one code each; a campaign planned from one keeps its code.</summary>
public static class FindingCodes
{
    public const string RenewalRate = "renewal-rate";
    public const string Lapsed = "lapsed-members";
    public const string LeadConversion = "lead-conversion";
    public const string TrialShowRate = "trial-show-rate";
    public const string Training = "training-drop";
    public const string AtRiskRecovery = "at-risk-recovery";
    public const string Overdue = "overdue-payments";
    public const string Collected = "collected-drop";
    public static readonly string[] All = [RenewalRate, Lapsed, LeadConversion, TrialShowRate, Training, AtRiskRecovery, Overdue, Collected];

    /// <summary>What each rule watches, for "nothing was flagged" ("Checked: renewal rate, ...").</summary>
    public const string Checked = "renewal rate, members leaving, lead conversion, trial show rate, training, at-risk recovery, overdue payments and money collected";
}

/// <summary>How serious a finding is, in plain words (shown as text, never as a colour).</summary>
public static class FindingLevels
{
    public const string NeedsAttention = "Needs attention";
    public const string WorthWatching = "Worth watching";
}

/// <summary>
/// One thing the report's own figures flag (QA round, 2026-12-16): a figure that crossed a fixed, written-down line,
/// the numbers behind it, and one suggested action. The rules are in ReportService.Findings; each finding says which
/// rule flagged it, so nothing is a black box. The report is the basis: findings are worked out from the same period,
/// compared with the period before, and are printed in the PDF snapshot.
/// </summary>
public sealed class ReportFinding
{
    /// <summary>The rule's code (FindingCodes); kept on a campaign planned from it.</summary>
    public string Code { get; init; } = "";
    /// <summary>The report area ("Members", "Leads", ...), as in the key figures.</summary>
    public string Area { get; init; } = "";
    /// <summary>FindingLevels.</summary>
    public string Level { get; init; } = FindingLevels.WorthWatching;
    public string Title { get; init; } = "";
    /// <summary>The numbers, with the period before.</summary>
    public string Evidence { get; init; } = "";
    /// <summary>Why it was flagged: the rule in words.</summary>
    public string Rule { get; init; } = "";
    /// <summary>What to do about it.</summary>
    public string Suggestion { get; init; } = "";
    /// <summary>FindingActions.</summary>
    public string Action { get; init; } = FindingActions.Campaign;
    /// <summary>The action button's words ("Plan campaign", "Set up the email").</summary>
    public string ActionText { get; init; } = "";

    // A campaign plan
    public string? Goal { get; init; }
    public AudienceRule? Audience { get; init; }
    public string? SuggestedName { get; init; }
    /// <summary>How many the suggested group finds today (this branch's report only).</summary>
    public int? Matches { get; init; }

    /// <summary>"Suggested group today: 8 people" (leads for a conversion campaign); null when not counted.</summary>
    public string? ReachText => Matches switch
    {
        null => null,
        0 => "Nobody is in the suggested group today: it can be widened under Who when planning.",
        var n => $"Suggested group today: {n} {(Goal == DOMAIN.Common.CampaignGoals.Conversion ? n == 1 ? "lead" : "leads" : n == 1 ? "person" : "people")}."
    };

    // An automatic email
    /// <summary>The email's trigger kind (a RiskRuleTypes code).</summary>
    public string? TriggerKind { get; init; }
    /// <summary>The club's email with that trigger, if there is one (opened to adjust it).</summary>
    public string? TemplateType { get; init; }

    /// <summary>A draft or running campaign already planned from this finding ("Renewals, December (draft)").</summary>
    public string? PlannedAs { get; init; }
}
