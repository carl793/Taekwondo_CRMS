using System.ComponentModel;

namespace NTA.APPLICATION.Models;

// ============================================================================ At-risk & retention

public static class RetentionViews
{
    /// <summary>Open and being handled.</summary>
    public const string Live = "Live";
    public const string All = "All";
}

public sealed class RetentionFilter
{
    /// <summary>RetentionViews.Live (default), RetentionViews.All, or one RetentionFlagStatuses code.</summary>
    public string Status { get; set; } = RetentionViews.Live;
    /// <summary>A RiskRuleTypes.AtRisk code, or null for all.</summary>
    public string? Reason { get; set; }
    public string? Search { get; set; }
}

public sealed class RetentionFlagItem
{
    [Browsable(false)] public Guid FlagId { get; init; }
    [Browsable(false)] public Guid AthleteId { get; init; }
    [Browsable(false)] public bool IsLive { get; init; }
    /// <summary>The email drafted for this absence or lapse, if any.</summary>
    [Browsable(false)] public Guid? EmailId { get; init; }
    [Browsable(false)] public string Details { get; init; } = "";

    public string Athlete { get; init; } = "";
    public string Reason { get; init; } = "";
    [DisplayName("Last check-in")] public string LastCheckIn { get; init; } = "";
    [DisplayName("Days absent")] public string DaysAbsent { get; init; } = "";
    [DisplayName("Membership")] public string Membership { get; init; } = "";
    [DisplayName("Flagged")] public string Flagged { get; init; } = "";
    public string Status { get; init; } = "";
    public string Email { get; init; } = "";
    [DisplayName("Last action")] public string LastAction { get; init; } = "";
}

/// <summary>One detection run.</summary>
public sealed record RetentionRun(int Opened, int Resolved);

public sealed record RetentionCounts(int Open, int ActionTaken, Dictionary<string, int> ByReason);

// ============================================================================ Inventory

public sealed class InventoryFilter
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public bool LowOnly { get; set; }
    public bool IncludeInactive { get; set; }
}

public sealed class InventoryItemRow
{
    [Browsable(false)] public Guid ItemId { get; init; }
    [Browsable(false)] public bool IsActive { get; init; }
    [Browsable(false)] public bool IsLow { get; init; }
    [Browsable(false)] public int StockValue { get; init; }

    public string Item { get; init; } = "";
    public string Category { get; init; } = "";
    [DisplayName("In stock")] public string Stock { get; init; } = "";
    [DisplayName("Reorder at")] public string Threshold { get; init; } = "";
    public string Notice { get; init; } = "";
    [DisplayName("Last movement")] public string LastMovement { get; init; } = "";
}

public sealed class InventoryItemModel
{
    public Guid? ItemId { get; set; }
    public string Name { get; set; } = "";
    public string? Category { get; set; }
    public int ReorderThreshold { get; set; }
    /// <summary>New items only: the first count, recorded as a Stock in movement.</summary>
    public int OpeningStock { get; set; }
}

public sealed class StockMovementModel
{
    public Guid ItemId { get; set; }
    public string? MovementType { get; set; }
    /// <summary>In and Discard: how many (positive). Adjustment and Correction: signed.</summary>
    public int Quantity { get; set; }
    public string? Reason { get; set; }
    public DateOnly MovementDate { get; set; }
}

public sealed class StockMovementRow
{
    public string Date { get; init; } = "";
    public string Type { get; init; } = "";
    public string Quantity { get; init; } = "";
    [DisplayName("Stock after")] public string StockAfter { get; init; } = "";
    public string Reason { get; init; } = "";
    [DisplayName("Recorded by")] public string RecordedBy { get; init; } = "";
}

// ============================================================================ Reports

public sealed class ReportFilter
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    /// <summary>
    /// Lab 3 consolidation (Main, Premium): the branches to include. Null or empty = this branch only. Ignored
    /// (this branch only) wherever branch consolidation isn't available.
    /// </summary>
    public List<Guid>? Branches { get; set; }

    /// <summary>The period of equal length just before this one.</summary>
    public (DateOnly From, DateOnly To) Previous
    {
        get
        {
            var days = To.DayNumber - From.DayNumber + 1;
            return (From.AddDays(-days), From.AddDays(-1));
        }
    }
}

/// <summary>One key figure. Previous is null for figures that are "as of today".</summary>
public sealed record ReportKpi(string Group, string Name, string Value, string? Previous, string Note, string Definition, decimal Number);

/// <summary>One line of a key figure's breakdown: what, how much, and its share (0..1) for the bar beside it.</summary>
public sealed record BreakdownRow(string Label, string Value, double Share);

/// <summary>One way of breaking a key figure down ("By plan", "By weekday").</summary>
public sealed record BreakdownSection(string Heading, List<BreakdownRow> Rows);

/// <summary>What a key figure is made of, shown when it is clicked on the Reports screen (Angga, 2026-12-02).</summary>
public sealed class ReportBreakdown
{
    public string Kpi { get; init; } = "";
    public string Value { get; init; } = "";
    public string Definition { get; init; } = "";
    public List<BreakdownSection> Sections { get; init; } = new();
}

public sealed record ReportSeries(string Name, double[] Values);

/// <summary>One graph: labels along the axis and one or more series. Every graph is also a table.</summary>
public sealed class ReportChart
{
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public ReportChartKind Kind { get; init; }
    public string[] Labels { get; init; } = [];
    public List<ReportSeries> Series { get; init; } = new();
    /// <summary>Values are pesos.</summary>
    public bool IsMoney { get; init; }
    /// <summary>Shown instead of an empty graph.</summary>
    public string EmptyText { get; init; } = "Nothing recorded in this period.";
    public string LabelHeader { get; init; } = "";

    /// <summary>NaN in a heat map is a day outside the period (drawn as nothing, an empty table cell).</summary>
    public bool IsEmpty => Labels.Length == 0 || Series.Count == 0 || Series.All(s => s.Values.All(v => v == 0 || double.IsNaN(v)));
}

/// <summary>
/// How a graph is drawn. Since 2026-12-02 each of the six graphs has its own form (Angga: "so the 6 graphs don't look
/// redundant"): revenue keeps the columns, attendance is a calendar heat map, membership a donut, leads a funnel,
/// at-risk a two-line trend and promotion results one dot per athlete.
/// </summary>
public enum ReportChartKind { StackedColumns, GroupedColumns, Line, HorizontalBars, Heatmap, Donut, Funnel, Dots }

/// <summary>The six graphs of the Reports screen, each of which has its own filter there (version 3).</summary>
public static class ReportGraphs
{
    /// <summary>Revenue per month; filter: a charge type.</summary>
    public const string Revenue = "revenue";
    /// <summary>Attendance (a heat map, weekday by week); filter: an age category (id).</summary>
    public const string Attendance = "attendance";
    /// <summary>Membership status; filter: a membership plan (id).</summary>
    public const string Membership = "membership";
    /// <summary>From lead to athlete; filter: a lead source.</summary>
    public const string Leads = "leads";
    /// <summary>At-risk athletes; filter: an at-risk reason (RiskRuleTypes code).</summary>
    public const string Retention = "retention";
    /// <summary>Promotion results; filter: the belt tested for (id).</summary>
    public const string Promotion = "promotion";
}

public sealed record AgingRow(string Bucket, int Charges, decimal Amount);

public sealed class ReportData
{
    public string Club { get; init; } = "";
    public string Branch { get; init; } = "";
    /// <summary>Lab 3: which branches the figures cover, and as of when the other branches' data was received.</summary>
    public string Scope { get; init; } = "";
    public string Period { get; init; } = "";
    public string ComparedWith { get; init; } = "";
    public string PreparedBy { get; init; } = "";
    public string PreparedOn { get; init; } = "";
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public List<ReportKpi> Kpis { get; init; } = new();
    public List<ReportChart> Charts { get; init; } = new();
    public List<AgingRow> Aging { get; init; } = new();
    /// <summary>QA round: what the report's own figures flag, worst first (ReportService.Findings).</summary>
    public List<ReportFinding> Findings { get; init; } = new();
    /// <summary>The report covers only the signed-in branch: its findings can be acted on here.</summary>
    public bool ThisBranchOnly { get; init; }
    /// <summary>The money behind the period, equal to the Revenue tab for the same dates.</summary>
    public decimal Collected { get; init; }
    public decimal Refunded { get; init; }
    public string FileName { get; init; } = "";
}

// ============================================================================ Lab 3: branch consolidation

/// <summary>The key figures of a period side by side: one column per branch, then all branches together.</summary>
public sealed class BranchComparison
{
    public List<string> Columns { get; init; } = new();
    public List<BranchComparisonRow> Rows { get; init; } = new();
    public string Period { get; init; } = "";
    /// <summary>As of when the other branches' data was received at Main.</summary>
    public string Note { get; init; } = "";
}

public sealed record BranchComparisonRow(string Group, string Figure, List<string> Values, string Definition);
