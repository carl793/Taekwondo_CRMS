using NTA.APPLICATION.Models;
using ScottPlot;

namespace NTA.DOCUMENTS;

/// <summary>A drawn graph: the picture, and what each part of it says when pointed at.</summary>
public sealed record ChartImage(byte[] Png, int Width, int Height, IReadOnlyList<ChartHit> Hits);

/// <summary>An area of the picture (pixels) and its tooltip.</summary>
public sealed record ChartHit(float Left, float Top, float Right, float Bottom, string Text)
{
    public bool Contains(float x, float y) => x >= Left && x <= Right && y >= Top && y <= Bottom;
}

/// <summary>
/// Draws the report graphs. Restrained on purpose: thin marks, hairline grid, text in ink, and four
/// series colours from the app's own teal and amber family (checked for colour-blind separation). A
/// colour belongs to what it stands for, so filtering never repaints the others. Every graph also has
/// its data table on screen, in the PDF and in the workbook.
/// </summary>
public static class ChartRenderer
{
    private const string Teal = "#0c8a6c", Amber = "#d98a1f", Blue = "#2a78d6", Plum = "#b8518c";
    private const string Ink = "#152128", Muted = "#627078", Grid = "#e6ebed";
    private const float MaxBarPixels = 24f;

    private static readonly Dictionary<string, string> SeriesColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Membership"] = Teal, ["Walk-in"] = Amber, ["Promotion Test"] = Blue, ["Tournament"] = Plum,
        ["Recovered"] = Teal, ["Flagged"] = Amber, ["Passed"] = Teal, ["Failed"] = Amber
    };

    private static string ColorOf(string series) => SeriesColors.GetValueOrDefault(series, Teal);

    /// <param name="scale">2 for print.</param>
    public static ChartImage Render(ReportChart chart, int width, int height, float scale = 1f)
    {
        var plot = new Plot();
        plot.FigureBackground.Color = Color.FromHex("#ffffff");
        plot.DataBackground.Color = Color.FromHex("#ffffff");
        plot.Axes.Title.Label.Text = "";
        plot.Axes.Right.IsVisible = false;
        plot.Axes.Top.IsVisible = false;
        plot.Axes.Left.FrameLineStyle.Width = 0;
        plot.Axes.Bottom.FrameLineStyle.Color = Color.FromHex("#c5cfd3");
        plot.Grid.XAxisStyle.IsVisible = false;
        plot.Grid.YAxisStyle.IsVisible = false;
        plot.ScaleFactor = scale;

        List<(double Position, string Text)> slots;
        var horizontal = chart.Kind == ReportChartKind.HorizontalBars;
        switch (chart.Kind)
        {
            case ReportChartKind.HorizontalBars: slots = HorizontalBars(plot, chart, height); break;
            case ReportChartKind.Line: slots = Line(plot, chart); break;
            default: slots = Columns(plot, chart, width); break;
        }
        foreach (var axis in new IAxis[] { plot.Axes.Left, plot.Axes.Bottom })
        {
            axis.MajorTickStyle.Length = 0;
            axis.MinorTickStyle.Length = 0;
            axis.TickLabelStyle.ForeColor = Color.FromHex(Muted);
            axis.TickLabelStyle.FontSize = 11;
        }
        plot.Font.Set("Segoe UI");

        if (chart.Series.Count > 1)
        {
            plot.Legend.OutlineWidth = 0;
            plot.Legend.ShadowOffset = new PixelOffset(0, 0);
            plot.Legend.BackgroundColor = Color.FromHex("#ffffff");
            plot.Legend.FontColor = Color.FromHex(Ink);
            plot.Legend.FontSize = 11;
            plot.Legend.Orientation = Orientation.Horizontal;
            plot.Legend.Padding = new PixelPadding(0, 0, 0, 0);
            plot.ShowLegend(Edge.Top);
        }

        var pixelWidth = (int)(width * scale);
        var pixelHeight = (int)(height * scale);
        var png = plot.GetImageBytes(pixelWidth, pixelHeight, ImageFormat.Png);

        // What each slot says when pointed at (the picture's own pixels).
        var hits = new List<ChartHit>();
        var area = plot.LastRender.DataRect;
        for (var i = 0; i < slots.Count; i++)
        {
            var (position, text) = slots[i];
            var center = plot.GetPixel(horizontal ? new Coordinates(0, position) : new Coordinates(position, 0));
            var half = slots.Count < 2
                ? (horizontal ? area.Height : area.Width) / 2
                : Math.Abs(horizontal
                    ? plot.GetPixel(new Coordinates(0, slots[1].Position)).Y - plot.GetPixel(new Coordinates(0, slots[0].Position)).Y
                    : plot.GetPixel(new Coordinates(slots[1].Position, 0)).X - plot.GetPixel(new Coordinates(slots[0].Position, 0)).X) / 2;
            hits.Add(horizontal
                ? new ChartHit(0, center.Y - half, pixelWidth, center.Y + half, text)
                : new ChartHit(center.X - half, 0, center.X + half, pixelHeight, text));
        }
        return new ChartImage(png, pixelWidth, pixelHeight, hits);
    }

    // ------------------------------------------------------------------ forms

    private static List<(double, string)> Columns(Plot plot, ReportChart chart, int width)
    {
        var n = chart.Labels.Length;
        var stacked = chart.Kind == ReportChartKind.StackedColumns;
        var slotPixels = Math.Max(1f, (width - 90f) / n);
        var perSlot = stacked ? 1 : chart.Series.Count;
        var barSize = Math.Min(0.72 / perSlot, MaxBarPixels / slotPixels);
        var max = stacked
            ? Enumerable.Range(0, n).Max(i => chart.Series.Sum(s => s.Values[i]))
            : chart.Series.Max(s => s.Values.Max());
        // A 2-pixel gap of background between touching marks.
        var gap = max * 0.008;
        for (var s = 0; s < chart.Series.Count; s++)
        {
            var series = chart.Series[s];
            var bars = new List<Bar>();
            for (var i = 0; i < n; i++)
            {
                if (series.Values[i] <= 0) continue;
                var from = stacked ? chart.Series.Take(s).Sum(x => x.Values[i]) : 0;
                var position = stacked ? i : i + (s - (chart.Series.Count - 1) / 2.0) * (barSize + 2 / slotPixels);
                bars.Add(new Bar
                {
                    Position = position,
                    ValueBase = stacked && from > 0 ? from + gap : from,
                    Value = from + series.Values[i],
                    Size = barSize,
                    FillColor = Color.FromHex(ColorOf(series.Name)),
                    LineWidth = 0
                });
            }
            var plotted = plot.Add.Bars(bars);
            plotted.LegendText = series.Name;
            if (!stacked)
                foreach (var bar in bars) Label(plot, bar.Position, bar.Value, Short(bar.Value, chart.IsMoney), Alignment.LowerCenter, 0, -3);
        }
        if (stacked)
            for (var i = 0; i < n; i++)
            {
                var total = chart.Series.Sum(x => x.Values[i]);
                if (total > 0 && (n <= 8 || total == max)) Label(plot, i, total, Short(total, chart.IsMoney), Alignment.LowerCenter, 0, -3);
            }
        plot.Axes.SetLimits(-0.6, n - 0.4, 0, NiceTop(max) * 1.14);   // room for the label on the tallest column
        ValueAxis(plot, NiceTop(max), chart.IsMoney);
        LabelAxis(plot, chart.Labels, slotPixels);
        return Enumerable.Range(0, n).Select(i => ((double)i, Tip(chart, i))).ToList();
    }

    private static List<(double, string)> Line(Plot plot, ReportChart chart)
    {
        var values = chart.Series[0].Values;
        var xs = Enumerable.Range(0, values.Length).Select(i => (double)i).ToArray();
        var line = plot.Add.Scatter(xs, values);
        line.Color = Color.FromHex(Teal);
        line.LineWidth = 2;
        line.MarkerSize = values.Length <= 16 ? 7 : 0;
        line.FillY = true;
        line.FillYColor = Color.FromHex(Teal).WithAlpha(.1);
        var max = values.Max();
        var peak = Array.IndexOf(values, max);
        Label(plot, peak, max, Short(max, false), Alignment.LowerCenter, 0, -6);
        // The latest value sits beside its point, clear of the line.
        if (values.Length - 1 != peak) Label(plot, values.Length - 1, values[^1], Short(values[^1], false), Alignment.MiddleLeft, 6, 0);
        plot.Axes.SetLimits(-0.5, Math.Max(0.5, values.Length - 1 + Math.Max(0.5, values.Length * 0.06)), 0, NiceTop(max) * 1.14);
        ValueAxis(plot, NiceTop(max), false);
        LabelAxis(plot, chart.Labels, 640f / Math.Max(1, values.Length));
        return Enumerable.Range(0, values.Length).Select(i => ((double)i, Tip(chart, i))).ToList();
    }

    private static List<(double, string)> HorizontalBars(Plot plot, ReportChart chart, int height)
    {
        var n = chart.Labels.Length;
        var values = chart.Series[0].Values;
        var slotPixels = Math.Max(1f, (height - 30f) / n);
        var size = Math.Min(0.6, MaxBarPixels / slotPixels);
        var bars = Enumerable.Range(0, n).Select(i => new Bar
        {
            Position = n - 1 - i, Value = values[i], Size = size, FillColor = Color.FromHex(Teal), LineWidth = 0
        }).ToList();
        var plotted = plot.Add.Bars(bars);
        plotted.Horizontal = true;
        var max = Math.Max(1, values.Max());
        for (var i = 0; i < n; i++) Label(plot, values[i], n - 1 - i, values[i].ToString("#,##0"), Alignment.MiddleLeft, 5, 0);
        plot.Axes.SetLimits(0, max * 1.14, -0.6, n - 0.4);
        // Every bar carries its value, so the value axis would only repeat them.
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.EmptyTickGenerator();
        plot.Axes.Bottom.FrameLineStyle.Width = 0;
        plot.Axes.Left.FrameLineStyle.Width = 1;
        plot.Axes.Left.FrameLineStyle.Color = Color.FromHex("#c5cfd3");
        plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
            Enumerable.Range(0, n).Select(i => new Tick(n - 1 - i, chart.Labels[i])).ToArray());
        return Enumerable.Range(0, n).Select(i => ((double)(n - 1 - i), Tip(chart, i))).ToList();
    }

    // ------------------------------------------------------------------ parts

    private static void Label(Plot plot, double x, double y, string text, Alignment alignment, float dx, float dy)
    {
        var label = plot.Add.Text(text, x, y);
        label.LabelFontColor = Color.FromHex(Ink);
        label.LabelFontSize = 11;
        label.LabelAlignment = alignment;
        label.OffsetX = dx;
        label.OffsetY = dy;
    }

    private static void ValueAxis(Plot plot, double top, bool money)
    {
        var ticks = Enumerable.Range(0, 5).Select(i => top * i / 4).Select(v => new Tick(v, Short(v, money))).ToArray();
        plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks);
        plot.Grid.YAxisStyle.IsVisible = true;
        plot.Grid.YAxisStyle.MajorLineStyle.Color = Color.FromHex(Grid);
        plot.Grid.YAxisStyle.MajorLineStyle.Width = 1;
        plot.Grid.YAxisStyle.MinorLineStyle.Width = 0;
    }

    /// <summary>Labels that would collide are thinned out (the table and the tooltip still have them all).</summary>
    private static void LabelAxis(Plot plot, string[] labels, float slotPixels)
    {
        var longest = labels.SelectMany(l => l.Split('\n')).DefaultIfEmpty("").Max(l => l.Length);
        var step = Math.Max(1, (int)Math.Ceiling(longest * 6.2f / Math.Max(1f, slotPixels)));
        var ticks = Enumerable.Range(0, labels.Length).Where(i => i % step == 0).Select(i => new Tick(i, labels[i])).ToArray();
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks);
    }

    /// <summary>The next round number at or above the highest value that divides evenly into four.</summary>
    private static double NiceTop(double max)
    {
        if (max <= 4) return 4;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(max)));
        foreach (var m in new[] { 1.0, 1.2, 1.6, 2, 2.4, 3.2, 4, 6, 8, 10 })
        {
            var top = m * magnitude;
            if (top >= max && Math.Abs(top / 4 - Math.Round(top / 4)) < 1e-9) return top;
        }
        return Math.Ceiling(max / 4) * 4;
    }

    private static string Short(double value, bool money)
    {
        var sign = money ? "₱" : "";
        return value >= 10_000 ? $"{sign}{value / 1000:0.#}K" : $"{sign}{value:#,##0}";
    }

    private static string Tip(ReportChart chart, int i)
    {
        var label = chart.Labels[i].Replace('\n', ' ');
        string Value(double v) => chart.IsMoney ? $"₱{v:#,##0.00}" : v.ToString("#,##0");
        return chart.Series.Count == 1
            ? $"{label}: {Value(chart.Series[0].Values[i])}"
            : label + string.Concat(chart.Series.Select(s => $"\n{s.Name}: {Value(s.Values[i])}"))
              + (chart.Kind == ReportChartKind.StackedColumns ? $"\nTotal: {Value(chart.Series.Sum(s => s.Values[i]))}" : "");
    }
}
