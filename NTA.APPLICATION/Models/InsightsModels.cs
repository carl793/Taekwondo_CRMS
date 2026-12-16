using System.ComponentModel;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;

namespace NTA.APPLICATION.Models;

// ============================================================================ Retention Insights (Lab 2 revision, 2026-12-03)
//
// The loop the tab shows: Measure (Evidence) → Decide (Opportunities) → Act (Campaigns) → Learn (results).
// Everything here is worked out from the club's own records; nothing is a guess or a fixed industry number.

/// <summary>Who counted as a leaver or a stayer, and over which dates (shown above the evidence list).</summary>
public sealed class EvidenceSummary
{
    public int Leavers { get; init; }
    public int Stayers { get; init; }
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    /// <summary>The definition in words, with the counts.</summary>
    public string Text { get; init; } = "";
    public List<EvidenceRow> Rows { get; init; } = new();
}

/// <summary>One at-risk rule or automatic email, with what the club's history says about its setting.</summary>
public sealed class EvidenceRow
{
    [Browsable(false)] public string RuleType { get; init; } = "";
    [Browsable(false)] public bool IsEmailTrigger { get; init; }
    /// <summary>The value the evidence points to, or null when there is not enough history.</summary>
    [Browsable(false)] public int? Suggested { get; init; }
    [Browsable(false)] public int? CurrentValue { get; init; }
    [Browsable(false)] public bool IsOn { get; init; }
    /// <summary>The suggestion differs from the setting (or the rule is off) and this user may change it.</summary>
    [Browsable(false)] public bool CanApply { get; init; }
    /// <summary>"days" or "%".</summary>
    [Browsable(false)] public string Unit { get; init; } = "days";
    /// <summary>The method and the numbers, in plain words, for the detail panel.</summary>
    [Browsable(false)] public string Details { get; init; } = "";
    /// <summary>Each value tried, for the detail table and the graph.</summary>
    [Browsable(false)] public List<EvidencePoint> Points { get; init; } = new();
    /// <summary>What the two numbers per point mean (e.g. "Leavers caught" / "Stayers flagged").</summary>
    [Browsable(false)] public string MeasureA { get; init; } = "";
    [Browsable(false)] public string MeasureB { get; init; } = "";

    [DisplayName("Rule or email")] public string Rule { get; init; } = "";
    [DisplayName("Now")] public string Current { get; init; } = "";
    [DisplayName("Suggested")] public string Suggestion { get; init; } = "";
    [DisplayName("What the data shows")] public string Finding { get; init; } = "";
    [DisplayName("Based on")] public string Sample { get; init; } = "";
    public string Verdict { get; init; } = "";
}

/// <summary>
/// One value tried. A = the share the rule is meant to catch (leavers flagged, or late renewers already back);
/// B = the false alarms (stayers flagged), NaN when the rule is judged on one share only.
/// </summary>
public sealed record EvidencePoint(int Value, double A, double B, double? LeadDays, bool IsCurrent, bool IsSuggested);

/// <summary>A situation in the data worth a response (worked out live, never stored).</summary>
public sealed class OpportunityItem
{
    [Browsable(false)] public string Code { get; init; } = "";
    [Browsable(false)] public string Goal { get; init; } = "";
    [Browsable(false)] public string Audience { get; init; } = "";
    [Browsable(false)] public List<Guid> TargetIds { get; init; } = new();
    [Browsable(false)] public string SuggestedName { get; init; } = "";
    /// <summary>The evidence, frozen into the campaign when one is created from this.</summary>
    [Browsable(false)] public string Basis { get; init; } = "";
    [Browsable(false)] public string Details { get; init; } = "";
    [Browsable(false)] public string SuggestedSubject { get; init; } = "";
    [Browsable(false)] public string SuggestedBody { get; init; } = "";

    [DisplayName("Opportunity")] public string Title { get; init; } = "";
    [DisplayName("What the data shows")] public string Finding { get; init; } = "";
    [DisplayName("Who")] public string Size { get; init; } = "";
    [DisplayName("Suggested response")] public string Suggestion { get; init; } = "";
}

public sealed class CampaignItem
{
    [Browsable(false)] public Guid CampaignId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";

    public string Name { get; init; } = "";
    public string Goal { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Runs")] public string Dates { get; init; } = "";
    [DisplayName("Who")] public string Targets { get; init; } = "";
    [DisplayName("Result")] public string Result { get; init; } = "";
    [DisplayName("Before (baseline)")] public string Baseline { get; init; } = "";
}

public sealed class CampaignTargetItem
{
    [Browsable(false)] public Guid RecipientId { get; init; }
    public string Name { get; init; } = "";
    [DisplayName("Group")] public string Group { get; init; } = "";
    public string Email { get; init; } = "";
    public string Outcome { get; init; } = "";
    [DisplayName("On")] public string On { get; init; } = "";
}

/// <summary>A campaign's measured result: its group against its own earlier rate (and the held-back group, if any).</summary>
public sealed record CampaignResult(
    int Targets, int Contacted, int HeldBack, int Succeeded, int HeldBackSucceeded,
    double? Rate, double? HeldBackRate, double? Baseline, bool Final, string Text);

public sealed class CampaignDetail
{
    public Guid CampaignId { get; init; }
    public string Name { get; init; } = "";
    public string GoalCode { get; init; } = "";
    public string Goal { get; init; } = "";
    public string StatusCode { get; init; } = "";
    public string Status { get; init; } = "";
    public string Basis { get; init; } = "";
    public string Audience { get; init; } = "";
    public string Promo { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Body { get; init; } = "";
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public int MeasureDays { get; init; }
    public bool HoldOut { get; init; }
    public string Baseline { get; init; } = "";
    public string History { get; init; } = "";
    public CampaignResult Result { get; init; } = new(0, 0, 0, 0, 0, null, null, null, false, "");
    public List<CampaignTargetItem> Targets { get; init; } = new();
    public bool CanStart { get; init; }
    public bool CanEnd { get; init; }
    public bool CanCancel { get; init; }
}

/// <summary>What staff fill in to create a campaign (usually pre-filled from an opportunity).</summary>
public sealed class CampaignModel
{
    public string Name { get; set; } = "";
    public string Goal { get; set; } = "";
    public string Basis { get; set; } = "";
    public string? OpportunityCode { get; set; }
    public string Audience { get; set; } = "";
    public Guid? PromoId { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int MeasureDays { get; set; } = 30;
    public bool HoldOut { get; set; }
    /// <summary>The opportunity's people, or the athletes chosen one by one (Rule.Kind = Chosen).</summary>
    public List<Guid> TargetIds { get; set; } = new();
    /// <summary>How the people are chosen (QA round); null = the opportunity's group in <see cref="TargetIds"/>.</summary>
    public AudienceRule? Rule { get; set; }
    /// <summary>The report finding the campaign was planned from (FindingCodes), if any.</summary>
    public string? FindingCode { get; set; }
}

/// <summary>
/// Who a campaign is for, saved with it as JSON (QA round, 2026-12-16): everyone, members who match plain filters,
/// leads, or athletes chosen one by one. Everyone, Members and Leads are found again when the campaign starts.
/// </summary>
public sealed class AudienceRule
{
    /// <summary>AudienceKinds code.</summary>
    public string Kind { get; set; } = AudienceKinds.Everyone;
    /// <summary>AudienceMemberships code (members only).</summary>
    public string Membership { get; set; } = AudienceMemberships.Active;
    /// <summary>Ending within / ended within the last this many days.</summary>
    public int Days { get; set; } = 30;
    public Guid? PlanId { get; set; }
    public Guid? BeltRankId { get; set; }
    public Guid? AgeCategoryId { get; set; }
    /// <summary>Members for at least this many months (from the enrolment date): loyalty.</summary>
    public int? MinMonths { get; set; }
    /// <summary>No check-in for at least this many days: training less.</summary>
    public int? NoCheckInDays { get; set; }
    public bool AtRiskOnly { get; set; }
    /// <summary>Birthday in the month the campaign starts.</summary>
    public bool BirthdayMonth { get; set; }
    /// <summary>Leads: one status, or null for open leads (New, Contacted, Follow-up).</summary>
    public string? LeadStatus { get; set; }
    public string? LeadSource { get; set; }

    /// <summary>Found again when the campaign starts (a chosen list or an opportunity's group stays as it was).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsLive => Kind is AudienceKinds.Everyone or AudienceKinds.Members or AudienceKinds.Leads;

    [System.Text.Json.Serialization.JsonIgnore]
    public string RecipientType => Kind == AudienceKinds.Leads ? EmailRecipientTypes.Lead : EmailRecipientTypes.Athlete;
}

/// <summary>An offer a campaign can carry: "Summer: 20% off", its terms, who may use it and its dates.</summary>
public sealed record CampaignOffer(Guid Id, string Label, string Terms, bool CampaignOnly, DateOnly? ValidFrom, DateOnly? ValidTo);

/// <summary>The campaign planner's lists.</summary>
public sealed class CampaignPlannerChoices
{
    public List<ListOption> Plans { get; init; } = new();
    public List<ListOption> Belts { get; init; } = new();
    public List<ListOption> AgeGroups { get; init; } = new();
    public List<ListOption> LeadStatuses { get; init; } = new();
    public List<ListOption> LeadSources { get; init; } = new();
    /// <summary>An Admin at the Main branch may add an offer from the planner (offers are club-wide).</summary>
    public bool CanAddOffers { get; init; }
}

/// <summary>The wizard's live count and "See who" list.</summary>
public sealed class AudiencePreview
{
    public int Count { get; init; }
    public int Reachable { get; init; }
    /// <summary>The rule in words.</summary>
    public string Text { get; init; } = "";
    /// <summary>"38 people match today · 31 can be emailed (...)".</summary>
    public string Summary { get; init; } = "";
    public List<AudiencePerson> People { get; init; } = new();
}

/// <summary>One person in an audience (the preview list and the chosen-people picker).</summary>
public sealed class AudiencePerson
{
    [Browsable(false)] public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public string Membership { get; init; } = "";
    public string Belt { get; init; } = "";
    [DisplayName("Email")] public string EmailNote { get; init; } = "";
}

/// <summary>The "Learn" step: for flags that have closed, how many athletes came back after each kind of action, and how many stayed.</summary>
public sealed class ActionEffectRow
{
    [DisplayName("What staff did")] public string Action { get; init; } = "";
    [DisplayName("Closed flags")] public int Flags { get; init; }
    [DisplayName("Came back")] public int Recovered { get; init; }
    [DisplayName("Still a member 30 days later")] public int Kept { get; init; }
    [DisplayName("Kept")] public string Rate { get; init; } = "";
}
