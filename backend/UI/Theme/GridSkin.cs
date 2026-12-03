using System.Reflection;
using System.Runtime.CompilerServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Tables on the neumorphic surface: no borders or grid lines, a hairline between rows, small uppercase
/// headers, records in Atkinson Hyperlegible, the selected row carved in light sage with bold text, and
/// status columns shown as neutral chips (attention values such as Overdue and Denied get the clay tint).
/// </summary>
internal static class GridSkin
{
    private static Look L => Look.Current;

    private sealed class Options
    {
        public bool Hooked;
        public HashSet<string>? Chips;
        /// <summary>Chips that need attention beyond the usual words (Overdue, Denied): (row index, column name) → clay tint.</summary>
        public Func<int, string, bool>? Attention;
    }

    private static readonly ConditionalWeakTable<DataGridView, Options> State = new();

    /// <summary>Shows these columns (by name) as chips instead of guessing from the names ("…Status", "Result").</summary>
    public static void Chips(DataGridView grid, params string[] columns) =>
        State.GetValue(grid, _ => new Options()).Chips = new HashSet<string>(columns, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gives chips the clay attention tint when <paramref name="attention"/> says so for (row index, column name).</summary>
    public static void ChipAttention(DataGridView grid, Func<int, string, bool> attention) =>
        State.GetValue(grid, _ => new Options()).Attention = attention;

    public static void Apply(DataGridView grid)
    {
        if (!Skin.On) return;
        var options = State.GetValue(grid, _ => new Options());
        int Px(float v) => Skin.Px(grid, v);
        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = L.Surface;
        grid.GridColor = L.Rule;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        if (grid.ColumnHeadersHeightSizeMode != DataGridViewColumnHeadersHeightSizeMode.AutoSize)
        {
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = Px(34);
        }
        var head = grid.ColumnHeadersDefaultCellStyle;
        head.BackColor = L.Surface;
        head.ForeColor = L.Eyebrow;
        head.SelectionBackColor = L.Surface;
        head.SelectionForeColor = L.Eyebrow;
        head.Font = SkinFonts.Ui(7.5f, UiWeight.ExtraBold);
        head.Padding = new Padding(Px(6), 0, Px(4), 0);
        foreach (var style in new[] { grid.DefaultCellStyle, grid.RowsDefaultCellStyle, grid.AlternatingRowsDefaultCellStyle })
        {
            style.BackColor = L.Surface;
            style.SelectionBackColor = L.RowSelMid;
            style.SelectionForeColor = L.Ink;
            if (!style.ForeColor.IsEmpty || style == grid.DefaultCellStyle) style.ForeColor = L.Ink;
        }
        grid.DefaultCellStyle.Font = SkinFonts.Records(9.25f);
        grid.DefaultCellStyle.Padding = new Padding(Px(6), 0, Px(4), 0);
        grid.RowHeadersDefaultCellStyle.BackColor = L.Surface;
        grid.RowHeadersDefaultCellStyle.SelectionBackColor = L.RowSelMid;
        var rowHeight = Math.Max(grid.RowTemplate.Height, Px(34));
        grid.RowTemplate.Height = rowHeight;
        foreach (DataGridViewRow row in grid.Rows) row.Height = rowHeight;
        foreach (DataGridViewColumn column in grid.Columns) Column(column);
        if (options.Hooked) return;
        options.Hooked = true;
        typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(grid, true);
        grid.ColumnAdded += (_, e) => Column(e.Column);
        grid.RowPrePaint += RowPrePaint;
        grid.CellPainting += CellPainting;
        grid.RowPostPaint += RowPostPaint;
    }

    private static void Column(DataGridViewColumn column)
    {
        var style = column.DefaultCellStyle;
        if (style.Font is { } font && !SkinFonts.IsSkinFont(font)) style.Font = SkinFonts.Records(Math.Min(font.SizeInPoints, 9.25f), font.Bold);
        if (!style.BackColor.IsEmpty) style.BackColor = L.Surface;
        if (!style.SelectionBackColor.IsEmpty) style.SelectionBackColor = L.RowSelMid;
        if (column is DataGridViewLinkColumn link)
        {
            link.LinkColor = L.Eyebrow;
            link.ActiveLinkColor = L.Ink;
            link.VisitedLinkColor = L.Eyebrow;
            style.Font = SkinFonts.Records(9f, bold: true);
        }
    }

    private static bool IsChip(DataGridView grid, DataGridViewColumn column)
    {
        if (State.TryGetValue(grid, out var o) && o.Chips is { } chips) return chips.Contains(column.Name) || chips.Contains(column.DataPropertyName);
        if (column is not DataGridViewTextBoxColumn) return false;
        var name = column.DataPropertyName.Length > 0 ? column.DataPropertyName : column.Name;
        return name.EndsWith("Status", StringComparison.OrdinalIgnoreCase) || name.Equals("Result", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsAttention(string value) =>
        value.StartsWith("Overdue", StringComparison.OrdinalIgnoreCase) || value.StartsWith("Denied", StringComparison.OrdinalIgnoreCase);

    /// <summary>The part of a row that shows columns (not the empty area to their right).</summary>
    private static Rectangle RowArea(DataGridView grid, Rectangle row)
    {
        var x = grid.RowHeadersVisible ? grid.RowHeadersWidth : 0;
        var width = grid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) - grid.HorizontalScrollingOffset;
        width = Math.Min(width, grid.DisplayRectangle.Width - x);
        return new Rectangle(row.X + x, row.Y, Math.Max(0, width), row.Height);
    }

    private static void RowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        var grid = (DataGridView)sender!;
        e.PaintParts &= ~DataGridViewPaintParts.Focus;
        if ((e.State & DataGridViewElementStates.Selected) == 0) return;
        var s = Skin.Scale(grid);
        var area = RowArea(grid, e.RowBounds);
        using (var back = new SolidBrush(L.Surface)) e.Graphics.FillRectangle(back, area);
        var strip = Rectangle.Inflate(area, -Skin.Px(grid, 2), -Skin.Px(grid, 2));
        var radius = Math.Min(10 * s, strip.Height / 2f);
        var smoothing = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Depth.Face(e.Graphics, strip, radius, L.RowSelA, L.RowSelB);
        Depth.Inner(e.Graphics, strip, radius, L.RowSelShade, s);
        e.Graphics.SmoothingMode = smoothing;
        e.PaintParts &= ~(DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground);
    }

    private static void RowPostPaint(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        var grid = (DataGridView)sender!;
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        var nextSelected = e.RowIndex + 1 < grid.Rows.Count && grid.Rows[e.RowIndex + 1].Selected;
        if (selected || nextSelected) return;
        var area = RowArea(grid, e.RowBounds);
        using var pen = new Pen(L.Rule);
        e.Graphics.DrawLine(pen, area.X + Skin.Px(grid, 4), area.Bottom - 1, area.Right - Skin.Px(grid, 4), area.Bottom - 1);
    }

    /// <summary>
    /// Where WinForms itself draws a cell's text: 3 px in from the cell padding on the left, 4 px on the right.
    /// The skin's headers, selected rows and chips start at the same place, so every row lines up with its
    /// header (Angga, 2026-11-30: columns looked out of line by those 3 px).
    /// </summary>
    internal const int TextLeft = 3, TextRight = 4;

    private static void CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        var grid = (DataGridView)sender!;
        if (e.Handled || e.Graphics is null || e.CellStyle is null) return;
        if (e.RowIndex == -1 && e.ColumnIndex >= 0)
        {
            Header(grid, e);
            return;
        }
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var column = grid.Columns[e.ColumnIndex];
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        if (IsChip(grid, column) && e.FormattedValue is string { Length: > 0 } status && status is not ("—" or "-"))
        {
            if (!selected) e.PaintBackground(e.CellBounds, false);
            var attention = IsAttention(status) || State.TryGetValue(grid, out var o) && o.Attention?.Invoke(e.RowIndex, column.Name) == true;
            Chip(grid, e.Graphics, e.CellBounds, status, attention);
            e.Handled = true;
            return;
        }
        if (selected && column is DataGridViewTextBoxColumn && e.FormattedValue is string text)
        {
            var pad = e.CellStyle.Padding;
            var bounds = new Rectangle(e.CellBounds.X + pad.Left + TextLeft, e.CellBounds.Y, e.CellBounds.Width - pad.Horizontal - TextLeft - TextRight, e.CellBounds.Height);
            var flags = Painters.Align(Content(e.CellStyle.Alignment)) | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            var font = SkinFonts.Records((e.CellStyle.Font ?? grid.Font).SizeInPoints, bold: true);
            if (L.Emboss)
            {
                var shifted = bounds;
                shifted.Offset(1, 1);
                TextRenderer.DrawText(e.Graphics, text, font, shifted, L.EmbossInk, flags);
            }
            TextRenderer.DrawText(e.Graphics, text, font, bounds, L.Ink, flags);
            e.Handled = true;
        }
    }

    private static ContentAlignment Content(DataGridViewContentAlignment a) => a switch
    {
        DataGridViewContentAlignment.MiddleRight or DataGridViewContentAlignment.TopRight or DataGridViewContentAlignment.BottomRight => ContentAlignment.MiddleRight,
        DataGridViewContentAlignment.MiddleCenter or DataGridViewContentAlignment.TopCenter or DataGridViewContentAlignment.BottomCenter => ContentAlignment.MiddleCenter,
        _ => ContentAlignment.MiddleLeft
    };

    private static void Header(DataGridView grid, DataGridViewCellPaintingEventArgs e)
    {
        e.PaintBackground(e.CellBounds, false);
        var column = grid.Columns[e.ColumnIndex];
        var font = e.CellStyle!.Font ?? SkinFonts.Ui(7.5f, UiWeight.ExtraBold);
        var pad = e.CellStyle.Padding;
        var bounds = new Rectangle(e.CellBounds.X + pad.Left + TextLeft, e.CellBounds.Y, e.CellBounds.Width - pad.Horizontal - TextLeft - TextRight, e.CellBounds.Height);
        var align = Content(column.DefaultCellStyle.Alignment != DataGridViewContentAlignment.NotSet
            ? column.DefaultCellStyle.Alignment : grid.DefaultCellStyle.Alignment);
        var glyph = column.HeaderCell.SortGlyphDirection;
        if (glyph != SortOrder.None) bounds.Width -= Skin.Px(grid, 14);
        var save = e.Graphics!.Save();
        e.Graphics.SetClip(bounds);
        var caption = column.HeaderText.ToUpperInvariant();
        var spacing = font.SizeInPoints * grid.DeviceDpi / 72f * 0.12f;
        if (Painters.SpacedSize(caption, font, spacing).Width <= bounds.Width)
            Painters.Spaced(e.Graphics, caption, font, bounds, L.Eyebrow, spacing, align);
        else   // too narrow for spaced capitals: plain capitals, shortened
            TextRenderer.DrawText(e.Graphics, caption, font, bounds, L.Eyebrow,
                Painters.Align(align) | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        e.Graphics.Restore(save);
        if (glyph != SortOrder.None)
        {
            var size = Skin.Px(grid, 12);
            var box = new RectangleF(bounds.Right + 2, e.CellBounds.Y + (e.CellBounds.Height - size) / 2f, size, size);
            var state = e.Graphics.Save();
            if (glyph == SortOrder.Ascending)
            {
                e.Graphics.TranslateTransform(box.X + box.Width / 2f, box.Y + box.Height / 2f);
                e.Graphics.RotateTransform(180);
                e.Graphics.TranslateTransform(-(box.X + box.Width / 2f), -(box.Y + box.Height / 2f));
            }
            Icons.Draw(e.Graphics, Icons.Down, box, L.Eyebrow);
            e.Graphics.Restore(state);
        }
        using var pen = new Pen(L.Rule);
        e.Graphics.DrawLine(pen, e.CellBounds.X, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
        e.Handled = true;
    }

    private static void Chip(DataGridView grid, Graphics g, Rectangle cell, string text, bool attention) =>
        ChipAt(grid, g, cell.X + grid.DefaultCellStyle.Padding.Left + TextLeft, cell, text, attention);

    /// <summary>A chip that starts at <paramref name="x"/> in <paramref name="cell"/> (after a number, say). Returns its width.</summary>
    public static int ChipAt(DataGridView grid, Graphics g, int x, Rectangle cell, string text, bool attention)
    {
        var s = Skin.Scale(grid);
        var font = SkinFonts.Records(8.25f, bold: true);
        var measured = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        var width = measured.Width + Skin.Px(grid, 22) + (attention ? Skin.Px(grid, 13) : 0);
        width = Math.Min(width, cell.Right - x - Skin.Px(grid, 6));
        var height = Skin.Px(grid, 22);
        if (width < height) return 0;   // no room left in the cell
        var chip = new Rectangle(x, cell.Y + (cell.Height - height) / 2, width, height);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var radius = height / 2f;
        Painters.Fill(g, chip, radius, attention ? L.WarnBg : L.ChipBg);
        Depth.Inner(g, chip, radius, L.InsetSm, s);
        var inner = chip;
        if (attention)
        {
            var d = 7 * s;
            var dot = new RectangleF(chip.X + 10 * s, chip.Y + (chip.Height - d) / 2f, d, d);
            using var clay = new SolidBrush(L.Clay);
            g.FillEllipse(clay, dot);
            inner = new Rectangle((int)(dot.Right + 2 * s), chip.Y, chip.Right - (int)(dot.Right + 2 * s), chip.Height);
        }
        TextRenderer.DrawText(g, text, font, inner, attention ? L.WarnInk : L.ChipInk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        g.SmoothingMode = smoothing;
        return chip.Width;
    }
}
