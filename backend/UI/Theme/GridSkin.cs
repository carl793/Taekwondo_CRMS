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
        /// <summary>Columns whose cells the screen draws itself (a switch, a name with a tag): they keep the screen's own width.</summary>
        public HashSet<string>? Drawn;
        /// <summary>A column fit is waiting to run (several changes in a row fit once).</summary>
        public bool FitQueued;
        /// <summary>What the last fit saw: the data, the row count, the width, the visible columns.</summary>
        public (object?, int, int, int)? FittedFor;
        /// <summary>
        /// The columns (by name) the fit gave a fixed width. By name, not by column: a table given new data makes
        /// new columns that copy the old ones' settings, the fixed width included.
        /// </summary>
        public readonly HashSet<string> Pinned = new(StringComparer.Ordinal);
        public HashSet<string>? Chips;
        /// <summary>Chips that need attention beyond the usual words (Overdue, Denied): (row index, column name) → clay tint.</summary>
        public Func<int, string, bool>? Attention;
    }

    private static readonly ConditionalWeakTable<DataGridView, Options> State = new();

    /// <summary>Shows these columns (by name) as chips instead of guessing from the names ("…Status", "Result").</summary>
    public static void Chips(DataGridView grid, params string[] columns) =>
        State.GetValue(grid, _ => new Options()).Chips = new HashSet<string>(columns, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Columns (by name or bound property) whose cells the screen draws itself, with more than their text (a
    /// switch, a chip after a number, a name with a tag): the column fit leaves their width to the screen.
    /// </summary>
    public static void Drawn(DataGridView grid, params string[] columns) =>
        (State.GetValue(grid, _ => new Options()).Drawn ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)).UnionWith(columns);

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
        // Columns fit their content once the screen has set them up (its own handlers run first) and when the table resizes.
        grid.DataBindingComplete += (_, _) => FitLater(grid, options);
        grid.SizeChanged += (_, _) => FitLater(grid, options);
        grid.ColumnStateChanged += (_, e) => { if (e.StateChanged == DataGridViewElementStates.Visible) FitLater(grid, options); };
        // And whenever the table paints with other rows, data or width than its last fit: a list bound while
        // its tab was still being built was fitted empty and never again (the promotion and tournament rosters).
        grid.Paint += (_, _) =>
        {
            var now = (grid.DataSource, grid.Rows.Count, grid.ClientSize.Width, grid.Columns.GetColumnCount(DataGridViewElementStates.Visible));
            if (!Equals(now, options.FittedFor)) FitLater(grid, options);
        };
    }

    // ---- Columns that fit their content (2026-12-07) -------------------------------------------

    private static void FitLater(DataGridView grid, Options options)
    {
        if (options.FitQueued || grid.IsDisposed || !grid.IsHandleCreated) return;
        options.FitQueued = true;
        grid.BeginInvoke(() =>
        {
            options.FitQueued = false;
            if (grid.IsDisposed) return;
            options.FittedFor = (grid.DataSource, grid.Rows.Count, grid.ClientSize.Width, grid.Columns.GetColumnCount(DataGridViewElementStates.Visible));
            Fit(grid);
        });
    }

    /// <summary>
    /// Angga, 2026-12-07: "some ui elements are cut off". The screens give their columns fixed shares of the width,
    /// so a short column (a date, an amount, a status chip) kept room it didn't use while names, events and notes
    /// next to it ended in "…". Now each column's content is measured (its header and the values of up to 250
    /// rows as the table shows them, in the bold of a selected row). A table where nothing is cut keeps the
    /// screen's proportions. Otherwise the columns get fixed widths: what each needs when the table has room for
    /// all of it, the spare shared in the screen's proportions; if not, no column is narrower than the screen's
    /// proportions made it unless it needs less, and the room the short ones give back goes to the cut ones, the
    /// closest to fitting first. A value too long for the table is still shortened, and the table shows the
    /// whole text when pointed at. Fitted again when the data, the rows or the width change.
    /// </summary>
    internal static void Fit(DataGridView grid)
    {
        if (!Skin.On || grid.AutoSizeColumnsMode != DataGridViewAutoSizeColumnsMode.Fill) return;
        var options = State.GetValue(grid, _ => new Options());
        var drawn = options.Drawn;
        var columns = grid.Columns.Cast<DataGridViewColumn>()
            .Where(c => c.Visible && c is DataGridViewTextBoxColumn
                        && drawn?.Contains(c.Name) != true && drawn?.Contains(c.DataPropertyName) != true
                        && (c.AutoSizeMode is DataGridViewAutoSizeColumnMode.NotSet or DataGridViewAutoSizeColumnMode.Fill || options.Pinned.Contains(c.Name)))
            .ToList();
        var others = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible && !columns.Contains(c)).Sum(c => c.Width);
        var scroll = grid.Controls.OfType<VScrollBar>().FirstOrDefault() is { Visible: true } bar ? bar.Width : 0;
        var room = grid.ClientSize.Width - (grid.RowHeadersVisible ? grid.RowHeadersWidth : 0) - scroll - others - 1;
        if (columns.Count < 2 || room <= 0) return;

        var need = columns.ToDictionary(c => c, c => Need(grid, c));
        // The screen's own proportions are the starting point, and no column ends up narrower than they made it
        // unless it needs less. Everything fits: each column gets what it needs, plus the spare room in the
        // screen's proportions. Not everything fits: each column gets what it needs up to its share, and the
        // room the short ones give back goes to the cut ones, the closest to fitting first, so as many as
        // possible show whole (a name or a status chip before a long note).
        var weights = columns.Sum(c => c.FillWeight);
        var share = columns.ToDictionary(c => c, c => (int)(room * c.FillWeight / weights));
        if (columns.All(c => need[c] <= share[c]))
        {
            // Nothing is cut in the screen's own proportions: they stand, and the table looks as designed.
            foreach (var c in columns)
                if (options.Pinned.Remove(c.Name)) c.AutoSizeMode = DataGridViewAutoSizeColumnMode.NotSet;
            return;
        }
        Dictionary<DataGridViewColumn, int> width;
        var total = need.Values.Sum();
        if (total <= room)
            width = columns.ToDictionary(c => c, c => need[c] + (int)((room - total) * c.FillWeight / weights));
        else
        {
            width = columns.ToDictionary(c => c, c => Math.Min(need[c], share[c]));
            var free = room - width.Values.Sum();
            // The row's own name (the first column) first, then the columns closest to fitting.
            var first = columns.OrderBy(c => c.DisplayIndex).First();
            IEnumerable<DataGridViewColumn> Cut() => columns.Where(c => need[c] > width[c]).OrderBy(c => c == first ? 0 : 1).ThenBy(c => need[c] - width[c]);
            void Give()
            {
                foreach (var c in Cut().ToList())
                {
                    var give = Math.Min(free, need[c] - width[c]);
                    width[c] += give;
                    free -= give;
                }
            }
            Give();
            // Still cut: the widest text, cut anyway (a note, a division), gives some of its room, down to 100 px
            // or 60% of its share, so a name, a belt or a status chip shows whole.
            var donor = columns.Where(c => c != first && need[c] > width[c]).OrderByDescending(c => need[c]).FirstOrDefault();
            if (donor is not null && Cut().Any(c => c != donor))
            {
                var keep = Math.Max(Skin.Px(grid, 100), share[donor] * 6 / 10);
                var spare = Math.Max(0, width[donor] - keep);
                var wanted = Cut().Where(c => c != donor).Sum(c => need[c] - width[c]);
                var lend = Math.Min(spare, wanted);
                width[donor] -= lend;
                free += lend;
                foreach (var c in Cut().Where(c => c != donor).ToList())
                {
                    var give = Math.Min(free, need[c] - width[c]);
                    width[c] += give;
                    free -= give;
                }
                width[donor] += free;   // anything not used goes back
                free = 0;
            }
        }
        // Whole pixels: the last column takes what rounding left, so the columns fill the table exactly.
        var last = columns.OrderBy(c => c.DisplayIndex).Last();
        width[last] += room - width.Values.Sum();
        foreach (var c in columns)
        {
            if (c.AutoSizeMode != DataGridViewAutoSizeColumnMode.None) c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            var w = Math.Max(Skin.Px(grid, 24), width[c]);
            if (c.MinimumWidth > w) c.MinimumWidth = Skin.Px(grid, 24);   // a minimum the screen (or an older fit) set
            if (c.Width != w) c.Width = w;
            options.Pinned.Add(c.Name);
        }
    }

    /// <summary>
    /// The width a column needs: its header in spaced capitals, and its values (up to 250 rows) in bold, or as chips.
    /// A paged table is measured on its whole list, so its columns keep their widths from one page to the next.
    /// </summary>
    private static int Need(DataGridView grid, DataGridViewColumn column)
    {
        var head = grid.ColumnHeadersDefaultCellStyle;
        var headFont = head.Font ?? SkinFonts.Ui(7.5f, UiWeight.ExtraBold);
        var spacing = headFont.SizeInPoints * grid.DeviceDpi / 72f * 0.12f;
        var widest = Painters.SpacedSize(column.HeaderText.ToUpperInvariant(), headFont, spacing).Width + head.Padding.Horizontal;
        var style = column.InheritedStyle ?? grid.DefaultCellStyle;
        var chip = IsChip(grid, column);
        var font = chip ? SkinFonts.Records(8.25f, bold: true) : SkinFonts.Records((style.Font ?? grid.Font).SizeInPoints, bold: true);
        var extra = chip ? Skin.Px(grid, 22) + Skin.Px(grid, 13) + Skin.Px(grid, 6) : 0;   // a chip's sides, its attention dot, its margin
        var all = GridPager.AllRows(grid);
        var list = all ?? grid.DataSource as System.Collections.IList;
        var rows = Math.Min(all?.Count ?? grid.Rows.Count, 250);
        var property = list is { Count: > 0 } && column.DataPropertyName.Length > 0
            ? System.ComponentModel.TypeDescriptor.GetProperties(list[0]!)[column.DataPropertyName] : null;
        for (var r = 0; r < rows; r++)
        {
            object? value = property is not null && r < list!.Count ? property.GetValue(list[r]) : list is null ? grid.Rows[r].Cells[column.Index].Value : null;
            if (value is null) continue;
            var text = Shown(grid, column, Math.Min(r, Math.Max(0, grid.Rows.Count - 1)), value, style);
            if (text.Length == 0) continue;
            widest = Math.Max(widest, TextWidth(font, text) + extra + style.Padding.Horizontal);
        }
        return widest + TextLeft + TextRight + Skin.Px(grid, 2);
    }

    private static readonly MethodInfo OnCellFormatting =
        typeof(DataGridView).GetMethod("OnCellFormatting", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(DataGridViewCellFormattingEventArgs)])!;

    /// <summary>
    /// A value as the table shows it: the screen's own formatting runs on it first (e.g. this year's dates read
    /// "Dec 15", UiKit.ShortDates), as when the cell is painted, without touching the table's rows.
    /// </summary>
    private static string Shown(DataGridView grid, DataGridViewColumn column, int row, object value, DataGridViewCellStyle style)
    {
        var e = new DataGridViewCellFormattingEventArgs(column.Index, row, value, typeof(string), new DataGridViewCellStyle(style));
        try { OnCellFormatting.Invoke(grid, [e]); }
        catch (TargetInvocationException) { /* the plain value below */ }
        var shown = e.Value ?? value;
        return shown as string ?? Convert.ToString(shown, System.Globalization.CultureInfo.CurrentCulture) ?? "";
    }

    /// <summary>Text widths, kept per font (table values repeat from one load to the next).</summary>
    private static readonly ConditionalWeakTable<Font, Dictionary<string, int>> Widths = new();

    private static int TextWidth(Font font, string text)
    {
        var known = Widths.GetValue(font, _ => new Dictionary<string, int>());
        if (known.TryGetValue(text, out var width)) return width;
        if (known.Count > 8192) known.Clear();
        return known[text] = TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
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
        // GetRowState reads the next row without unsharing it (Rows[i] would give every painted row its own copy).
        var nextSelected = e.RowIndex + 1 < grid.Rows.Count && (grid.Rows.GetRowState(e.RowIndex + 1) & DataGridViewElementStates.Selected) != 0;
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
            if (L.Emboss && font.SizeInPoints >= Painters.EmbossFrom)   // table text is small: no letterpress copy (it read as a blur)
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
        {
            if (Painters.Misfit is { } misfit && TextRenderer.MeasureText(e.Graphics, caption, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width > bounds.Width)
                misfit(grid, "column header " + column.HeaderText, "shortened");
            TextRenderer.DrawText(e.Graphics, caption, font, bounds, L.Eyebrow,
                Painters.Align(align) | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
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
        if (width > cell.Right - x - Skin.Px(grid, 6)) Painters.Misfit?.Invoke(grid, "chip " + text, "shortened");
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
