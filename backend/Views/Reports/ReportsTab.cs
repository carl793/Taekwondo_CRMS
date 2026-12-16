using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOCUMENTS;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Reports;

/// <summary>
/// Reports (Admin; version 3): the key figures in four strips, each compared with the period of equal
/// length before it (point at a number for how it is counted and what it was before); six graphs,
/// three to a row, each with its own filter beside its title (point at a bar or a point to read its
/// values, or show its table); unpaid balances by age; and export to PDF (QA round, 2026-12-16: PDF only, a
/// locked snapshot; no Excel, which could be changed after it was handed in). The period is
/// picked with the pills or the date field. The exports hold the report's own graphs, unchanged.
/// </summary>
public partial class ReportsTab : DataTabBase
{
    private const int Gap = 16;
    private const int StripHeight = 112, GraphHeight = 300;

    /// <summary>The graphs in the report's order (ReportData.Charts).</summary>
    private static readonly string[] GraphOrder =
        [ReportGraphs.Revenue, ReportGraphs.Attendance, ReportGraphs.Membership, ReportGraphs.Leads, ReportGraphs.Retention, ReportGraphs.Promotion];

    /// <summary>The four strips and the key-figure groups each one shows.</summary>
    private static readonly (string Title, string[] Groups)[] Strips =
    [
        ("Money", ["Money"]), ("Members", ["Members"]), ("Training and growth", ["Training", "Leads"]), ("Retention and development", ["Retention", "Development"])
    ];

    private readonly AppServices _services;
    private readonly ToolTip _tip = new() { AutoPopDelay = 20000, InitialDelay = 200, ReshowDelay = 100 };
    /// <summary>Each graph's own filter (null = all); kept when the period changes.</summary>
    private readonly Dictionary<string, object?> _options = new();
    private readonly Dictionary<string, List<ListOption>> _choices = new();
    private readonly Dictionary<string, int> _versions = new();
    private readonly List<Panel> _strips = new();
    private readonly List<GraphCard> _graphs = new();
    private Label? _compare;
    private FindingsCard? _flags;
    private bool _flagsOpen;   // "Flagged in this report" starts folded to one line; kept while the tab is open
    private Panel? _aging;
    private DataGridView? _agingTable;
    private ReportData? _data;
    private DateRange? _dates;

    internal ReportsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.Primary(btnPdf);   // the page's one main button (Angga, 2026-11-30)
        btnPdf.Enabled = false;
        pnlScroll.Resize += (_, _) => LayoutContent();
        pnlScroll.AutoScrollMargin = new Size(0, Px(14));   // the last card's shadow stays in view at the end
        Disposed += (_, _) => _tip.Dispose();
        // The graphs are pictures: after a switch to dark mode or back they are drawn again in the new colours.
        Action redraw = () => { if (_data is not null && !IsDisposed) RefreshData(); };
        ThemeSwitch.Changed += redraw;
        Disposed += (_, _) => ThemeSwitch.Changed -= redraw;
    }

    public override string HelpText =>
        "\"Flagged in this report\" comes first: figures that crossed a written-down line (each says which rule, and the numbers), with one " +
        "suggested action each: plan a campaign (saved as a draft), or set up an automatic email.\r\n" +
        "The key figures of the period, each compared with the period of equal length just before it: point at a number to read how it " +
        "is counted and what it was before. Six graphs follow, each with its own filter beside its title; point at a bar or a point to read " +
        "its values, or show its table. Unpaid balances by age close the page.\r\n" +
        "Export PDF saves the whole report as a locked snapshot (it can be opened and printed, not edited), with the graphs as the report " +
        "draws them (the graph filters here are for the screen). Each export gets a reference number, kept in the audit log.";

    public override string HelpNote => "Income only (no expenses), so the money figures are revenue, not profit.";

    protected override void InitializeFilters()
    {
        var lookups = _services.Reports.LoadLookups();
        _choices[ReportGraphs.Revenue] = ListOption.WithAll(_services.Payments.ChargeTypeFilterOptions(), "All charge types");
        _choices[ReportGraphs.Attendance] = ListOption.WithAll(lookups.AgeCategoryOptions(), "All ages");
        _choices[ReportGraphs.Membership] = ListOption.WithAll(lookups.PlanFilterOptions(), "All plans");
        _choices[ReportGraphs.Leads] = ListOption.WithAll(ListOption.FromCodes(LeadSources.All, Labels.LeadSource), "All sources");
        _choices[ReportGraphs.Retention] = ListOption.WithAll(RiskRuleTypes.AtRisk.Select(r => new ListOption(r, Labels.AtRiskRule(r))), "All reasons");
        _choices[ReportGraphs.Promotion] = ListOption.WithAll(lookups.BeltRankOptions(), "All belts");
        Pills.Set(flpPeriod, new List<(object? Value, string Text)> { ("month", "This month"), ("3m", "3 months"), ("6m", "6 months"), ("year", "Year") },
            "6m", period =>
            {
                ApplyPeriod(period as string);
                RefreshData();
            });
        _dates = DateRange.Attach(btnDates, () =>
        {
            Pills.Select(flpPeriod, null);   // a range of one's own: no pill
            RefreshData();
        }, allowAny: false);
        ApplyPeriod("6m");
        // Lab 3 (D4): Main, with branch consolidation, chooses this branch, all branches or one branch.
        if (_services.Reports.ConsolidationOptions() is { Count: > 0 } branches)
        {
            UiKit.Bind(cboBranches, branches);
            cboBranches.Visible = true;
            cboBranches.SelectedIndexChanged += (_, _) => RefreshData();
        }
    }

    private void ApplyPeriod(string? code)
    {
        var today = AppClock.Today;
        var month = new DateOnly(today.Year, today.Month, 1);
        var (from, to) = code switch
        {
            "month" => (month, today),
            "3m" => (month.AddMonths(-2), today),
            "year" => (new DateOnly(today.Year, 1, 1), today),
            _ => (month.AddMonths(-5), today)
        };
        _dates?.Set(from, to);
    }

    private ReportFilter? Filter() => _dates is { From: { } from, To: { } to }
        ? new ReportFilter { From = from, To = to, Branches = _services.Reports.ConsolidationBranches(UiKit.SelectedCode(cboBranches)) }
        : null;

    public override void RefreshData()
    {
        if (Filter() is not { } filter) return;
        var size = ChartSize();
        var narrowed = _options.Where(o => o.Value is not null).ToDictionary(o => o.Key, o => o.Value!.ToString());
        var dark = Look.Current.Dark;
        var branches = UiKit.SelectedCode(cboBranches);
        var shown = _graphs.Count > 0 ? _shown : null;
        btnPdf.Enabled = false;
        LoadAsync(() =>
        {
            _services.Retention.Refresh();
            var result = _services.Reports.Get(filter);
            var charts = new List<ReportChart>();
            if (result.Value is { } report)
                for (var i = 0; i < GraphOrder.Length; i++)
                {
                    var key = GraphOrder[i];
                    var chart = report.Charts[i];
                    if (narrowed.TryGetValue(key, out var option) && _services.Reports.Graph(key, filter, option) is { Succeeded: true } own) chart = own.Value!;
                    else if (key == ReportGraphs.Revenue) chart = TotalPerMonth(chart);
                    charts.Add(chart);
                }
            var signature = result.Value is { } data ? Signature(data, charts, narrowed, size, dark, branches) : null;
            // The same figures and graphs as on the page: nothing is drawn again (see Signature).
            var same = signature is not null && signature == shown;
            var images = same ? null : charts.Select(c => c.IsEmpty ? null : ChartRenderer.Render(c, size.Width, size.Height, 1f, Look.Current.Charts)).ToList();
            return (Result: result, Charts: charts, Images: images, Signature: signature);
        }, x =>
        {
            if (!x.Result.Succeeded)
            {
                ShowProblem(x.Result.ErrorText);
                return;
            }
            _data = x.Result.Value!;   // always the fresh report: the exports print its own time
            btnPdf.Enabled = true;
            var images = x.Images;
            if (images is null)
            {
                if (_graphs.Count > 0) return;   // the page already shows exactly this
                images = x.Charts.Select(c => c.IsEmpty ? null : ChartRenderer.Render(c, size.Width, size.Height, 1f, Look.Current.Charts)).ToList();
            }
            _shown = x.Signature;
            Build(_data, x.Charts, images);
        });
    }

    /// <summary>What the page shows, as built last (null: nothing built yet, or a problem is shown).</summary>
    private string? _shown;

    private static readonly System.Text.Json.JsonSerializerOptions SignatureJson =
        new() { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };   // a heat map's NaN days

    /// <summary>
    /// Everything the page shows, as one text: the period and branches, the key figures, each graph (with its own
    /// filter), the unpaid balances by age, the graphs' size and the colours (day or night). The page is built again
    /// only when this changes (speed, 2026-12-07: going back to Reports rebuilt about 150 controls and drew the six
    /// graphs again, 1.2 to 2 s, for the same figures). The report's preparation time is left out (it is in the exports).
    /// </summary>
    private static string Signature(ReportData data, List<ReportChart> charts, Dictionary<string, string?> narrowed, Size size, bool dark, string? branches) =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            data.Period, data.ComparedWith, data.Scope, data.Branch, branches,
            data.Kpis, data.Aging, data.Findings,
            Charts = charts.Select(c => new { c.Title, c.Subtitle, c.Kind, c.IsMoney, c.LabelHeader, c.EmptyText, c.Labels, Series = c.Series.Select(s => new { s.Name, s.Values }) }),
            Narrowed = narrowed.OrderBy(n => n.Key).Select(n => $"{n.Key}={n.Value}"),
            size.Width, size.Height, dark
        }, SignatureJson);

    /// <summary>"All charge types" on screen: one total per month, as in the version 3 design (the report itself stacks the types).</summary>
    private static ReportChart TotalPerMonth(ReportChart stacked) => new()
    {
        Title = stacked.Title,
        Subtitle = "Collected",
        Kind = ReportChartKind.GroupedColumns,
        IsMoney = true,
        LabelHeader = stacked.LabelHeader,
        Labels = stacked.Labels,
        Series = [new("Collected", Enumerable.Range(0, stacked.Labels.Length).Select(i => stacked.Series.Sum(s => s.Values[i])).ToArray())],
        EmptyText = stacked.EmptyText
    };

    /// <summary>One graph's own filter changed: only that graph is drawn again.</summary>
    private async void UpdateGraph(string key, object? value)
    {
        _options[key] = value;
        if (Filter() is not { } filter || _graphs.FirstOrDefault(g => g.Key == key) is not { } card) return;
        var version = _versions[key] = _versions.GetValueOrDefault(key) + 1;
        var size = ChartSize();
        var option = value?.ToString();
        card.Panel.UseWaitCursor = true;
        try
        {
            var (result, image) = await Task.Run(() =>
            {
                var r = _services.Reports.Graph(key, filter, option);
                var img = r.Value is { IsEmpty: false } c ? ChartRenderer.Render(c, size.Width, size.Height, 1f, Look.Current.Charts) : null;
                return (r, img);
            });
            if (version != _versions[key] || IsDisposed || card.Panel.IsDisposed) return;
            if (!result.Succeeded) UiKit.ShowInfo(FindForm(), result.ErrorText, "Reports");
            else card.Show(result.Value!, image, Subtitle(key, result.Value!));
        }
        catch (Exception ex)
        {
            if (!IsDisposed) UiKit.ShowInfo(FindForm(), "Couldn't draw the graph: " + ex.GetBaseException().Message, "Reports");
        }
        finally
        {
            if (!card.Panel.IsDisposed) card.Panel.UseWaitCursor = false;
        }
    }

    /// <summary>The short line under a graph's title, in the words of its filter (the full sentence is its tooltip).</summary>
    private string Subtitle(string key, ReportChart chart)
    {
        var chosen = _options.GetValueOrDefault(key) is { } value && _choices.TryGetValue(key, out var list) ? list.FirstOrDefault(o => Equals(o.Value, value))?.Label : null;
        return key switch
        {
            ReportGraphs.Revenue => chosen is null ? "Collected" : $"Collected for {chosen}",
            ReportGraphs.Attendance => chosen is null ? "By weekday and week" : $"{chosen}, by weekday",
            ReportGraphs.Membership => chosen is null ? "As of today" : $"{chosen} plan, as of today",
            ReportGraphs.Leads => chosen is null ? "Leads in the period" : $"From {chosen}, in the period",
            ReportGraphs.Retention => chosen is null ? "Per month" : $"{chosen}, per month",
            ReportGraphs.Promotion => chosen is null ? "Tests in the period" : $"Tested for {chosen}",
            _ => chart.Subtitle
        };
    }

    // ---------------------------------------------------------------- layout

    private int Px(float v) => Skin.Px(pnlScroll, v);

    /// <summary>The width the cards share (a scroll bar is allowed for, so the layout doesn't jump when it appears).</summary>
    private int ContentWidth() => Math.Max(Px(600), pnlScroll.Width - SystemInformation.VerticalScrollBarWidth - 2 * Px(4));

    private int GraphWidth() => (ContentWidth() - 2 * Px(Gap)) / 3;

    private Size ChartSize() => new(Math.Max(Px(240), GraphWidth() - 2 * Px(10)), Px(196));

    private void ShowProblem(string text)
    {
        Clear();
        _compare = new Label { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Danger, Text = text, TextAlign = ContentAlignment.MiddleLeft };
        pnlScroll.Controls.Add(_compare);
        LayoutContent();
    }

    private void Clear()
    {
        foreach (var old in pnlScroll.Controls.Cast<Control>().ToList()) old.Dispose();
        pnlScroll.Controls.Clear();
        _strips.Clear();
        _graphs.Clear();
        _compare = null;
        _flags = null;
        _aging = null;
        _agingTable = null;
        _detail = null;   // disposed with the page's other controls; reopened by Build when a figure was open
        _breakdown = null;
        pnlScroll.AutoScrollPosition = Point.Empty;
    }

    private void Build(ReportData data, List<ReportChart> charts, List<ChartImage?> images)
    {
        pnlScroll.SuspendLayout();
        Clear();
        _compare = new Label
        {
            AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Muted, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
            Text = $"{data.Period}, compared with {data.ComparedWith} (the period of equal length before it)." +
                   (UiKit.SelectedCode(cboBranches) is not null ? $"   Branches: {data.Scope}" : "")
        };
        pnlScroll.Controls.Add(_compare);

        // QA round: what the figures flag comes first, each with its rule and one suggested action.
        _flags = new FindingsCard(this, data);
        pnlScroll.Controls.Add(_flags.Panel);

        var rows = new List<FlowLayoutPanel>();
        _numbers.Clear();
        foreach (var (title, groups) in Strips)
        {
            var strip = new Panel { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Padding = new Padding(Px(18), Px(12), Px(18), Px(8)) };
            var eyebrow = new Label { Text = title, Dock = DockStyle.Top, Height = Px(22), UseMnemonic = false, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            if (Skin.On) Skin.SetRole(eyebrow, Role.Eyebrow);
            var numbers = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
            strip.Controls.Add(numbers);
            strip.Controls.Add(eyebrow);
            pnlScroll.Controls.Add(strip);
            var row = _strips.Count / 2;   // the strips sit two to a row
            KpiStrip.Fill(numbers, _tip, data.Kpis.Where(k => groups.Contains(k.Group))
                .Select(k => new KpiStrip.Kpi(ShortName(k.Name), Compact(k.Value), Note(k), Explain(k, data), k.Name)), key => ToggleBreakdown(key, row));
            rows.Add(numbers);
            _numbers.Add(numbers);
            _strips.Add(strip);
        }
        // The four strips share their columns: each as wide as its longest value, label or note needs
        // ("Promotion pass rate"), so nothing is cut and the columns line up from strip to strip.
        var needs = Enumerable.Range(0, rows.Max(row => row.Controls.Count))
            .Select(i => rows.Where(row => i < row.Controls.Count).Max(row => KpiStrip.Need(row.Controls[i]))).ToList();
        foreach (var numbers in rows)
        {
            numbers.Resize += (_, _) => KpiStrip.Even(numbers, needs);
            KpiStrip.Even(numbers, needs);
        }

        for (var i = 0; i < charts.Count && i < GraphOrder.Length; i++)
        {
            var card = new GraphCard(this, GraphOrder[i]);
            pnlScroll.Controls.Add(card.Panel);
            card.Show(charts[i], images[i], Subtitle(GraphOrder[i], charts[i]));
            _graphs.Add(card);
        }

        _aging = AgingCard(data);
        pnlScroll.Controls.Add(_aging);
        LayoutContent();
        pnlScroll.ResumeLayout();
        // A breakdown that was open stays open for the new period.
        if (_openKpi is { } open) OpenBreakdown(open, _openRow);
    }

    // ---------------------------------------------------------------- key figure breakdown

    private readonly List<FlowLayoutPanel> _numbers = new();
    private string? _openKpi;
    private int _openRow;
    private Panel? _detail;
    private Label? _detailTitle, _detailDefinition;
    private BreakdownView? _breakdown;
    private int _breakdownVersion;

    /// <summary>A key figure was clicked: show what it is made of under its row, or close it when it was open.</summary>
    private void ToggleBreakdown(string kpi, int row)
    {
        if (_openKpi == kpi)
        {
            CloseBreakdown();
            return;
        }
        OpenBreakdown(kpi, row);
    }

    private void CloseBreakdown()
    {
        _openKpi = null;
        _breakdownVersion++;
        foreach (var numbers in _numbers) KpiStrip.Mark(numbers, null);
        if (_detail is not null)
        {
            pnlScroll.Controls.Remove(_detail);
            _detail.Dispose();
            _detail = null;
        }
        LayoutContent();
    }

    private async void OpenBreakdown(string kpi, int row)
    {
        if (Filter() is not { } filter) return;
        _openKpi = kpi;
        _openRow = row;
        foreach (var numbers in _numbers) KpiStrip.Mark(numbers, kpi);
        if (_detail is null)
        {
            _detail = new Panel { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Name = "pnlBreakdown" };
            _detailTitle = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 11F, FontStyle.Bold) };
            _detailDefinition = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Muted };
            var close = new LinkLabel { Text = "Close", AutoSize = true, LinkBehavior = LinkBehavior.HoverUnderline, Name = "lnkClose" };
            close.LinkClicked += (_, _) => CloseBreakdown();
            _breakdown = new BreakdownView();
            _detail.Controls.AddRange([_detailTitle, _detailDefinition, close, _breakdown]);
            _detail.Resize += (_, _) => ArrangeBreakdown();
            pnlScroll.Controls.Add(_detail);
        }
        var shown = _data?.Kpis.FirstOrDefault(k => k.Name == kpi);
        _detailTitle!.Text = shown is null ? kpi : $"{kpi}: {shown.Value}";
        _detailDefinition!.Text = shown?.Definition ?? "";
        _tip.SetToolTip(_detailDefinition, shown?.Definition ?? "");
        _breakdown!.ShowMessage("Loading…");
        LayoutContent();
        var version = ++_breakdownVersion;
        try
        {
            var result = await Task.Run(() => _services.Reports.Breakdown(kpi, filter));
            if (version != _breakdownVersion || IsDisposed || _breakdown is null || _breakdown.IsDisposed) return;
            if (result.Succeeded) _breakdown.Show(result.Value!.Sections);
            else _breakdown.ShowMessage(result.ErrorText);
        }
        catch (Exception ex)
        {
            if (version == _breakdownVersion && _breakdown is { IsDisposed: false }) _breakdown.ShowMessage("Couldn't load the breakdown: " + ex.GetBaseException().Message);
        }
        LayoutContent();
    }

    /// <summary>The breakdown card's height for its content at the page's width.</summary>
    private int BreakdownHeight() => _breakdown is null ? 0 : Px(16) + Px(48) + _breakdown.Needed + Px(16);

    private void ArrangeBreakdown()
    {
        if (_detail is null || _breakdown is null) return;
        int pad = Px(18), w = _detail.ClientSize.Width;
        var close = _detail.Controls["lnkClose"]!;
        close.Location = new Point(w - pad - close.Width, Px(16));
        _detailTitle!.Bounds = new Rectangle(pad, Px(14), Math.Max(Px(60), w - 2 * pad - close.Width - Px(10)), Px(22));
        _detailDefinition!.Bounds = new Rectangle(pad, Px(38), Math.Max(Px(60), w - 2 * pad), Px(18));
        _breakdown.Bounds = new Rectangle(pad, Px(64), Math.Max(Px(60), w - 2 * pad), _breakdown.Needed);
    }

    /// <summary>The strips two to a row, the graphs three to a row, the aging table across.</summary>
    private void LayoutContent()
    {
        if (_compare is null) return;
        var origin = pnlScroll.AutoScrollPosition;
        void Place(Control c, int x, int y, int w, int h) => c.Bounds = new Rectangle(origin.X + x, origin.Y + y, w, h);
        int pad = Px(4), gap = Px(Gap), width = ContentWidth();
        var y = pad;
        Place(_compare, pad, y, width, Px(24));
        y += Px(32);
        if (_flags is not null)
        {
            var height = _flags.Arrange(width);
            Place(_flags.Panel, pad, y, width, height);
            y += height + gap;
        }
        if (_strips.Count > 0)
        {
            var stripWidth = (width - gap) / 2;
            for (var row = 0; row * 2 < _strips.Count; row++)
            {
                for (var i = row * 2; i < Math.Min(_strips.Count, row * 2 + 2); i++)
                    Place(_strips[i], pad + i % 2 * (stripWidth + gap), y, stripWidth, Px(StripHeight));
                y += Px(StripHeight) + gap;
                // An open breakdown opens right under the row of the figure clicked.
                if (_detail is not null && row == _openRow)
                {
                    Place(_detail, pad, y, width, BreakdownHeight());
                    ArrangeBreakdown();
                    y += BreakdownHeight() + gap;
                }
            }
        }
        if (_graphs.Count > 0)
        {
            var graphWidth = GraphWidth();
            for (var i = 0; i < _graphs.Count; i++)
            {
                Place(_graphs[i].Panel, pad + i % 3 * (graphWidth + gap), y + i / 3 * (Px(GraphHeight) + gap), graphWidth, Px(GraphHeight));
                _graphs[i].Arrange();
            }
            y += (_graphs.Count + 2) / 3 * (Px(GraphHeight) + gap);
        }
        if (_aging is not null && _agingTable is { } table)
        {
            // The card holds the whole table, its header and every row; the page scrolls, not the table.
            var tableHeight = table.ColumnHeadersHeight + table.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 2;
            table.Bounds = new Rectangle(Px(18), Px(62), Math.Max(Px(200), width - 2 - 2 * Px(18)), tableHeight);
            Place(_aging, pad, y, width, Px(62) + tableHeight + Px(18));
        }
    }

    // ---------------------------------------------------------------- key figures

    private static string ShortName(string name) => name switch
    {
        "Active members today" => "Active today",
        "Let-ins per active member per week" => "Per member a week",
        "Tournament entries submitted" => "Tournament entries",
        _ => name
    };

    /// <summary>Whole pesos read without ".00" in the strips (the tooltip and the exports keep the centavos).</summary>
    private static string Compact(string value) => value.StartsWith('₱') && value.EndsWith(".00") ? value[..^3] : value;

    /// <summary>
    /// The line under a number: its own note ("24 of 31", "none before"), else what it was before; in the
    /// v3 strip's few words ("5 expire in 7 days", "24 flagged"). The tooltip has the full sentence.
    /// </summary>
    private static string Note(ReportKpi k)
    {
        var note = k.Note.Length > 0 ? k.Note : k.Previous is { } before ? $"before {before}" : "";
        note = System.Text.RegularExpressions.Regex.Replace(note, @"(₱[\d,]+)\.00\b", "$1");
        return note.Replace(" expire within 7 days", " expire in 7 days").Replace(" flagged in the period", " flagged");
    }

    private static string Explain(ReportKpi k, ReportData data) =>
        k.Definition + (k.Note.Length > 0 ? $"{Environment.NewLine}{k.Note}" : "") +
        (k.Previous is { } before ? $"{Environment.NewLine}Before ({data.ComparedWith}): {before}" : "");

    /// <summary>
    /// Unpaid balances by age, across the page. The whole table shows (no scroll bar of its own), and it is
    /// read, not picked from, so no row is highlighted.
    /// </summary>
    private Panel AgingCard(ReportData data)
    {
        var card = new Panel { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
        card.Controls.Add(new Label { Text = "Unpaid balances by age", Location = new Point(Px(18), Px(14)), AutoSize = true, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 11F, FontStyle.Bold), UseMnemonic = false });
        card.Controls.Add(new Label { Text = "Every open charge, as of today", Location = new Point(Px(18), Px(38)), AutoSize = true, ForeColor = UiKit.Muted, UseMnemonic = false });
        var table = new DataGridView { Location = new Point(Px(18), Px(62)), Size = new Size(Px(620), Px(150)), ScrollBars = ScrollBars.None, TabStop = false };
        UiKit.StyleGrid(table);
        if (!Skin.On) table.RowTemplate.Height = Px(24);   // the skin's rows are taller; the card fits them (LayoutContent)
        table.Columns.Add("age", "Age");
        foreach (var name in new[] { "Charges", "Amount" }) table.Columns[table.Columns.Add(name, name)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        table.Columns[0].FillWeight = 50;
        table.Columns[1].FillWeight = 20;
        table.Columns[2].FillWeight = 30;
        foreach (var a in data.Aging) table.Rows.Add(a.Bucket, a.Charges.ToString("#,##0"), AppClock.FormatMoney(a.Amount));
        var total = table.Rows[table.Rows.Add("Total", data.Aging.Sum(a => a.Charges).ToString("#,##0"), AppClock.FormatMoney(data.Aging.Sum(a => a.Amount)))];
        total.DefaultCellStyle.Font = Skin.On ? SkinFonts.Records(9.25f, bold: true) : new Font("Segoe UI", 9F, FontStyle.Bold);
        table.SelectionChanged += (_, _) => table.ClearSelection();
        card.Controls.Add(table);
        _agingTable = table;
        return card;
    }

    // ---------------------------------------------------------------- export

    /// <summary>
    /// The report as a locked PDF snapshot (the only export, QA round): a reference number on every page, and the export
    /// kept in the audit log under that number once the file is written.
    /// </summary>
    private void btnPdf_Click(object? sender, EventArgs e)
    {
        if (_data is not { } d) return;
        var reference = NTA.APPLICATION.Services.ReportService.NewReference(AppClock.UtcNow);
        FileSaver.Save(FindForm(), $"{d.FileName}-{reference}", ".pdf", () => ReportExport.ToPdf(d, reference),
            saved: () => UiKit.Check(FindForm(), _services.Reports.RecordExport(d, reference), "Export"));
    }

    // ---------------------------------------------------------------- flagged in this report

    /// <summary>A finding's action: plan a campaign from it, or set up the automatic email it names.</summary>
    private void Act(ReportFinding f)
    {
        var owner = FindForm()!;
        if (_data is not { } report) return;
        if (f.Action == FindingActions.Campaign)
        {
            if (CampaignWizardForm.FromFinding(owner, _services, f, report) is null) return;
            UiKit.ShowInfo(owner, "The campaign is saved as a draft in Development & Retention → Retention Insights → 3 Act: Campaigns. " +
                                  "Start it there when you are ready: nothing is sent before that, and its emails are drafts for review.", "Campaign planned");
        }
        else if (!AutomaticEmailForm.Open(owner, _services, f.TemplateType, f.TriggerKind)) return;
        RefreshData();   // "Already planned", or the email's new state
    }

    /// <summary>
    /// "Flagged in this report": one row per finding (how serious, what, the numbers, the rule, the suggestion) with its
    /// action on the right. Actions only where they can be carried out: this branch's report, and the right role.
    /// </summary>
    private sealed class FindingsCard
    {
        private sealed record Row(ReportFinding Finding, Panel Line, Label Level, Label Title, Label Evidence, Label Rule, Label Suggestion, Button? Action, Label? Note);

        private readonly ReportsTab _tab;
        private readonly Label _title = new() { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Text = "Flagged in this report" };
        private readonly Label _subtitle = new() { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Muted };
        private readonly Label _summary = new() { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Ink };
        private readonly Button _toggle = new() { Name = "btnFindingsToggle", UseMnemonic = false };
        private readonly List<Row> _rows = new();

        public Panel Panel { get; } = new() { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Name = "pnlFindings" };

        public FindingsCard(ReportsTab tab, ReportData data)
        {
            _tab = tab;
            Panel.Controls.AddRange([_title, _summary, _toggle, _subtitle]);
            var serious = data.Findings.Count(f => f.Level == FindingLevels.NeedsAttention);
            // Folded (the default): one line with the count and what was flagged; the KPIs and graphs follow right under it.
            _title.Text = data.Findings.Count == 0 ? "Flagged in this report: nothing"
                : $"Flagged in this report: {data.Findings.Count}" + (serious > 0 ? $" ({serious} need{(serious == 1 ? "s" : "")} attention)" : "");
            _summary.Text = data.Findings.Count == 0 ? "No figure crossed a warning line in this period."
                : string.Join("   ·   ", data.Findings.Select(f => f.Title));
            _toggle.Visible = data.Findings.Count > 0;
            UiKit.Secondary(_toggle);
            _toggle.Click += (_, _) =>
            {
                _tab._flagsOpen = !_tab._flagsOpen;
                _tab.LayoutContent();
            };
            _subtitle.Text = data.Findings.Count == 0
                ? $"Nothing crossed a warning line in this period. Checked: {FindingCodes.Checked}."
                : $"{data.Findings.Count} figure{(data.Findings.Count == 1 ? "" : "s")} crossed a written-down line" +
                  (serious > 0 ? $" ({serious} need{(serious == 1 ? "s" : "")} attention)" : "") +
                  ". Each says which rule flagged it and suggests one action. Checked: " + FindingCodes.Checked + ".";
            var session = tab._services.Session;
            var canPlan = tab._services.Campaigns.CanWrite;
            var canEmail = session.IsAdmin && session.CanWrite(NTA.DOMAIN.Licensing.Features.Configuration);
            foreach (var f in data.Findings)
            {
                var line = new Panel { Height = 1, BackColor = UiKit.Line };
                var level = new Label { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Text = $"{f.Level.ToUpperInvariant()}   ·   {f.Area.ToUpperInvariant()}" };
                if (Skin.On) Skin.SetRole(level, Role.Eyebrow);
                var title = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Text = f.Title };
                var evidence = new Label { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Ink, Text = f.Evidence };
                var rule = new Label { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Muted, Text = "Why flagged: " + f.Rule };
                var suggestion = new Label { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Ink, Text = "Suggested: " + f.Suggestion };
                Button? action = null;
                string? note = null;
                if (f.Action.Length == 0) note = null;
                else if (!data.ThisBranchOnly) note = "Act on it from this branch's own report (Branches: this branch).";
                else if (f.PlannedAs is { } planned) note = $"Already planned: {planned}. See Retention Insights → 3 Act: Campaigns.";
                else if (f.Action == FindingActions.Campaign && !canPlan) note = "Campaigns are planned by a Manager or an Admin.";
                else if (f.Action == FindingActions.AutomaticEmail && !canEmail) note = "Automatic emails are set by an Admin at the Main branch (Business → Configuration).";
                else
                {
                    action = new Button { Text = f.ActionText, Name = "btnFinding" + _rows.Count, UseMnemonic = false };
                    UiKit.Secondary(action);
                    var finding = f;
                    action.Click += (_, _) => _tab.Act(finding);
                    note = f.ReachText;   // how many the suggested group finds today
                }
                var noteLabel = note is null ? null : new Label { AutoSize = false, UseMnemonic = false, ForeColor = UiKit.Muted, Text = note };
                Panel.Controls.AddRange(new Control?[] { line, level, title, evidence, rule, suggestion, action, noteLabel }.OfType<Control>().ToArray());
                _tab._tip.SetToolTip(title, $"{f.Title}\r\n{f.Evidence}\r\nWhy flagged: {f.Rule}");
                _rows.Add(new Row(f, line, level, title, evidence, rule, suggestion, action, noteLabel));
            }
        }

        /// <summary>Lays the rows out for <paramref name="width"/>; returns the card's height.</summary>
        public int Arrange(int width)
        {
            int Px(float v) => _tab.Px(v);
            int pad = Px(18), inner = width - 2 - 2 * pad, side = Px(190), gutter = Px(16);
            int Tall(Label label, int w) => TextRenderer.MeasureText(label.Text, label.Font, new Size(Math.Max(Px(60), w), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + Px(2);
            var open = _tab._flagsOpen && _rows.Count > 0;
            var toggleWidth = _toggle.Visible ? Px(150) : 0;
            var y = Px(14);
            _title.Bounds = new Rectangle(pad, y, inner - toggleWidth - gutter, Px(24));
            _toggle.Text = open ? "Hide details ▴" : "Show details ▾";
            if (_toggle.Visible) _toggle.Bounds = new Rectangle(pad + inner - toggleWidth, y, toggleWidth, Px(32));
            _summary.Visible = !open;
            _subtitle.Visible = open;
            foreach (var r in _rows)
                foreach (var c in new Control?[] { r.Line, r.Level, r.Title, r.Evidence, r.Rule, r.Suggestion, r.Action, r.Note })
                    if (c is not null) c.Visible = open;
            y += Px(26);
            if (!open)
            {
                _summary.Bounds = new Rectangle(pad, y, inner - toggleWidth - gutter, Px(22));
                return y + Px(22) + Px(12);
            }
            var h = Tall(_subtitle, inner);
            _subtitle.Bounds = new Rectangle(pad, y, inner, h);
            y += h + Px(10);
            var text = inner - side - gutter;
            foreach (var r in _rows)
            {
                r.Line.Bounds = new Rectangle(pad, y, inner, 1);
                y += Px(10);
                var top = y;
                r.Level.Bounds = new Rectangle(pad, y, text, Px(18));
                y += Px(18);
                r.Title.Bounds = new Rectangle(pad, y, text, Px(22));
                y += Px(23);
                foreach (var label in new[] { r.Evidence, r.Rule, r.Suggestion })
                {
                    h = Tall(label, text);
                    label.Bounds = new Rectangle(pad, y, text, h);
                    y += h + Px(3);
                }
                var right = pad + inner - side;
                var sideBottom = top + Px(18);
                if (r.Action is { } button)
                {
                    button.Bounds = new Rectangle(right, sideBottom, side, Px(32));
                    sideBottom = button.Bottom;
                }
                if (r.Note is { } note)
                {
                    h = Tall(note, side);
                    note.Bounds = new Rectangle(right, sideBottom + Px(4), side, h);
                    sideBottom = note.Bottom;
                }
                y = Math.Max(y, sideBottom) + Px(8);
            }
            return y + Px(8);
        }
    }

    // ---------------------------------------------------------------- one graph

    /// <summary>One graph card: title and short subtitle with the graph's own filter beside them; the picture (or its table); "Show table".</summary>
    private sealed class GraphCard
    {
        private readonly ReportsTab _tab;
        private readonly Label _title = new() { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 11F, FontStyle.Bold) };
        private readonly Label _subtitle = new() { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, ForeColor = UiKit.Muted };
        private readonly Control _filter;
        private readonly PictureBox _picture = new() { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        private readonly DataGridView _table = new() { Visible = false };
        private readonly Label _empty = new() { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, ForeColor = UiKit.Muted, Visible = false };
        private readonly LinkLabel _toggle = new() { Text = "Show table", AutoSize = true, LinkBehavior = LinkBehavior.HoverUnderline };
        private ChartImage? _image;
        private string? _shown;
        private bool _binding;

        public GraphCard(ReportsTab tab, string key)
        {
            _tab = tab;
            Key = key;
            UiKit.StyleGrid(_table);
            _filter = Choice();
            Panel.Controls.AddRange([_title, _subtitle, _filter, _picture, _table, _empty, _toggle]);
            _toggle.LinkClicked += (_, _) => ShowTable(!_table.Visible);
            _picture.MouseMove += (_, e) => PointAt(e.Location);
            _picture.MouseLeave += (_, _) =>
            {
                _shown = null;
                _tab._tip.Hide(_picture);
            };
        }

        public string Key { get; }

        public Panel Panel { get; } = new() { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };

        private int Px(float v) => Skin.Px(Panel, v);

        private Control Choice()
        {
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            _binding = true;
            try { UiKit.Bind(combo, _tab._choices[Key], _tab._options.GetValueOrDefault(Key)); }
            finally { _binding = false; }
            if (combo.SelectedIndex < 0 && combo.Items.Count > 0) combo.SelectedIndex = 0;
            combo.SelectedIndexChanged += (_, _) =>
            {
                if (!_binding) _tab.UpdateGraph(Key, UiKit.Selected(combo)?.Value);
            };
            return combo;
        }

        /// <summary>Places the parts for the card's current size.</summary>
        public void Arrange()
        {
            int pad = Px(14), w = Panel.ClientSize.Width, h = Panel.ClientSize.Height;
            if (_filter is ComboBox combo) combo.Width = Math.Min(Px(150), Math.Max(Px(110), w / 2 - pad));
            var filterWidth = _filter is FlowLayoutPanel track ? track.PreferredSize.Width : _filter.Width;
            _filter.Location = new Point(w - pad - filterWidth, _filter is FlowLayoutPanel ? pad - Px(3) : pad + Px(2));
            var textWidth = Math.Max(Px(60), w - 2 * pad - filterWidth - Px(10));
            _title.Bounds = new Rectangle(pad, pad, textWidth, Px(22));
            _subtitle.Bounds = new Rectangle(pad, pad + Px(23), textWidth, Px(18));
            var top = pad + Px(48);
            var bottom = h - pad - Px(18);
            _picture.Bounds = new Rectangle(Px(4), top, w - Px(8), Math.Max(Px(40), bottom - top));
            _table.Bounds = new Rectangle(pad, top, w - 2 * pad, Math.Max(Px(40), bottom - top));
            _empty.Bounds = new Rectangle(pad, top, w - 2 * pad, Math.Max(Px(40), bottom - top));
            _toggle.Location = new Point(w - pad - _toggle.Width, h - pad - _toggle.Height + Px(4));
        }

        /// <summary>Shows a graph (and fills its table); an empty one says so instead.</summary>
        public void Show(ReportChart chart, ChartImage? image, string subtitle)
        {
            _title.Text = chart.Title;
            _subtitle.Text = subtitle;
            _tab._tip.SetToolTip(_subtitle, chart.Subtitle);
            _image = image;
            var old = _picture.Image;
            _picture.Image = null;
            old?.Dispose();
            FillTable(chart);
            if (image is null)
            {
                _empty.Text = chart.EmptyText;
                _empty.Visible = true;
                _picture.Visible = _table.Visible = _toggle.Visible = false;
                return;
            }
            using (var stream = new MemoryStream(image.Png))
            using (var decoded = new Bitmap(stream))
                _picture.Image = new Bitmap(decoded);   // a copy that no longer needs the stream
            _empty.Visible = false;
            _toggle.Visible = true;
            ShowTable(false);
        }

        private void FillTable(ReportChart chart)
        {
            _table.Rows.Clear();
            _table.Columns.Clear();
            _table.Columns.Add("label", chart.LabelHeader.Length > 0 ? chart.LabelHeader : " ");
            foreach (var s in chart.Series) _table.Columns[_table.Columns.Add(s.Name, s.Name)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            for (var i = 0; i < chart.Labels.Length; i++)
                _table.Rows.Add(chart.Series.Select(s => (object)(double.IsNaN(s.Values[i]) ? "" : chart.IsMoney ? AppClock.FormatMoney((decimal)s.Values[i]) : s.Values[i].ToString("#,##0")))
                    .Prepend(chart.Labels[i].Replace('\n', ' ')).ToArray());
        }

        private void ShowTable(bool table)
        {
            _table.Visible = table;
            _picture.Visible = !table;
            _toggle.Text = table ? "Show graph" : "Show table";
            Arrange();
        }

        /// <summary>The value under the pointer (the picture is zoomed into its box, so pointer positions are mapped back).</summary>
        private void PointAt(Point at)
        {
            if (_image is null || _picture.Width == 0 || _picture.Height == 0) return;
            var scale = Math.Min(_picture.Width / (float)_image.Width, _picture.Height / (float)_image.Height);
            var offsetX = (_picture.Width - _image.Width * scale) / 2f;
            var offsetY = (_picture.Height - _image.Height * scale) / 2f;
            var x = (at.X - offsetX) / scale;
            var y = (at.Y - offsetY) / scale;
            var hit = _image.Hits.FirstOrDefault(h => h.Contains(x, y))?.Text;
            if (hit == _shown) return;
            _shown = hit;
            if (hit is null) _tab._tip.Hide(_picture);
            else _tab._tip.Show(hit, _picture, at.X + 14, at.Y + 14);
        }
    }
}
