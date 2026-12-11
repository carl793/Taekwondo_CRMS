using System.Reflection;
using System.Runtime.InteropServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Dark mode on and off while the app runs (2026-12-06). Nothing is rebuilt and no screen loses what it shows:
/// the new look becomes <see cref="Look.Current"/> (everything the skin paints reads it at paint time), and every
/// colour a screen was given from the old look (a label's muted ink, a grid's selection, a calendar's title...) is
/// translated to the same token of the new look. Graphs, which are pictures, are drawn again through
/// <see cref="Changed"/>. The choice is remembered for this Windows user (<see cref="UiPreferences"/>).
/// </summary>
internal static class ThemeSwitch
{
    /// <summary>Raised after a switch, for screens that hold pictures drawn in the old colours (the report graphs).</summary>
    public static event Action? Changed;

    /// <param name="dark">Night colours on or off.</param>
    /// <param name="detached">Screens kept alive but not on a window right now (the main window's other modules).</param>
    public static void Apply(bool dark, IEnumerable<Control>? detached = null)
    {
        UiPreferences.SaveDark(dark);
        var old = Look.Current;
        if (!old.CanBeDark || old.Dark == dark) return;
        var next = Look.Make(dark);
        var map = Map(old, next);
        Look.Use(next);
        Depth.Clear();

        var roots = Application.OpenForms.Cast<Control>().Concat(detached ?? []).Distinct().ToList();
        foreach (var root in roots) Recolour(root, map);
        foreach (Form form in Application.OpenForms) NativeTheme.Frame(form, refresh: true);
        foreach (var root in roots) NativeTheme.ScrollBarsIn(root);
        Changed?.Invoke();
        foreach (var root in roots) root.Invalidate(true);
    }

    /// <summary>Every colour token of the old look → the same token of the new one (the first token wins where two share a colour).</summary>
    private static Dictionary<int, Color> Map(Look from, Look to)
    {
        var map = new Dictionary<int, Color>();
        void Add(Color a, Color b)
        {
            if (a.A == 0 || a.IsEmpty) return;
            map.TryAdd(a.ToArgb(), b);
        }
        foreach (var field in typeof(Look).GetFields(BindingFlags.Public | BindingFlags.Instance))
            if (field.FieldType == typeof(Color)) Add((Color)field.GetValue(from)!, (Color)field.GetValue(to)!);
        Add(from.Rule, to.Rule);
        Add(from.EmbossInk, to.EmbossInk);
        Add(from.SelMid, to.SelMid);
        Add(from.RowSelMid, to.RowSelMid);
        return map;
    }

    private static readonly MethodInfo? HasBack = typeof(Control).GetMethod("ShouldSerializeBackColor", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly MethodInfo? HasFore = typeof(Control).GetMethod("ShouldSerializeForeColor", BindingFlags.Instance | BindingFlags.NonPublic);

    private static void Recolour(Control c, Dictionary<int, Color> map)
    {
        Color To(Color x) => !x.IsEmpty && map.TryGetValue(x.ToArgb(), out var y) ? y : x;

        // Only colours set on the control itself: one it inherits follows its parent (recoloured first).
        if (HasBack?.Invoke(c, null) is not false && To(c.BackColor) is var back && back != c.BackColor) Set(() => c.BackColor = back);
        if (HasFore?.Invoke(c, null) is not false && To(c.ForeColor) is var fore && fore != c.ForeColor) Set(() => c.ForeColor = fore);

        switch (c)
        {
            case ButtonBase b when b.FlatStyle == FlatStyle.Flat:
                var flat = b.FlatAppearance;
                flat.MouseOverBackColor = To(flat.MouseOverBackColor);
                flat.MouseDownBackColor = To(flat.MouseDownBackColor);
                flat.CheckedBackColor = To(flat.CheckedBackColor);
                flat.BorderColor = To(flat.BorderColor);
                break;
            case LinkLabel link:
                link.LinkColor = To(link.LinkColor);
                link.VisitedLinkColor = To(link.VisitedLinkColor);
                link.ActiveLinkColor = To(link.ActiveLinkColor);
                break;
            case DateTimePicker date when Skin.On:
                // Set from the look, not translated: by day paper, popup and the text on sage are one colour.
                date.CalendarMonthBackground = Look.Current.Popup;
                date.CalendarTitleBackColor = Look.Current.Sage;
                date.CalendarTitleForeColor = Look.Current.OnPrimary;
                date.CalendarForeColor = Look.Current.Ink;
                break;
            case MonthCalendar calendar:
                calendar.TitleBackColor = To(calendar.TitleBackColor);
                calendar.TitleForeColor = To(calendar.TitleForeColor);
                calendar.TrailingForeColor = To(calendar.TrailingForeColor);
                break;
            case DataGridView grid:
                Grid(grid, To);
                return;   // its scroll bars are its own
            case ToolStrip strip:
                foreach (ToolStripItem item in strip.Items)
                {
                    item.BackColor = To(item.BackColor);
                    item.ForeColor = To(item.ForeColor);
                }
                break;
        }
        if (c.ContextMenuStrip is { } menu) menu.BackColor = To(menu.BackColor);
        foreach (Control child in c.Controls) Recolour(child, map);
    }

    private static void Set(Action change)
    {
        try
        {
            change();
        }
        catch (ArgumentException)
        {
            // A control that refuses a colour (e.g. a see-through one it can't show) keeps its own.
        }
    }

    private static void Grid(DataGridView grid, Func<Color, Color> to)
    {
        void Style(DataGridViewCellStyle? s)
        {
            if (s is null) return;
            s.BackColor = to(s.BackColor);
            s.ForeColor = to(s.ForeColor);
            s.SelectionBackColor = to(s.SelectionBackColor);
            s.SelectionForeColor = to(s.SelectionForeColor);
        }
        grid.BackgroundColor = to(grid.BackgroundColor);
        grid.GridColor = to(grid.GridColor);
        Style(grid.DefaultCellStyle);
        Style(grid.ColumnHeadersDefaultCellStyle);
        Style(grid.RowHeadersDefaultCellStyle);
        Style(grid.AlternatingRowsDefaultCellStyle);
        Style(grid.RowsDefaultCellStyle);
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (column.HasDefaultCellStyle) Style(column.DefaultCellStyle);
            if (column.HeaderCell.HasStyle) Style(column.HeaderCell.Style);
            if (column is DataGridViewLinkColumn link)
            {
                link.LinkColor = to(link.LinkColor);
                link.ActiveLinkColor = to(link.ActiveLinkColor);
                link.VisitedLinkColor = to(link.VisitedLinkColor);
            }
        }
        // Rows given a style of their own (shared rows are read without unsharing them).
        for (var i = 0; i < grid.Rows.Count; i++)
        {
            var row = grid.Rows.SharedRow(i);
            if (row.Index >= 0 && row.HasDefaultCellStyle) Style(row.DefaultCellStyle);
        }
    }
}

/// <summary>
/// The parts Windows draws itself, at night: the title bar (Windows 10 2004 and later; Windows 11 also takes the
/// surface colour) and scroll bars. By day they are left to Windows, exactly as before dark mode existed.
/// </summary>
internal static class NativeTheme
{
    private const int DwmUseImmersiveDarkMode = 20, DwmCaptionColor = 35, DwmTextColor = 36;
    private const int DwmColorDefault = unchecked((int)0xFFFFFFFF);

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool GetComboBoxInfo(IntPtr hwnd, ref ComboBoxInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct ComboBoxInfo
    {
        public int Size;
        public Rectangle Item, Button;
        public int ButtonState;
        public IntPtr Combo, Edit, List;
    }

    private static int ColorRef(Color c) => c.R | c.G << 8 | c.B << 16;

    /// <summary>The window's title bar in the current look (<paramref name="refresh"/> redraws a frame already shown).</summary>
    public static void Frame(Form form, bool refresh = false)
    {
        if (!form.IsHandleCreated) return;
        var look = Look.Current;
        try
        {
            var dark = look.Dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, ref dark, sizeof(int));
            var caption = look.Dark ? ColorRef(look.Surface) : DwmColorDefault;
            DwmSetWindowAttribute(form.Handle, DwmCaptionColor, ref caption, sizeof(int));
            var text = look.Dark ? ColorRef(look.Ink) : DwmColorDefault;
            DwmSetWindowAttribute(form.Handle, DwmTextColor, ref text, sizeof(int));
            const uint NoSize = 0x1, NoMove = 0x2, NoZOrder = 0x4, NoActivate = 0x10, FrameChanged = 0x20;
            if (refresh) SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 0, 0, NoSize | NoMove | NoZOrder | NoActivate | FrameChanged);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Older Windows: the title bar keeps Windows' colours.
        }
    }

    /// <summary>
    /// A month calendar at night. Windows' themed calendar is always white and ignores colours, so this one is drawn
    /// unthemed in the look's colours (sized again to its month, as the unthemed calendar is a little larger).
    /// </summary>
    public static void NightCalendar(MonthCalendar calendar)
    {
        var look = Look.Current;
        try
        {
            SetWindowTheme(calendar.Handle, "", "");
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return;
        }
        calendar.BackColor = look.Popup;
        calendar.ForeColor = look.Ink;
        calendar.TitleBackColor = look.SelB;
        calendar.TitleForeColor = look.Ink;
        calendar.TrailingForeColor = Look.Mix(look.Ink2, look.Popup, 0.55);
        calendar.Size = new Size(1, 1);   // the calendar grows back to the size its month needs
    }

    /// <summary>Dark scroll bars on <paramref name="c"/> at night (once its window exists); by day, Windows' own again.</summary>
    public static void ScrollBars(Control c)
    {
        if (c.IsHandleCreated) Theme(c);
        // A control can make its window again (a text box losing its border does): it gets the night bars again then.
        if (Look.Current.Dark && !Watched.TryGetValue(c, out _))
        {
            Watched.Add(c, Watched);
            c.HandleCreated += (_, _) => { if (Look.Current.Dark) Theme(c); };
        }
    }

    /// <summary>Controls already watched for a new window (weakly held, so closed dialogs are not kept alive).</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Watched = new();

    /// <summary>Every scrolling part under <paramref name="root"/>: tables, scrolling panels, long text boxes, lists.</summary>
    public static void ScrollBarsIn(Control root)
    {
        if (Scrolls(root)) ScrollBars(root);
        if (root is DataGridView grid)
        {
            foreach (var bar in grid.Controls.OfType<ScrollBar>()) ScrollBars(bar);
            return;
        }
        foreach (Control child in root.Controls) ScrollBarsIn(child);
    }

    /// <summary>The controls whose scroll bars Windows draws on them.</summary>
    public static bool Scrolls(Control c) =>
        c is ScrollableControl { AutoScroll: true } or TextBoxBase { Multiline: true } or ListBox or ComboBox or ScrollBar;

    private static void Theme(Control c)
    {
        try
        {
            var dark = Look.Current.Dark;
            if (c is ComboBox combo)
            {
                // The drop-down list is a window of its own.
                var info = new ComboBoxInfo { Size = Marshal.SizeOf<ComboBoxInfo>() };
                if (GetComboBoxInfo(combo.Handle, ref info) && info.List != IntPtr.Zero)
                    SetWindowTheme(info.List, dark ? "DarkMode_Explorer" : null, null);
                return;
            }
            SetWindowTheme(c.Handle, dark ? "DarkMode_Explorer" : null, null);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Older Windows: the light scroll bars stay.
        }
    }
}
