using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI;

/// <summary>
/// A version 3 KPI strip: numbers side by side in one card, each with its label and a short note under
/// it (a count, a "before" comparison), and its explanation when you point at it. The card and its
/// FlowLayoutPanel come from the designer; the numbers are made here, each one's label first in its
/// Controls (screens and the UI probe read it there).
/// </summary>
internal static class KpiStrip
{
    /// <param name="Key">The figure's full name (what a click opens).</param>
    public sealed record Kpi(string Title, string Value, string Note, string Tip, string Key = "");

    private const string MarkerName = "kpiMarker";

    /// <summary>
    /// Replaces the strip's numbers with <paramref name="items"/>. With <paramref name="open"/>, each number can be
    /// clicked to show its breakdown (Angga, 2026-12-02: "make each of the KPI cards expandable").
    /// </summary>
    public static void Fill(FlowLayoutPanel strip, ToolTip tips, IEnumerable<Kpi> items, Action<string>? open = null)
    {
        strip.SuspendLayout();
        foreach (var old in strip.Controls.Cast<Control>().ToList()) old.Dispose();
        foreach (var kpi in items) strip.Controls.Add(Item(strip, tips, kpi, open));
        Even(strip);
        strip.ResumeLayout();
    }

    /// <summary>Marks the number whose breakdown is open (a sage line under it); null clears the mark.</summary>
    public static void Mark(FlowLayoutPanel strip, string? key)
    {
        foreach (Control item in strip.Controls)
            if (item.Controls[MarkerName] is { } marker) marker.Visible = key is not null && Equals(item.Tag, key);
    }

    private static Control Item(FlowLayoutPanel strip, ToolTip tips, Kpi kpi, Action<string>? open)
    {
        int Px(float v) => Skin.Px(strip, v);
        var width = Px(150);
        var item = new Panel { Size = new Size(width, Px(70)), Margin = Padding.Empty };
        var value = new Label
        {
            Text = kpi.Value, AutoSize = false, UseMnemonic = false, AutoEllipsis = true,
            Location = new Point(0, 0), Size = new Size(width, Px(32)), TextAlign = ContentAlignment.BottomLeft,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = UiKit.Ink,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var title = new Label
        {
            Text = kpi.Title, AutoSize = false, UseMnemonic = false, AutoEllipsis = true,
            Location = new Point(0, Px(34)), Size = new Size(width, Px(17)), ForeColor = UiKit.Muted,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var note = new Label
        {
            Text = kpi.Note, AutoSize = false, UseMnemonic = false, AutoEllipsis = true,
            Location = new Point(0, Px(52)), Size = new Size(width, Px(17)), ForeColor = UiKit.Muted,
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        if (Skin.On)
        {
            Skin.SetRole(value, Role.Title);
            title.Font = SkinFonts.Records(8.4f);
            note.Font = SkinFonts.Records(7.9f, bold: true);
        }
        item.Controls.AddRange([title, value, note]);
        var tip = kpi.Tip;
        if (open is not null)
        {
            item.Tag = kpi.Key;
            var marker = new Label
            {
                Name = MarkerName, AutoSize = false, Visible = false, Location = new Point(0, Px(70) - Px(3)), Size = new Size(Px(36), Px(3)),
                BackColor = Skin.On ? Look.Current.Sage : UiKit.Brand
            };
            Skin.SetRole(marker, Role.Skip);   // a plain coloured line, not a skinned label
            item.Controls.Add(marker);
            tip += $"{Environment.NewLine}{Environment.NewLine}Click for what it is made of.";
            item.Cursor = Cursors.Hand;
            foreach (Control child in item.Controls)
            {
                child.Cursor = Cursors.Hand;
                child.Click += (_, _) => open(kpi.Key);
            }
            item.Click += (_, _) => open(kpi.Key);
        }
        tips.SetToolTip(item, tip);
        foreach (Control child in item.Controls) tips.SetToolTip(child, tip);
        return item;
    }

    /// <summary>
    /// The numbers share the strip's width: evenly, or, given <paramref name="needs"/> (the width each column
    /// needs, see <see cref="Need"/>), each column gets its need plus an even share of the rest, so a long
    /// label isn't cut. Strips given the same needs keep their columns lined up. When the needs don't fit
    /// (a narrow window), the columns are even again and long labels end in "...".
    /// </summary>
    public static void Even(FlowLayoutPanel strip, IReadOnlyList<int>? needs = null)
    {
        var items = strip.Controls.Cast<Control>().ToList();
        if (items.Count == 0) return;
        var gap = Skin.Px(strip, 10);
        var room = strip.ClientSize.Width - strip.Padding.Horizontal - gap * (items.Count - 1) - 2;
        var even = Math.Max(Skin.Px(strip, 110), room / items.Count);
        var known = needs is not null && needs.Count == items.Count && needs.Sum() > 0;
        var fits = known && needs!.Sum() <= room;
        var spare = fits ? (room - needs!.Sum()) / items.Count : 0;
        for (var i = 0; i < items.Count; i++)
        {
            // Not enough room for every need: each column gives up the same share of what it needs, rather than all
            // getting the same width (2026-12-07: "Promotion pass rate" was cut beside a short "At risk now").
            items[i].Width = fits ? needs![i] + spare
                : known ? Math.Max(Skin.Px(strip, 80), (int)((long)needs![i] * room / needs.Sum()))
                : even;
            items[i].Margin = new Padding(0, 0, i == items.Count - 1 ? 0 : gap, 0);
        }
    }

    /// <summary>The width a number needs to show its value, label and note in full.</summary>
    public static int Need(Control item) =>
        item.Controls.OfType<Label>()
            .Select(l => TextRenderer.MeasureText(l.Text, l.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width)
            .DefaultIfEmpty(0).Max() + Skin.Px(item, 4);
}
