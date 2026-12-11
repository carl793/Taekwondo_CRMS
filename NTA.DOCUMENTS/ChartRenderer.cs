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
/// How a graph is drawn. <see cref="Print"/> is the reports' own look (the PDF and the workbook); the
/// app draws its graphs in the version 3 palette with <see cref="App"/>.
/// </summary>
public sealed class ChartStyle
{
    /// <summary>The page behind the graph; null leaves it transparent (the app's card shows through).</summary>
    public string? Background { get; init; } = "#ffffff";
    public string Ink { get; init; } = "#152128";
    public string Muted { get; init; } = "#627078";
    public string Grid { get; init; } = "#e6ebed";
    public double GridAlpha { get; init; } = 1;
    public string Axis { get; init; } = "#c5cfd3";
    /// <summary>A series with no colour of its own.</summary>
    public string Default { get; init; } = "#0c8a6c";
    public Dictionary<string, string> Series { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The legend under the graph instead of above it.</summary>
    public bool LegendBelow { get; init; }
    /// <summary>Numbers printed on a filled mark (the funnel's bars): white on the day colours, dark on the app's night colours.</summary>
    public string OnMark { get; init; } = "#FFFFFF";

    /// <summary>The reports' look: teal and amber family, checked for colour-blind separation.</summary>
    public static ChartStyle Print { get; } = new()
    {
        Series = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Membership"] = "#0c8a6c", ["Walk-in"] = "#d98a1f", ["Promotion Test"] = "#2a78d6", ["Tournament"] = "#b8518c",
            ["Recovered"] = "#0c8a6c", ["Flagged"] = "#d98a1f", ["Passed"] = "#0c8a6c", ["Failed"] = "#d98a1f",
            ["Active"] = "#0c8a6c", ["Expires within 7 days"] = "#d98a1f", ["Expired"] = "#2a78d6", ["Suspended"] = "#b8518c"
        }
    };

    /// <summary>
    /// The app's look (version 3): sage for money and leads, ink for attendance and membership, and
    /// ink with light sand for the pairs; transparent, so the card's face shows through.
    /// </summary>
    public static ChartStyle App { get; } = new()
    {
        Background = null,
        Ink = "#2E3A2F",
        Muted = "#535E4E",
        Grid = "#2E3A2F",
        GridAlpha = 0.12,
        Axis = "#C7B9A1",
        Default = "#6B7F5B",
        LegendBelow = true,
        Series = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Collected"] = "#6B7F5B", ["Leads"] = "#6B7F5B", ["Let-ins"] = "#2E3A2F", ["Athletes"] = "#2E3A2F",
            // Two lines need two clear colours (sand on the cream card was too faint for a line).
            ["Flagged"] = "#B8573A", ["Recovered"] = "#4F6B3F", ["Passed"] = "#2E3A2F", ["Failed"] = "#C2B39A",
            ["Membership"] = "#6B7F5B", ["Walk-in"] = "#C2B39A", ["Promotion Test"] = "#2E3A2F", ["Tournament"] = "#8A7B63",
            ["Active"] = "#6B7F5B", ["Expires within 7 days"] = "#C96F4F", ["Expired"] = "#C2B39A", ["Suspended"] = "#2E3A2F"
        }
    };

    public string ColorOf(string series) => Series.GetValueOrDefault(series, Default);
}

/// <summary>
/// Draws the report graphs. Restrained on purpose: thin marks, hairline grid, text in ink, and a few
/// series colours (see <see cref="ChartStyle"/>). A colour belongs to what it stands for, so filtering
/// never repaints the others. Every graph also has its data table on screen, in the PDF and in the workbook.
/// </summary>
public static class ChartRenderer
{
    private const float MaxBarPixels = 24f;

    /// <param name="scale">2 for print.</param>
    /// <param name="style">How it is drawn; the reports' own look when left out.</param>
    public static ChartImage Render(ReportChart chart, int width, int height, float scale = 1f, ChartStyle? style = null)
    {
        style ??= ChartStyle.Print;
        if (chart.Kind is ReportChartKind.Heatmap or ReportChartKind.Donut or ReportChartKind.Funnel or ReportChartKind.Dots)
            return Canvas(chart, width, height, scale, style);
        var plot = new Plot();
        var background = style.Background is { } page ? Color.FromHex(page) : Colors.Transparent;
        plot.FigureBackground.Color = background;
        plot.DataBackground.Color = background;
        plot.Axes.Title.Label.Text = "";
        plot.Axes.Right.IsVisible = false;
        plot.Axes.Top.IsVisible = false;
        plot.Axes.Left.FrameLineStyle.Width = 0;
        plot.Axes.Bottom.FrameLineStyle.Color = Color.FromHex(style.Axis);
        plot.Grid.XAxisStyle.IsVisible = false;
        plot.Grid.YAxisStyle.IsVisible = false;
        plot.ScaleFactor = scale;

        List<(double Position, string Text)> slots;
        var horizontal = chart.Kind == ReportChartKind.HorizontalBars;
        switch (chart.Kind)
        {
            case ReportChartKind.HorizontalBars: slots = HorizontalBars(plot, chart, height, style); break;
            case ReportChartKind.Line: slots = Line(plot, chart, width, style); break;
            default: slots = Columns(plot, chart, width, style); break;
        }
        foreach (var axis in new IAxis[] { plot.Axes.Left, plot.Axes.Bottom })
        {
            axis.MajorTickStyle.Length = 0;
            axis.MinorTickStyle.Length = 0;
            axis.TickLabelStyle.ForeColor = Color.FromHex(style.Muted);
            axis.TickLabelStyle.FontSize = 11;
        }
        plot.Font.Set("Segoe UI");

        if (chart.Series.Count > 1)
        {
            plot.Legend.OutlineWidth = 0;
            plot.Legend.ShadowOffset = new PixelOffset(0, 0);
            plot.Legend.BackgroundColor = background;
            plot.Legend.FontColor = Color.FromHex(style.Ink);
            plot.Legend.FontSize = 11;
            plot.Legend.Orientation = Orientation.Horizontal;
            plot.Legend.Padding = new PixelPadding(0, 0, 0, 0);
            // A transparent legend would show its shadow as a grey box (the print's white legend covers it).
            if (style.Background is null) plot.Legend.ShadowColor = Colors.Transparent;
            plot.ShowLegend(style.LegendBelow ? Edge.Bottom : Edge.Top);
        }
        else if (style != ChartStyle.Print) plot.HideLegend();   // the printed reports keep their look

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

    private static List<(double, string)> Columns(Plot plot, ReportChart chart, int width, ChartStyle style)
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
                    FillColor = Color.FromHex(style.ColorOf(series.Name)),
                    LineWidth = 0
                });
            }
            var plotted = plot.Add.Bars(bars);
            plotted.LegendText = series.Name;
            if (!stacked)
                foreach (var bar in bars) Label(plot, bar.Position, bar.Value, Short(bar.Value, chart.IsMoney), Alignment.LowerCenter, 0, -3, style);
        }
        if (stacked)
            for (var i = 0; i < n; i++)
            {
                var total = chart.Series.Sum(x => x.Values[i]);
                if (total > 0 && (n <= 8 || total == max)) Label(plot, i, total, Short(total, chart.IsMoney), Alignment.LowerCenter, 0, -3, style);
            }
        plot.Axes.SetLimits(-0.6, n - 0.4, 0, NiceTop(max) * 1.14);   // room for the label on the tallest column
        ValueAxis(plot, NiceTop(max), chart.IsMoney, style);
        LabelAxis(plot, chart.Labels, slotPixels);
        return Enumerable.Range(0, n).Select(i => ((double)i, Tip(chart, i))).ToList();
    }

    private static List<(double, string)> Line(Plot plot, ReportChart chart, int width, ChartStyle style)
    {
        var values = chart.Series[0].Values;
        var xs = Enumerable.Range(0, values.Length).Select(i => (double)i).ToArray();
        var single = chart.Series.Count == 1;
        foreach (var series in chart.Series)
        {
            var line = plot.Add.Scatter(xs, series.Values);
            var color = Color.FromHex(style.ColorOf(series.Name));
            line.Color = color;
            line.LineWidth = single ? 2 : 2.5f;
            line.MarkerSize = values.Length <= 16 ? 7 : 0;
            line.LegendText = series.Name;
            if (single)
            {
                line.FillY = true;
                line.FillYColor = color.WithAlpha(style == ChartStyle.Print ? .1 : .08);
            }
            // The latest value sits beside its point, clear of the line (two lines: the key and the tooltip say it).
            if (single) Label(plot, values.Length - 1, series.Values[^1], Short(series.Values[^1], false), Alignment.MiddleLeft, 6, 0, style);
        }
        var max = chart.Series.Max(s => s.Values.Max());
        var peak = Array.IndexOf(values, values.Max());
        if (single && values.Length - 1 != peak) Label(plot, peak, values[peak], Short(values[peak], false), Alignment.LowerCenter, 0, -6, style);
        plot.Axes.SetLimits(-0.5, Math.Max(0.5, values.Length - 1 + Math.Max(0.5, values.Length * 0.06)), 0, NiceTop(max) * 1.14);
        ValueAxis(plot, NiceTop(max), false, style);
        // The printed graph thins its dates for its own 640 pixels, as before; the app's for the card it is drawn in.
        var across = style == ChartStyle.Print ? 640f : Math.Max(1f, width - 50f);
        LabelAxis(plot, chart.Labels, across / Math.Max(1, values.Length));
        return Enumerable.Range(0, values.Length).Select(i => ((double)i, Tip(chart, i))).ToList();
    }

    private static List<(double, string)> HorizontalBars(Plot plot, ReportChart chart, int height, ChartStyle style)
    {
        var n = chart.Labels.Length;
        var values = chart.Series[0].Values;
        var slotPixels = Math.Max(1f, (height - 30f) / n);
        var size = Math.Min(0.6, MaxBarPixels / slotPixels);
        var bars = Enumerable.Range(0, n).Select(i => new Bar
        {
            Position = n - 1 - i, Value = values[i], Size = size, FillColor = Color.FromHex(style.ColorOf(chart.Series[0].Name)), LineWidth = 0
        }).ToList();
        var plotted = plot.Add.Bars(bars);
        plotted.Horizontal = true;
        var max = Math.Max(1, values.Max());
        for (var i = 0; i < n; i++) Label(plot, values[i], n - 1 - i, values[i].ToString("#,##0"), Alignment.MiddleLeft, 5, 0, style);
        plot.Axes.SetLimits(0, max * 1.14, -0.6, n - 0.4);
        // Every bar carries its value, so the value axis would only repeat them.
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.EmptyTickGenerator();
        plot.Axes.Bottom.FrameLineStyle.Width = 0;
        plot.Axes.Left.FrameLineStyle.Width = 1;
        plot.Axes.Left.FrameLineStyle.Color = Color.FromHex(style.Axis);
        plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
            Enumerable.Range(0, n).Select(i => new Tick(n - 1 - i, chart.Labels[i])).ToArray());
        return Enumerable.Range(0, n).Select(i => ((double)(n - 1 - i), Tip(chart, i))).ToList();
    }

    // ------------------------------------------------------------------ parts

    private static void Label(Plot plot, double x, double y, string text, Alignment alignment, float dx, float dy, ChartStyle style)
    {
        var label = plot.Add.Text(text, x, y);
        label.LabelFontColor = Color.FromHex(style.Ink);
        label.LabelFontSize = 11;
        label.LabelAlignment = alignment;
        label.OffsetX = dx;
        label.OffsetY = dy;
    }

    private static void ValueAxis(Plot plot, double top, bool money, ChartStyle style)
    {
        var ticks = Enumerable.Range(0, 5).Select(i => top * i / 4).Select(v => new Tick(v, Short(v, money))).ToArray();
        plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks);
        plot.Grid.YAxisStyle.IsVisible = true;
        plot.Grid.YAxisStyle.MajorLineStyle.Color = Color.FromHex(style.Grid).WithAlpha(style.GridAlpha);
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
        var shown = chart.Series.Where(s => !double.IsNaN(s.Values[i])).ToList();   // a heat map's days outside the period
        if (chart.Kind == ReportChartKind.Heatmap)
            return $"Week of {label}\n" + string.Join("  ·  ", shown.Select(s => $"{s.Name} {Value(s.Values[i])}")) + $"\nTotal: {Value(shown.Sum(s => s.Values[i]))}";
        return chart.Series.Count == 1
            ? $"{label}: {Value(chart.Series[0].Values[i])}"
            : label + string.Concat(shown.Select(s => $"\n{s.Name}: {Value(s.Values[i])}"))
              + (chart.Kind == ReportChartKind.StackedColumns ? $"\nTotal: {Value(shown.Sum(s => s.Values[i]))}" : "");
    }

    // ------------------------------------------------------------------ drawn forms (2026-12-02)
    // Heat map, donut, funnel and dots are drawn on a plain canvas whose units are the picture's own pixels
    // (y upwards), so spacing, labels and hover areas are exact at any size, on screen and in the PDF.

    private sealed record Area(double X1, double Y1, double X2, double Y2, string Text);

    private static ChartImage Canvas(ReportChart chart, int width, int height, float scale, ChartStyle style)
    {
        var plot = new Plot();
        var background = style.Background is { } page ? Color.FromHex(page) : Colors.Transparent;
        plot.FigureBackground.Color = background;
        plot.DataBackground.Color = background;
        plot.Layout.Frameless();
        plot.Axes.SetLimits(0, width, 0, height);
        plot.HideGrid();
        plot.HideLegend();
        plot.ScaleFactor = scale;
        plot.Font.Set("Segoe UI");
        var areas = chart.Kind switch
        {
            ReportChartKind.Heatmap => Heatmap(plot, chart, width, height, style),
            ReportChartKind.Donut => Donut(plot, chart, width, height, style),
            ReportChartKind.Funnel => Funnel(plot, chart, width, height, style),
            _ => Dots(plot, chart, width, height, style)
        };
        var (pw, ph) = ((int)(width * scale), (int)(height * scale));
        var png = plot.GetImageBytes(pw, ph, ImageFormat.Png);
        var hits = areas.Select(a => new ChartHit((float)(a.X1 * scale), (float)((height - a.Y2) * scale), (float)(a.X2 * scale), (float)((height - a.Y1) * scale), a.Text)).ToList();
        return new ChartImage(png, pw, ph, hits);
    }

    private static void Text(Plot plot, string text, double x, double y, Alignment alignment, string hex, float size = 11, bool bold = false)
    {
        var label = plot.Add.Text(text, x, y);
        label.LabelFontColor = Color.FromHex(hex);
        label.LabelFontSize = size;
        label.LabelAlignment = alignment;
        label.LabelBold = bold;
    }

    private static void Box(Plot plot, double x1, double y1, double x2, double y2, Color color)
    {
        var box = plot.Add.Rectangle(x1, x2, y1, y2);
        box.FillColor = color;
        box.LineWidth = 0;
    }

    /// <summary>Weeks across, weekdays down; darker = more athletes let in. One hue, light to dark.</summary>
    private static List<Area> Heatmap(Plot plot, ReportChart chart, int width, int height, ChartStyle style)
    {
        var weeks = chart.Labels.Length;
        double left = 34, right = 8, top = 6, bottom = 34;
        var cellH = Math.Min(26, (height - top - bottom) / 7);
        var cellW = Math.Min(cellH * 2.4, (width - left - right) / Math.Max(1, weeks));
        var gap = Math.Max(1, Math.Min(cellW, cellH) * 0.14);
        var max = chart.Series.SelectMany(s => s.Values).Where(v => !double.IsNaN(v)).DefaultIfEmpty(0).Max();
        var hue = Color.FromHex(style.Default);
        // A day with nobody: a faint cell (on the app's card a touch of ink; on the white print page the grid grey).
        var empty = style.Background is null ? Color.FromHex(style.Grid).WithAlpha(0.08) : Color.FromHex(style.Grid);
        Color Shade(double v) => v <= 0 ? empty : hue.WithAlpha(0.18 + 0.82 * Math.Sqrt(v / Math.Max(1, max)));
        double RowTop(int day) => height - top - day * cellH;
        for (var day = 0; day < 7 && day < chart.Series.Count; day++)
        {
            if (cellH >= 13 || day % 2 == 0)
                Text(plot, chart.Series[day].Name, left - 6, RowTop(day) - cellH / 2, Alignment.MiddleRight, style.Muted, 10);
            for (var w = 0; w < weeks; w++)
            {
                var v = chart.Series[day].Values[w];
                if (double.IsNaN(v)) continue;
                var x = left + w * cellW;
                Box(plot, x + gap / 2, RowTop(day) - cellH + gap / 2, x + cellW - gap / 2, RowTop(day) - gap / 2, Shade(v));
            }
        }
        // A month name under the first week that starts in it (clear of the key in the corner).
        var keyY = 4.0;
        var keyX = width - right - 5 * 12 - 34;
        string? lastMonth = null;
        var lastX = double.MinValue;
        var monthsY = RowTop(6) - cellH - 3;
        for (var w = 0; w < weeks; w++)
        {
            var month = chart.Labels[w].Split(' ')[0];
            var x = left + w * cellW;
            if (month == lastMonth) continue;
            lastMonth = month;
            if (x - lastX < 30) continue;
            Text(plot, month, x + gap / 2, monthsY, Alignment.UpperLeft, style.Muted, 10);
            lastX = x;
        }
        Text(plot, "Fewer", keyX - 4, keyY + 5, Alignment.MiddleRight, style.Muted, 10);
        for (var k = 0; k < 5; k++) Box(plot, keyX + k * 12, keyY, keyX + k * 12 + 10, keyY + 10, k == 0 ? empty : hue.WithAlpha(0.18 + 0.82 * Math.Sqrt(k / 4.0)));
        Text(plot, "More", keyX + 5 * 12 + 2, keyY + 5, Alignment.MiddleLeft, style.Muted, 10);
        return Enumerable.Range(0, weeks).Select(w => new Area(left + w * cellW, RowTop(6) - cellH, left + (w + 1) * cellW, RowTop(0), Tip(chart, w))).ToList();
    }

    /// <summary>Parts of a whole: a ring with the total in its middle, and a key with each part's count and share.</summary>
    private static List<Area> Donut(Plot plot, ReportChart chart, int width, int height, ChartStyle style)
    {
        var values = chart.Series[0].Values;
        var total = values.Sum();
        // The key needs room for its longest label and value (about 6.2 and 7 pixels a character at 11 px); the ring takes the rest.
        var keyNeed = 16 + chart.Labels.Max(l => l.Length) * 6.2 + 10 + values.Max(v => (total == 0 ? "0" : $"{v:#,##0} · {v / total:0%}").Length) * 7;
        var r = Math.Max(20, Math.Min(Math.Min(height - 16, width * 0.46), width - keyNeed - 30) / 2);
        double cx = r + 10, cy = height / 2.0, inner = r * 0.6;
        var parts = values.Count(v => v > 0);
        var gapDegrees = parts > 1 ? 1.6 : 0;
        var start = 90.0;   // from the top, clockwise
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] <= 0) continue;
            var sweep = 360 * values[i] / total;
            var from = start - gapDegrees / 2;
            var to = start - sweep + gapDegrees / 2;
            var points = new List<Coordinates>();
            for (var a = from; a >= to; a -= 1.5) points.Add(new Coordinates(cx + r * Math.Cos(a * Math.PI / 180), cy + r * Math.Sin(a * Math.PI / 180)));
            points.Add(new Coordinates(cx + r * Math.Cos(to * Math.PI / 180), cy + r * Math.Sin(to * Math.PI / 180)));
            for (var a = to; a <= from; a += 1.5) points.Add(new Coordinates(cx + inner * Math.Cos(a * Math.PI / 180), cy + inner * Math.Sin(a * Math.PI / 180)));
            points.Add(new Coordinates(cx + inner * Math.Cos(from * Math.PI / 180), cy + inner * Math.Sin(from * Math.PI / 180)));
            var slice = plot.Add.Polygon(points.ToArray());
            slice.FillColor = Color.FromHex(style.ColorOf(chart.Labels[i]));
            slice.LineWidth = 0;
            start -= sweep;
        }
        Text(plot, total.ToString("#,##0"), cx, cy + 2, Alignment.LowerCenter, style.Ink, 18, bold: true);
        Text(plot, chart.Series[0].Name.ToLowerInvariant(), cx, cy - 2, Alignment.UpperCenter, style.Muted, 10);
        // The key: one row per part, with its count and share.
        var keyLeft = cx + r + 16;
        var rowH = Math.Min(24, (height - 12) / Math.Max(1, values.Length));
        var keyTop = cy + rowH * values.Length / 2.0;
        var areas = new List<Area>();
        for (var i = 0; i < values.Length; i++)
        {
            var y = keyTop - rowH * (i + 0.5);
            Box(plot, keyLeft, y - 5, keyLeft + 10, y + 5, Color.FromHex(style.ColorOf(chart.Labels[i])));
            Text(plot, chart.Labels[i], keyLeft + 16, y, Alignment.MiddleLeft, style.Ink, 11);
            Text(plot, total == 0 ? "0" : $"{values[i]:#,##0} · {values[i] / total:0%}", width - 6, y, Alignment.MiddleRight, style.Muted, 11, bold: true);
            areas.Add(new Area(keyLeft - 4, y - rowH / 2, width, y + rowH / 2, Tip(chart, i)));
        }
        return areas;
    }

    /// <summary>Stages narrowing from the first: each bar centred, joined to the next, with its share of the first stage.</summary>
    private static List<Area> Funnel(Plot plot, ReportChart chart, int width, int height, ChartStyle style)
    {
        var values = chart.Series[0].Values;
        var n = values.Length;
        double left = 92, right = 44, top = 6, bottom = 4;
        var rowH = (height - top - bottom) / n;
        var barH = Math.Min(30, rowH * 0.64);
        var span = width - left - right;
        var cx = left + span / 2;
        var max = Math.Max(1, values[0] > 0 ? values[0] : values.Max());
        var color = Color.FromHex(style.ColorOf(chart.Series[0].Name));
        double Half(int i) => Math.Max(3, span / 2 * values[i] / max);
        double Mid(int i) => height - top - rowH * (i + 0.5);
        var areas = new List<Area>();
        for (var i = 0; i < n; i++)
        {
            var y = Mid(i);
            if (i + 1 < n)
            {
                // The narrowing between this stage and the next, lightly tinted.
                var join = plot.Add.Polygon(new[]
                {
                    new Coordinates(cx - Half(i), y - barH / 2), new Coordinates(cx + Half(i), y - barH / 2),
                    new Coordinates(cx + Half(i + 1), Mid(i + 1) + barH / 2), new Coordinates(cx - Half(i + 1), Mid(i + 1) + barH / 2)
                });
                join.FillColor = color.WithAlpha(0.16);
                join.LineWidth = 0;
            }
            Box(plot, cx - Half(i), y - barH / 2, cx + Half(i), y + barH / 2, color);
            Text(plot, chart.Labels[i], left - 8, y, Alignment.MiddleRight, style.Ink, 11);
            var inside = Half(i) * 2 > 34;
            Text(plot, values[i].ToString("#,##0"), inside ? cx : cx + Half(i) + 4, y, inside ? Alignment.MiddleCenter : Alignment.MiddleLeft, inside ? style.OnMark : style.Ink, 11, bold: true);
            if (i > 0) Text(plot, values[0] == 0 ? "—" : $"{values[i] / values[0]:0%}", width - 4, y, Alignment.MiddleRight, style.Muted, 11, bold: true);
            areas.Add(new Area(0, y - rowH / 2, width, y + rowH / 2, i == 0 || values[0] == 0 ? Tip(chart, i) : $"{Tip(chart, i)} ({values[i] / values[0]:0%} of {chart.Labels[0].ToLowerInvariant()})"));
        }
        return areas;
    }

    /// <summary>One dot per athlete: a row per test, passed dots first, then failed ones.</summary>
    private static List<Area> Dots(Plot plot, ReportChart chart, int width, int height, ChartStyle style)
    {
        var n = chart.Labels.Length;
        double left = 126, right = 54, top = 4, bottom = 22;
        var rowH = (height - top - bottom) / Math.Max(1, n);
        var span = width - left - right;
        var most = Enumerable.Range(0, n).Max(i => chart.Series.Sum(s => s.Values[i]));
        var size = Math.Max(3, Math.Min(Math.Min(rowH * 0.62, 15), span / Math.Max(1, most) / 1.3));
        var step = size * 1.3;
        var areas = new List<Area>();
        for (var i = 0; i < n; i++)
        {
            var y = height - top - rowH * (i + 0.5);
            var lines = chart.Labels[i].Split('\n');
            Text(plot, lines[0], left - 10, lines.Length > 1 ? y + 1 : y, lines.Length > 1 ? Alignment.LowerRight : Alignment.MiddleRight, style.Ink, 11);
            if (lines.Length > 1) Text(plot, lines[1], left - 10, y - 1, Alignment.UpperRight, style.Muted, 10);
            var x = left + size / 2;
            foreach (var series in chart.Series)
            {
                var color = Color.FromHex(style.ColorOf(series.Name));
                for (var k = 0; k < (int)series.Values[i]; k++, x += step) plot.Add.Marker(x, y, MarkerShape.FilledCircle, (float)size, color);
            }
            var taken = chart.Series.Sum(s => s.Values[i]);
            Text(plot, taken == 0 ? "—" : $"{chart.Series[0].Values[i]:0} of {taken:0}", width - 4, y, Alignment.MiddleRight, style.Muted, 11, bold: true);
            areas.Add(new Area(0, y - rowH / 2, width, y + rowH / 2, Tip(chart, i)));
        }
        // Key under the rows.
        var kx = left;
        foreach (var series in chart.Series)
        {
            plot.Add.Marker(kx + 5, 9, MarkerShape.FilledCircle, 9, Color.FromHex(style.ColorOf(series.Name)));
            Text(plot, series.Name, kx + 13, 9, Alignment.MiddleLeft, style.Muted, 10);
            kx += 13 + series.Name.Length * 6.5 + 16;
        }
        return areas;
    }
}
