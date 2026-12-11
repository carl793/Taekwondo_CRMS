using System.Drawing;
using System.Reflection;

/// <summary>
/// The fit check (2026-12-07, Angga: "some buttons are cut off, some are faded or blurred, and some ui elements are
/// cut off"). After a screen or dialog is drawn, it lists each text that doesn't show whole and each control that
/// is hidden in part:
///   - the skin's painters report every label they shortened with "…" or could fit only by giving up their side
///     room (Painters.Misfit, set only here);
///   - plain labels, check boxes and read-only boxes too small for their text (wrapped lines cut at the bottom);
///   - a list box or drop-down whose chosen item is cut, and table columns whose values are cut;
///   - controls covered in part by a sibling, or reaching past the edge of the panel that shows them;
///   - dialogs taller or wider than a 1366 x 768 screen leaves for them (1366 x 720 with the taskbar).
/// Each problem is printed once per run ("(fit)" lines); <see cref="Problems"/> counts them.
/// </summary>
static class FitCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly HashSet<string> Seen = new();
    static readonly List<(Control Control, string Text, string What)> Painted = new();
    static bool _attached;

    public static int Problems => Seen.Count;

    public static bool On => Environment.GetEnvironmentVariable("NTA_UI_FIT") is not "0";

    static void Attach(Control any)
    {
        if (_attached) return;
        _attached = true;
        var painters = any.GetType().Assembly.GetType("NTA_CRMS.UI.Theme.Painters")
                       ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("NTA_CRMS.UI.Theme.Painters")).FirstOrDefault(t => t is not null);
        painters?.GetField("Misfit", Any)?.SetValue(null, (Action<Control, string, string>)((c, text, what) => Painted.Add((c, text, what))));
    }

    /// <summary>Draws <paramref name="root"/> and prints what doesn't fit, once each. <paramref name="where"/> names the screen.</summary>
    public static void Report(Control root, string where)
    {
        if (!On || root.Width <= 0 || root.Height <= 0) return;
        Attach(root);
        Painted.Clear();
        using (var bmp = new Bitmap(root.Width, root.Height))
            root.DrawToBitmap(bmp, new Rectangle(0, 0, root.Width, root.Height));
        var found = new List<string>();
        foreach (var (c, text, what) in Painted)
            if (Visible(c)) found.Add($"{Name(c)} \"{Flat(text)}\" {what}");
        Look(root, found);
        // A dialog (not the main window, which fills the screen) must fit what a 1366 x 768 screen leaves above the taskbar.
        if (root is Form { TopLevel: true, Modal: true } form && (form.ClientSize.Height + SystemInformation.CaptionHeight + 8 > 720 || form.ClientSize.Width + 8 > 1366))
            found.Add($"the window is {form.ClientSize.Width} x {form.ClientSize.Height} inside: taller or wider than a 1366 x 768 screen leaves");
        var fresh = found.Where(f => Seen.Add(f)).ToList();
        if (fresh.Count > 0) Console.WriteLine($"      {where} (fit): " + string.Join(" | ", fresh));
    }

    static bool Visible(Control c)
    {
        for (var p = c; p is not null; p = p.Parent)
            if (!p.Visible && p is not Form) return false;
        return true;
    }

    static string Flat(string s) => s.Replace("\r", " ").Replace("\n", " ").Replace("&&", "&");

    /// <summary>The control's name with its parents up to the screen (its form or tab).</summary>
    static string Name(Control c)
    {
        var parts = new List<string>();
        for (var p = c; p is not null; p = p.Parent)
        {
            parts.Add(p.Name is { Length: > 0 } n ? n : p.GetType().Name);
            if (p is Form || p.GetType().Name.EndsWith("Tab") || p.GetType().Name.EndsWith("Form")) break;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }

    static void Look(Control parent, List<string> found)
    {
        var children = parent.Controls.Cast<Control>().Where(c => c.Visible && c.Width > 0 && c.Height > 0).ToList();
        var scrolls = parent is ScrollableControl { AutoScroll: true };
        foreach (var c in children)
        {
            // Reaching past the edge of a panel that doesn't scroll: the rest is cut off.
            if (!scrolls && parent is not (DataGridView or NumericUpDown or TabControl or ComboBox or TextBoxBase) && c.Dock == DockStyle.None
                && (c.Right > parent.ClientSize.Width + 1 || c.Bottom > parent.ClientSize.Height + 1 || c.Left < -1 || c.Top < -1))
                found.Add($"{Name(c)} reaches past {Name(parent)} ({c.Bounds} in {parent.ClientSize})");
            switch (c)
            {
                case Label { AutoSize: false } label when !SkinPainted(label) && label.Text.Length > 0:
                {
                    var need = label.GetPreferredSize(new Size(label.Width, 0));
                    if (label.AutoEllipsis && need.Width > label.Width + 1 && need.Height <= label.Height)
                        found.Add($"{Name(label)} \"{Flat(label.Text)}\" shortened ({need.Width} px wide, has {label.Width})");
                    else if (need.Height > label.Height + 2)
                        found.Add($"{Name(label)} \"{Flat(label.Text)}\" cut at the bottom (needs {need.Height} px, has {label.Height})");
                    else if (need.Width > label.Width + 2)
                        found.Add($"{Name(label)} \"{Flat(label.Text)}\" cut at the side (needs {need.Width} px, has {label.Width})");
                    break;
                }
                case CheckBox or RadioButton when !c.AutoSize && c.Text.Length > 0:
                {
                    var need = c.GetPreferredSize(new Size(c.Width, 0));
                    if (need.Height > c.Height + 2 || c.GetPreferredSize(Size.Empty).Width > c.Width + 2 && need.Height > c.Height + 2)
                        found.Add($"{Name(c)} \"{Flat(c.Text)}\" cut (needs {need.Width} x {need.Height}, has {c.Width} x {c.Height})");
                    break;
                }
                case TextBox { ReadOnly: true, Multiline: false } box when box.Text.Length > 0:
                    if (TextRenderer.MeasureText(box.Text, box.Font).Width > box.ClientSize.Width + 2)
                        found.Add($"{Name(box)} value \"{Flat(box.Text)}\" cut");
                    break;
                case ComboBox combo when combo.SelectedIndex >= 0 && combo.DropDownStyle != ComboBoxStyle.DropDownList:   // the skin's own drop-downs report from their painter
                {
                    var text = combo.GetItemText(combo.SelectedItem);
                    var room = combo.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6;
                    if (TextRenderer.MeasureText(text, combo.Font).Width - 6 > room)
                        found.Add($"{Name(combo)} shows \"{Flat(text)}\" cut");
                    break;
                }
                case DataGridView grid:
                    Cells(grid, found);
                    break;
            }
            Look(c, found);
        }
        // Siblings covering each other (the one in front hides part of the other).
        for (var i = 0; i < children.Count; i++)
            for (var j = i + 1; j < children.Count; j++)
            {
                var (a, b) = (children[i], children[j]);
                if (a.Dock != DockStyle.None || b.Dock != DockStyle.None) continue;
                var both = Rectangle.Intersect(a.Bounds, b.Bounds);
                if (both.Width <= 2 || both.Height <= 2) continue;
                // Controls.IndexOf: lower index is in front.
                var (front, back) = parent.Controls.GetChildIndex(a) < parent.Controls.GetChildIndex(b) ? (a, b) : (b, a);
                if (back is Panel or GroupBox or TableLayoutPanel or FlowLayoutPanel && back.Bounds.Contains(front.Bounds)) continue;   // a holder behind
                found.Add($"{Name(front)} covers part of {Name(back)} ({both.Width} x {both.Height} px)");
            }
    }

    static MethodInfo? _peek;

    /// <summary>A label the skin paints itself (its painter reports instead).</summary>
    static bool SkinPainted(Label label)
    {
        _peek ??= AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("NTA_CRMS.UI.Theme.Skin")).FirstOrDefault(t => t is not null)?.GetMethod("Peek", Any);
        if (_peek?.Invoke(null, [label]) is not { } state) return false;
        return state.GetType().GetField("Role")?.GetValue(state)?.ToString() is "Title" or "Eyebrow" or "Avatar" or "Brand" or "Chip";
    }

    /// <summary>Table columns whose values are cut in the rows shown.</summary>
    static void Cells(DataGridView grid, List<string> found)
    {
        if (grid.Rows.Count == 0 || grid.FirstDisplayedScrollingRowIndex < 0) return;
        var first = grid.FirstDisplayedScrollingRowIndex;
        var count = Math.Min(grid.DisplayedRowCount(false), grid.Rows.Count - first);
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (!column.Visible || column is not DataGridViewTextBoxColumn) continue;
            var cut = 0;
            string? example = null;
            for (var r = first; r < first + count; r++)
            {
                var cell = grid.Rows[r].Cells[column.Index];
                if (cell.FormattedValue is not string text || text.Length == 0) continue;
                var style = cell.InheritedStyle;
                var room = column.Width - style.Padding.Horizontal - 7;
                if (TextRenderer.MeasureText(text, style.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width > room)
                {
                    cut++;
                    example ??= text;
                }
            }
            if (cut > 0) found.Add($"{Name(grid)} column {column.HeaderText}: {cut} of {count} values cut (\"{Flat(example!)}\", {column.Width} px)");
        }
        // NTA_UI_FITDEBUG=1: every column's width, sizing mode, minimum and weight, to see how the width was shared.
        if (Environment.GetEnvironmentVariable("NTA_UI_FITDEBUG") == "1")
            Console.WriteLine($"      [columns] {Name(grid)} {grid.ClientSize.Width} px: " + string.Join(", ", grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible)
                .Select(c => $"{c.HeaderText}={c.Width}({c.InheritedAutoSizeMode},min {c.MinimumWidth},w {c.FillWeight:0})")));
    }
}
