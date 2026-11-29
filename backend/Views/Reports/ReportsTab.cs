using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOCUMENTS;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Reports;

/// <summary>
/// Reports (Admin): key figures compared with the period before, six graphs (point at one to read
/// its values, or show its table), unpaid balances by age, and export to PDF or Excel.
/// </summary>
public partial class ReportsTab : DataTabBase
{
    private const string Custom = "custom";
    private const int ChartWidth = 506, ChartHeight = 236;
    private readonly AppServices _services;
    private readonly ToolTip _tip = new() { AutoPopDelay = 20000, InitialDelay = 200, ReshowDelay = 100 };
    private ReportData? _data;
    private bool _settingPeriod;

    internal ReportsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.Primary(btnPdf, btnExcel);
        lblTitle.ForeColor = UiKit.Ink;
        btnPdf.Enabled = btnExcel.Enabled = false;
        Disposed += (_, _) => _tip.Dispose();
    }

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboPeriod,
        [
            new ListOption("month", "This month"), new ListOption("lastmonth", "Last month"), new ListOption("3m", "Last 3 months"),
            new ListOption("6m", "Last 6 months"), new ListOption("year", "This year"), new ListOption(Custom, "Custom range")
        ], "6m");
        ApplyPeriod("6m");
    }

    public override void RefreshData()
    {
        var filter = new ReportFilter { From = UiKit.ToDateOnly(dtpFrom), To = UiKit.ToDateOnly(dtpTo) };
        if (filter.From > filter.To)
        {
            lblSubtitle.Text = "The \"From\" date is after the \"To\" date.";
            btnPdf.Enabled = btnExcel.Enabled = false;
            return;
        }
        LoadAsync(() =>
        {
            _services.Retention.Refresh();
            var result = _services.Reports.Get(filter);
            var images = result.Value?.Charts.Select(c => c.IsEmpty ? null : ChartRenderer.Render(c, ChartWidth, ChartHeight)).ToList();
            return (Result: result, Images: images);
        }, x =>
        {
            if (!x.Result.Succeeded) { lblSubtitle.Text = x.Result.ErrorText; return; }
            _data = x.Result.Value!;
            lblSubtitle.Text = $"{_data.Period}, compared with {_data.ComparedWith}. Income only (no expenses), so money figures are revenue, not profit.";
            btnPdf.Enabled = btnExcel.Enabled = true;
            Build(_data, x.Images!);
        });
    }

    // ---------------------------------------------------------------- layout

    private void Build(ReportData data, List<ChartImage?> images)
    {
        pnlScroll.SuspendLayout();
        foreach (var old in pnlScroll.Controls.Cast<Control>().ToList()) old.Dispose();
        pnlScroll.Controls.Clear();
        pnlScroll.AutoScrollPosition = Point.Empty;
        var y = 8;

        // Key figures, grouped; four tiles to a row.
        var column = 0;
        foreach (var kpi in data.Kpis)
        {
            pnlScroll.Controls.Add(Tile(kpi, new Point(column * 262, y)));
            if (++column < 4) continue;
            column = 0;
            y += 92;
        }
        if (column > 0) y += 92;
        y += 6;

        for (var i = 0; i < data.Charts.Count; i++)
        {
            pnlScroll.Controls.Add(ChartCard(data.Charts[i], images[i], new Point(i % 2 * 524, y)));
            if (i % 2 == 1) y += 318;
        }
        if (data.Charts.Count % 2 == 1) y += 318;
        pnlScroll.Controls.Add(AgingCard(data, new Point(0, y)));
        pnlScroll.ResumeLayout();
    }

    private Panel Tile(ReportKpi kpi, Point at)
    {
        var tile = new Panel { Location = at, Size = new Size(254, 84), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        tile.Controls.Add(new Label { Text = kpi.Name, Location = new Point(10, 6), Size = new Size(236, 18), ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true });
        tile.Controls.Add(new Label { Text = kpi.Value, Location = new Point(8, 24), Size = new Size(238, 30), ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 15F, FontStyle.Bold) });
        tile.Controls.Add(new Label
        {
            Text = kpi.Previous is null ? kpi.Note : string.Join(" · ", new[] { $"before: {kpi.Previous}", kpi.Note }.Where(s => s.Length > 0)),
            Location = new Point(10, 58), Size = new Size(238, 18), ForeColor = UiKit.Muted, Font = new Font("Segoe UI", 8.25F), AutoEllipsis = true
        });
        _tip.SetToolTip(tile, kpi.Definition);
        foreach (Control c in tile.Controls) _tip.SetToolTip(c, kpi.Definition);
        return tile;
    }

    private Panel ChartCard(ReportChart chart, ChartImage? image, Point at)
    {
        var card = new Panel { Location = at, Size = new Size(516, 308), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        card.Controls.Add(new Label { Text = chart.Title, Location = new Point(12, 8), AutoSize = true, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
        card.Controls.Add(new Label { Text = chart.Subtitle, Location = new Point(12, 28), AutoSize = true, ForeColor = UiKit.Muted });
        if (image is null)
        {
            card.Controls.Add(new Label { Text = chart.EmptyText, Location = new Point(12, 130), Size = new Size(490, 30), TextAlign = ContentAlignment.MiddleCenter, ForeColor = UiKit.Muted });
            return card;
        }
        var picture = new PictureBox { Location = new Point(4, 56), Size = new Size(ChartWidth, ChartHeight), SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = chart.Title };
        using (var stream = new MemoryStream(image.Png)) picture.Image = new Bitmap(stream);
        picture.Disposed += (_, _) => picture.Image?.Dispose();
        string? shown = null;
        picture.MouseMove += (_, e) =>
        {
            var hit = image.Hits.FirstOrDefault(h => h.Contains(e.X * image.Width / (float)picture.Width, e.Y * image.Height / (float)picture.Height))?.Text;
            if (hit == shown) return;
            shown = hit;
            if (hit is null) _tip.Hide(picture); else _tip.Show(hit, picture, e.X + 14, e.Y + 14);
        };
        picture.MouseLeave += (_, _) => { shown = null; _tip.Hide(picture); };

        var table = new DataGridView { Location = new Point(12, 56), Size = new Size(490, 240), Visible = false };
        UiKit.StyleGrid(table);
        table.Columns.Add("label", chart.LabelHeader);
        foreach (var s in chart.Series) table.Columns[table.Columns.Add(s.Name, s.Name)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        for (var i = 0; i < chart.Labels.Length; i++)
            table.Rows.Add(chart.Series.Select(s => (object)(chart.IsMoney ? AppClock.FormatMoney((decimal)s.Values[i]) : s.Values[i].ToString("#,##0"))).Prepend(chart.Labels[i].Replace('\n', ' ')).ToArray());
        var toggle = new LinkLabel { Text = "Show table", AutoSize = true, Location = new Point(432, 10), LinkColor = UiKit.Brand, ActiveLinkColor = UiKit.BrandDark, LinkBehavior = LinkBehavior.HoverUnderline };
        toggle.LinkClicked += (_, _) =>
        {
            table.Visible = !table.Visible;
            picture.Visible = !table.Visible;
            toggle.Text = table.Visible ? "Show graph" : "Show table";
        };
        card.Controls.AddRange([picture, table, toggle]);
        return card;
    }

    private static Panel AgingCard(ReportData data, Point at)
    {
        var card = new Panel { Location = at, Size = new Size(1040, 222), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        card.Controls.Add(new Label { Text = "Unpaid balances by age", Location = new Point(12, 8), AutoSize = true, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
        card.Controls.Add(new Label { Text = "Every open charge, as of today", Location = new Point(12, 28), AutoSize = true, ForeColor = UiKit.Muted });
        var table = new DataGridView { Location = new Point(12, 54), Size = new Size(620, 156) };
        UiKit.StyleGrid(table);
        table.RowTemplate.Height = 24;
        table.Columns.Add("age", "Age");
        foreach (var name in new[] { "Charges", "Amount" }) table.Columns[table.Columns.Add(name, name)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        foreach (var a in data.Aging) table.Rows.Add(a.Bucket, a.Charges.ToString("#,##0"), AppClock.FormatMoney(a.Amount));
        table.Rows[table.Rows.Add("Total", data.Aging.Sum(a => a.Charges).ToString("#,##0"), AppClock.FormatMoney(data.Aging.Sum(a => a.Amount)))].DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        card.Controls.Add(table);
        return card;
    }

    // ---------------------------------------------------------------- period

    private void cboPeriod_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (Loading || _settingPeriod) return;
        ApplyPeriod(UiKit.SelectedCode(cboPeriod));
        RefreshData();
    }

    private void ApplyPeriod(string? code)
    {
        if (code is null or Custom) return;
        var today = AppClock.Today;
        var month = new DateOnly(today.Year, today.Month, 1);
        var (from, to) = code switch
        {
            "month" => (month, today),
            "lastmonth" => (month.AddMonths(-1), month.AddDays(-1)),
            "3m" => (month.AddMonths(-2), today),
            "year" => (new DateOnly(today.Year, 1, 1), today),
            _ => (month.AddMonths(-5), today)
        };
        _settingPeriod = true;
        try
        {
            UiKit.SetDate(dtpFrom, from);
            UiKit.SetDate(dtpTo, to);
        }
        finally { _settingPeriod = false; }
    }

    private void Date_ValueChanged(object? sender, EventArgs e)
    {
        if (Loading || _settingPeriod) return;
        _settingPeriod = true;
        try { UiKit.Select(cboPeriod, Custom); }
        finally { _settingPeriod = false; }
        RefreshData();
    }

    private void btnPdf_Click(object? sender, EventArgs e)
    {
        if (_data is { } d) FileSaver.Save(FindForm(), d.FileName, ".pdf", () => ReportExport.ToPdf(d));
    }

    private void btnExcel_Click(object? sender, EventArgs e)
    {
        if (_data is { } d) FileSaver.Save(FindForm(), d.FileName, ".xlsx", () => ReportExport.ToXlsx(d));
    }
}
