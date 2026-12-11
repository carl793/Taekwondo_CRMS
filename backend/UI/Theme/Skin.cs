using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>What a control is, for the skin. Auto lets the skin decide from the control's type.</summary>
internal enum Role
{
    Auto,
    /// <summary>Left exactly as designed (and its children too).</summary>
    Skip,
    /// <summary>A window's own surface (forms).</summary>
    Surface,
    /// <summary>A container that only arranges its children; the surface shows through it.</summary>
    Layout,
    /// <summary>A raised panel. Designer panels with a border become cards.</summary>
    Card,
    /// <summary>The raised pill holding segment buttons (tab switchers, filter pills).</summary>
    Track,
    Button,
    Primary,
    /// <summary>A destructive or undoing action: the label is printed in clay.</summary>
    Danger,
    /// <summary>A round icon button.</summary>
    Round,
    /// <summary>A round icon button with its caption printed underneath (dashboard quick actions).</summary>
    Action,
    /// <summary>A module in the sidebar.</summary>
    Nav,
    /// <summary>One option of a segmented switcher.</summary>
    Segment,
    /// <summary>The "?" button that opens a page's instructions.</summary>
    Help,
    Text,
    /// <summary>A page title: display face with a light embossed edge.</summary>
    Title,
    /// <summary>A small uppercase label in dark sage.</summary>
    Eyebrow,
    /// <summary>Initials in a raised circle.</summary>
    Avatar,
    /// <summary>The belt mark on its green tile.</summary>
    Brand,
    /// <summary>A neutral status or count chip (sand inlay).</summary>
    Chip,
    Check,
    Input,
    /// <summary>A button that reads as a field: a carved well with an icon and its text (the date-range filter).</summary>
    Field,
    /// <summary>A plain panel carved into the card under it (the payment counter's amount due).</summary>
    Carved,
    Grid,
    Tabs
}

/// <summary>The event handlers the skin has attached to a control, so a later role change adds only what is missing.</summary>
[Flags]
internal enum SkinHooks
{
    None = 0,
    Container = 1,
    Button = 2,
    Check = 4,
    Label = 8,
    Input = 16,
    Field = 32,
    Moves = 64,
    Visible = 128,
    OwnSize = 256
}

/// <summary>Per-control skin state (role, icon, badge, toggle and pointer state, input well).</summary>
internal sealed class SkinState
{
    public Role Role;
    public bool Styled;
    public bool Hooked;
    public SkinHooks Hooks;
    public string? Icon;
    public string? Badge;
    /// <summary>Toggled on: the current module, the selected tab, an open help panel.</summary>
    public bool Pressed;
    /// <summary>Round and quick-action buttons: dark primary face.</summary>
    public bool Primary;
    /// <summary>Chips: attention tint (overdue, denied).</summary>
    public bool Attention;
    public bool Hover;
    public bool Down;
    /// <summary>Buttons: how far in they are, 0 (raised) to 1 (pressed); eased by <see cref="Motion.Press"/>.</summary>
    public float Press;
    /// <summary>Inputs: where the carved well sits around the control.</summary>
    public Padding Well;
    public bool WellSet;
    /// <summary>Eyebrow labels that size themselves (they were AutoSize in the designer).</summary>
    public bool OwnSize;
    /// <summary>Last area invalidated for this control's shadow or well, in its owner's coordinates.</summary>
    public Rectangle Last;
    /// <summary>Owners: the controls whose shadows and wells this owner paints.</summary>
    public List<Control>? Decorated;
    public int Version = -1;
    /// <summary>A scrolling panel whose scroll steps repaint at once (<see cref="ScrollPaint"/>).</summary>
    public bool ScrollPaint;
}

/// <summary>
/// The neumorphic skin, applied at run time so the designer files stay plain WinForms controls.
///
/// How it paints: a window (or a raised card) "owns" the surface under it. The owner paints the
/// shadows of every raised control on it and the carved wells of its input fields, through any plain
/// layout panels in between, so a shadow can cross the edge of the panel holding its control. Layout
/// panels, tab pages and the controls' own backgrounds repaint the owner's scene for their own area
/// (<see cref="Backdrop"/>), then draw themselves on top.
/// </summary>
internal static class Skin
{
    public static bool On => Look.Current.Skinned;

    private static Look L => Look.Current;
    private static readonly ConditionalWeakTable<Control, SkinState> States = new();
    private static int _version;

    public static SkinState State(Control c) => States.GetValue(c, _ => new SkinState());

    private static SkinState? Peek(Control c) => States.TryGetValue(c, out var s) ? s : null;

    public static float Scale(Control c) => c.DeviceDpi / 96f;

    public static int Px(Control c, float px) => (int)Math.Round(px * Scale(c), MidpointRounding.AwayFromZero);

    // ---- Public API ------------------------------------------------------------------------

    /// <summary>Skins the form when it loads. Call right after InitializeComponent.</summary>
    public static void Attach(Form form)
    {
        if (!On) return;
        form.Load += (_, _) => Apply(form);
        // At night the title bar is dark from the first frame (by day Windows draws it, as before).
        form.HandleCreated += (_, _) => { if (L.Dark) NativeTheme.Frame(form); };
        Motion.Present(form);
    }

    /// <summary>Skins <paramref name="root"/> and everything in it, now and as controls are added.</summary>
    public static void Apply(Control root)
    {
        if (!On) return;
        Walk(root);
        _version++;
        root.Invalidate(true);
    }

    /// <summary>Gives a control an explicit role (before or after the skin is applied).</summary>
    public static T SetRole<T>(T c, Role role) where T : Control
    {
        var st = State(c);
        if (st.Role == role) return c;
        st.Role = role;
        if (On && st.Styled)
        {
            st.Styled = false;
            Style(c, st);
            Hook(c, st);   // adds the handlers the new role needs (a label that becomes an eyebrow gets its painter)
            _version++;
            c.Invalidate();
            InvalidateDecoration(c);
        }
        return c;
    }

    public static void Icon(Control c, string? icon)
    {
        State(c).Icon = icon;
        c.Invalidate();
    }

    public static void Badge(Control c, string? text)
    {
        var st = State(c);
        if (st.Badge == text) return;
        st.Badge = text;
        c.Invalidate();
    }

    /// <summary>Toggles a control on or off (current module, selected tab, open help).</summary>
    public static void Pressed(Control c, bool pressed)
    {
        var st = State(c);
        if (st.Pressed == pressed) return;
        st.Pressed = pressed;
        c.Invalidate();
        InvalidateDecoration(c);
    }

    public static void Attention(Control c, bool attention)
    {
        var st = State(c);
        if (st.Attention == attention) return;
        st.Attention = attention;
        c.Invalidate();
    }

    /// <summary>Pointer over a control that lifts on hover (dashboard cards).</summary>
    public static void Hover(Control c, bool hover) => Pointer(c, hover, down: null);

    /// <summary>A round or quick-action button with the dark primary face.</summary>
    public static void PrimaryFace(Control c, bool primary = true)
    {
        State(c).Primary = primary;
        c.Invalidate();
    }

    // ---- Walking and styling -----------------------------------------------------------------

    private static void Walk(Control c)
    {
        var st = State(c);
        if (st.Role == Role.Skip) return;
        if (st.Role == Role.Auto) st.Role = Detect(c);
        if (!st.Styled) Style(c, st);
        if (!st.Hooked) Hook(c, st);
        if (st.Role is Role.Input or Role.Grid or Role.Skip or Role.Check) return;   // their parts are not ours
        foreach (var child in c.Controls.Cast<Control>().ToArray()) Walk(child);
    }

    private static Role Detect(Control c) => c switch
    {
        Form => Role.Surface,
        TabControl => Role.Tabs,
        TabPage => Role.Layout,
        DataGridView => Role.Grid,
        GroupBox => Role.Card,
        Panel { BorderStyle: not BorderStyle.None } => Role.Card,
        Panel or UserControl or SplitContainer or SplitterPanel => Role.Layout,
        Button => Role.Button,
        CheckBox or RadioButton => Role.Check,
        Label { BorderStyle: not BorderStyle.None } => Role.Chip,
        Label => Role.Text,
        TextBox or ComboBox or NumericUpDown or DateTimePicker or ListBox => Role.Input,
        _ => Role.Skip
    };

    private static bool IsContainer(Role role) => role is Role.Surface or Role.Layout or Role.Card or Role.Track or Role.Carved;

    private static bool IsOwnerRole(Role role) => role is Role.Surface or Role.Card or Role.Track;

    private static bool IsButtonRole(Role role) =>
        role is Role.Button or Role.Primary or Role.Danger or Role.Round or Role.Action or Role.Nav or Role.Segment or Role.Help or Role.Field;

    private static void Style(Control c, SkinState st)
    {
        st.Styled = true;
        if (L.Dark) Night(c);
        switch (st.Role)
        {
            case Role.Surface or Role.Layout or Role.Card or Role.Track or Role.Carved:
                if (c is Panel { BorderStyle: not BorderStyle.None } panel) panel.BorderStyle = BorderStyle.None;
                if (c is TabPage page) page.UseVisualStyleBackColor = false;
                c.BackColor = L.Surface;
                c.ForeColor = L.Ink;
                Buffer(c);
                break;
            case Role.Tabs:
                TabStrip.Auto((TabControl)c);
                break;
            case Role.Grid:
                GridSkin.Apply((DataGridView)c);
                break;
            case Role.Check:
                c.BackColor = Color.Transparent;
                c.ForeColor = L.Ink;
                if (!SkinFonts.IsSkinFont(c.Font)) c.Font = SkinFonts.Ui(Size(c.Font) * 0.945f);
                break;
            case Role.Input:
                Inputs.Style(c, st);
                break;
            case Role.Text or Role.Title or Role.Eyebrow or Role.Avatar or Role.Brand or Role.Chip:
                StyleLabel(c, st);
                break;
            default:
                if (IsButtonRole(st.Role) && c is ButtonBase button) StyleButton(button, st);
                break;
        }
    }

    private static float Size(Font f) => f.SizeInPoints;

    /// <summary>Dark scroll bars for a control skinned at night (a switch later goes through <see cref="ThemeSwitch"/>).</summary>
    private static void Night(Control c)
    {
        if (c is DataGridView grid)
            foreach (var bar in grid.Controls.OfType<ScrollBar>()) NativeTheme.ScrollBars(bar);
        else if (NativeTheme.Scrolls(c)) NativeTheme.ScrollBars(c);
    }

    private static void StyleButton(ButtonBase b, SkinState st)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = L.Surface;
        b.FlatAppearance.MouseDownBackColor = L.Surface;
        b.UseVisualStyleBackColor = false;
        b.BackColor = L.Surface;
        b.Cursor = Cursors.Hand;
        if (st.Role == Role.Field)
        {
            // Text and colour stay the screen's (a set range in ink, "Any date" muted); the well is carved by the owner.
            if (!SkinFonts.IsSkinFont(b.Font)) b.Font = SkinFonts.Records(Math.Min(Size(b.Font), 10f));
            int x = Px(b, 3), y = Px(b, 2);
            st.Well = new Padding(x, y, x, y);
            st.WellSet = true;
            return;
        }
        b.ForeColor = st.Role == Role.Primary ? L.Paper : st.Role == Role.Danger ? L.ClayInk : L.Ink;
        if (!SkinFonts.IsSkinFont(b.Font)) b.Font = SkinFonts.Ui(Size(b.Font) * 0.94f, UiWeight.SemiBold);
    }

    private static void StyleLabel(Control c, SkinState st)
    {
        c.BackColor = Color.Transparent;
        var pt = Size(c.Font);
        switch (st.Role)
        {
            case Role.Title:
                if (!SkinFonts.IsSkinFont(c.Font)) c.Font = SkinFonts.Title(pt * 0.94f);
                c.ForeColor = L.Ink;
                break;
            case Role.Eyebrow:
                if (!SkinFonts.IsSkinFont(c.Font)) c.Font = SkinFonts.Ui(Math.Max(7.5f, Math.Min(pt, 8.5f)) * 0.94f, UiWeight.ExtraBold);
                c.ForeColor = L.Eyebrow;
                if (c is Label { AutoSize: true } eyebrow)
                {
                    st.OwnSize = true;
                    eyebrow.AutoSize = false;
                    SizeEyebrow(eyebrow);
                }
                break;
            case Role.Avatar:
                c.Font = SkinFonts.Ui(9f, UiWeight.ExtraBold);
                c.ForeColor = L.Ink;
                break;
            case Role.Chip:
                if (c is Label { BorderStyle: not BorderStyle.None } bordered) bordered.BorderStyle = BorderStyle.None;
                c.Font = SkinFonts.Records(Math.Min(pt, 8.25f), bold: true);
                c.ForeColor = L.ChipInk;
                break;
            case Role.Brand:
                break;
            default:
                if (!SkinFonts.IsSkinFont(c.Font))
                    c.Font = c.Font.Bold
                        ? pt >= 14 ? SkinFonts.Title(pt * 0.94f) : SkinFonts.Ui(pt * 0.94f, UiWeight.ExtraBold)
                        : SkinFonts.Ui(pt * 0.945f);   // Bricolage is wider than Segoe UI: keep designed layouts
                c.ForeColor = LabelInk(c.ForeColor);
                if (c is LinkLabel link)
                {
                    link.LinkColor = L.Eyebrow;
                    link.VisitedLinkColor = L.Eyebrow;
                    link.ActiveLinkColor = L.Ink;
                }
                break;
        }
    }

    /// <summary>The old dark brand green: designer labels in it are field captions, printed in dark sage like the eyebrows.</summary>
    internal static readonly Color FieldCaption = Color.FromArgb(13, 79, 70);

    /// <summary>The designer's text colours, translated: reds and ambers to clay, greys to muted, the rest to ink.</summary>
    private static Color LabelInk(Color c)
    {
        if (c.IsEmpty || c == SystemColors.ControlText) return L.Ink;
        if (c.ToArgb() == FieldCaption.ToArgb()) return L.Eyebrow;   // field captions (the payment counter)
        if (c.R > c.G + 45 && c.R > c.B + 45) return L.ClayInk;
        var lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255;
        if (lum > 0.75) return L.Ink;   // white text from the old dark bars
        return lum > 0.3 ? L.Ink2 : L.Ink;
    }

    private static void Buffer(Control c)
    {
        var setStyle = typeof(Control).GetMethod("SetStyle", BindingFlags.Instance | BindingFlags.NonPublic)!;
        setStyle.Invoke(c, [ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true]);
    }

    private static bool IsPaintedLabel(Role role) => role is Role.Title or Role.Eyebrow or Role.Avatar or Role.Brand or Role.Chip;

    /// <summary>
    /// Attaches the handlers the control's current role needs. Each kind is attached once, so this runs
    /// again safely when <see cref="SetRole"/> changes the role after the skin first went through the screen.
    /// </summary>
    private static void Hook(Control c, SkinState st)
    {
        st.Hooked = true;
        bool Once(SkinHooks part)
        {
            if ((st.Hooks & part) != 0) return false;
            st.Hooks |= part;
            return true;
        }

        if (IsContainer(st.Role))
        {
            if (c is ScrollableControl { AutoScroll: true } scrolling) ScrollPaint.Attach(scrolling);
            if (Once(SkinHooks.Container))
            {
                c.Paint += (_, e) => Backdrop(c, e.Graphics, e.ClipRectangle);
                c.ControlAdded += (_, e) =>
                {
                    if (e.Control is null) return;
                    Walk(e.Control);
                    _version++;
                    InvalidateDecoration(e.Control);
                };
                c.ControlRemoved += (_, e) =>
                {
                    _version++;
                    if (e.Control is not null && Peek(e.Control) is { Last.IsEmpty: false } gone && Owner(c) is { } owner)
                        owner.Invalidate(gone.Last, true);
                };
            }
        }
        else if (IsButtonRole(st.Role))
        {
            if (Once(SkinHooks.Button))
            {
                c.Paint += (_, e) => Painters.PaintButton((ButtonBase)c, State(c), e.Graphics);
                c.MouseEnter += (_, _) => Pointer(c, hover: true, down: null);
                c.MouseLeave += (_, _) => Pointer(c, hover: false, down: false);
                c.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) Pointer(c, hover: null, down: true); };
                c.MouseUp += (_, _) => Pointer(c, hover: null, down: false);
                c.LostFocus += (_, _) => Pointer(c, hover: null, down: false);
                c.GotFocus += (_, _) => c.Invalidate();
                c.EnabledChanged += (_, _) => { Pointer(c, hover: false, down: false); InvalidateDecoration(c); };
                c.TextChanged += (_, _) => c.Invalidate();
            }
            if (st.Role == Role.Field && Once(SkinHooks.Field))
            {
                // The focus rim is drawn in the well, which the owner paints.
                c.GotFocus += (_, _) => InvalidateDecoration(c);
                c.LostFocus += (_, _) => InvalidateDecoration(c);
            }
        }
        else if (st.Role == Role.Check)
        {
            if (Once(SkinHooks.Check)) c.Paint += (_, e) => Painters.PaintCheck((ButtonBase)c, e.Graphics);
        }
        else if (IsPaintedLabel(st.Role))
        {
            // The role is read when painting: a label switched back to plain text keeps its own painting.
            if (Once(SkinHooks.Label)) c.Paint += (_, e) => { if (IsPaintedLabel(State(c).Role)) Painters.PaintLabel(c, State(c), e.Graphics); };
            if (st.OwnSize && Once(SkinHooks.OwnSize)) c.TextChanged += (_, _) => { if (State(c).OwnSize) SizeEyebrow((Label)c); };
        }
        else if (st.Role == Role.Input)
        {
            if (Once(SkinHooks.Input))
            {
                c.GotFocus += (_, _) => InvalidateDecoration(c);
                c.LostFocus += (_, _) => InvalidateDecoration(c);
                c.EnabledChanged += (_, _) => InvalidateDecoration(c);
            }
        }

        if (HasDecoration(st.Role) && Once(SkinHooks.Moves))
        {
            c.LocationChanged += (_, _) => InvalidateDecoration(c);
            c.SizeChanged += (_, _) => InvalidateDecoration(c);
        }
        if (Once(SkinHooks.Visible))
            c.VisibleChanged += (_, _) =>
            {
                _version++;
                if (HasDecoration(State(c).Role) || IsContainer(State(c).Role)) InvalidateDecoration(c);
            };
    }

    private static void Pointer(Control c, bool? hover, bool? down)
    {
        var st = State(c);
        var changed = false;
        if (hover is { } h && st.Hover != h) { st.Hover = h; changed = true; }
        if (down is { } d && st.Down != d)
        {
            st.Down = d;
            changed = true;
            Motion.Press(c, st, d);
        }
        if (!changed) return;
        c.Invalidate();
        InvalidateDecoration(c);
    }

    internal static void SizeEyebrow(Label label)
    {
        var size = Painters.SpacedSize(label.Text.ToUpperInvariant(), label.Font, Painters.EyebrowSpacing(label));
        label.Size = new Size(size.Width + 2, Math.Max(size.Height, label.Font.Height) + 2);
    }

    // ---- Painting the surface ----------------------------------------------------------------

    /// <summary>
    /// Paints what shows behind <paramref name="c"/>'s own content, within <paramref name="clip"/>
    /// (in <paramref name="c"/>'s coordinates): the owner's surface or a card's face, with the shadows
    /// and input wells that land there.
    /// </summary>
    public static void Backdrop(Control c, Graphics g, Rectangle clip)
    {
        var st = Peek(c);
        var root = IsRoot(c);
        if (root)
        {
            using var surface = new SolidBrush(L.Surface);
            g.FillRectangle(surface, clip);
        }
        else
        {
            // Plain panels in between paint nothing of their own: go straight to the nearest one that does
            // (a card, a carved area, an owner of shadows, or the window), in one step (2026-11-30, speed).
            var offset = c.Location;
            var target = c.Parent!;
            while (!IsRoot(target) && (Peek(target) is not { } ts || !PaintsBehind(ts)))
            {
                offset.Offset(target.Left, target.Top);
                target = target.Parent!;
            }
            var saved = g.Save();
            g.TranslateTransform(-offset.X, -offset.Y);
            var targetClip = new Rectangle(clip.X + offset.X, clip.Y + offset.Y, clip.Width, clip.Height);
            g.SetClip(targetClip, CombineMode.Intersect);
            Backdrop(target, g, targetClip);
            g.Restore(saved);
        }
        if (st is { Role: Role.Card or Role.Track }) Painters.Face(c, st, g);
        else if (st is { Role: Role.Carved }) Painters.Carved(c, g);
        if (root || st is not null && IsOwnerRole(st.Role)) DrawDecorations(c, g, clip);
    }

    /// <summary>The window's own surface starts here (no skinned parent behind it).</summary>
    private static bool IsRoot(Control c) => c is Form || c.Parent is null || Peek(c.Parent) is not { Role: not Role.Skip };

    /// <summary>Paints something behind its children: a face, a carved area, or the shadows it owns.</summary>
    private static bool PaintsBehind(SkinState st) => st.Role is Role.Card or Role.Track or Role.Carved || IsOwnerRole(st.Role);

    private static bool HasDecoration(Role role) =>
        role is Role.Card or Role.Track or Role.Button or Role.Primary or Role.Danger or Role.Round or Role.Action
            or Role.Help or Role.Avatar or Role.Brand or Role.Input or Role.Field or Role.Nav or Role.Segment;

    /// <summary>The shadow or well a control casts on its owner: shape (in the control's coordinates), radius, kind.</summary>
    internal readonly record struct Decoration(Rectangle Shape, float Radius, IReadOnlyList<Shade> Shades, bool Well);

    internal static Decoration? DecorationOf(Control c, SkinState st)
    {
        var s = Scale(c);
        var full = new Rectangle(Point.Empty, c.Size);
        switch (st.Role)
        {
            case Role.Card:
                return new Decoration(full, Painters.CardRadius(c), st.Hover ? L.RaiseHover : L.RaiseSm, false);
            case Role.Track:
                return L.TrackRaised ? new Decoration(full, c.Height / 2f, L.RaiseSm, false) : null;
            case Role.Button or Role.Primary or Role.Danger:
                // The shadow fades as the button goes in (gone when fully pressed).
                if (!c.Enabled || st.Press >= 0.999f) return null;
                return new Decoration(full, c.Height / 2f, Painters.Faded(st.Hover ? L.RaiseHover : L.RaiseSm, 1 - st.Press), false);
            case Role.Round or Role.Help:
            {
                if (!c.Enabled || st.Pressed || st.Press >= 0.999f) return null;
                var d = Math.Min(c.Width, c.Height);
                var circle = new Rectangle((c.Width - d) / 2, (c.Height - d) / 2, d, d);
                return new Decoration(circle, d / 2f, Painters.Faded(st.Hover ? L.RaiseHover : L.RaiseSm, 1 - st.Press), false);
            }
            case Role.Action:
            {
                if (!c.Enabled || st.Press >= 0.999f) return null;
                var circle = Painters.ActionCircle(c);
                return new Decoration(circle, circle.Width / 2f, Painters.Faded(st.Hover ? L.RaiseHover : L.RaiseSm, 1 - st.Press), false);
            }
            case Role.Avatar:
            {
                var d = Math.Min(c.Width, c.Height);
                return new Decoration(new Rectangle((c.Width - d) / 2, (c.Height - d) / 2, d, d), d / 2f, L.RaiseSm, false);
            }
            case Role.Brand:
                return L.LogoTile ? new Decoration(full, 11 * s, L.RaiseSm, false) : null;
            case Role.Nav or Role.Segment:
                return L.Selection == SelectionStyle.Raised && st.Pressed
                    ? new Decoration(full, st.Role == Role.Nav ? 14 * s : c.Height / 2f, L.RaiseSm, false)
                    : null;
            case Role.Input or Role.Field:
            {
                var w = st.Well;
                var well = new Rectangle(-w.Left, -w.Top, c.Width + w.Horizontal, c.Height + w.Vertical);
                return new Decoration(well, Math.Min(12 * s, well.Height / 2f), L.InsetSm, true);
            }
            default:
                return null;
        }
    }

    private static void DrawDecorations(Control owner, Graphics g, Rectangle clip)
    {
        var st = State(owner);
        if (st.Decorated is null || st.Version != _version)
        {
            st.Decorated = new List<Control>();
            Collect(owner, st.Decorated);
            st.Decorated.Reverse();   // paint back to front
            st.Version = _version;
        }
        var s = Scale(owner);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (var d in st.Decorated)
        {
            if (d.IsDisposed || !d.Visible) continue;
            var dst = Peek(d);
            if (dst is null || DecorationOf(d, dst) is not { } deco) continue;
            if (!Locate(owner, d, out var offset, out var visible)) continue;
            var shape = deco.Shape;
            shape.Offset(offset);
            var reach = deco.Well ? 2 : Depth.Reach(deco.Shades, s);
            var area = Rectangle.Inflate(shape, reach, reach);
            dst.Last = area;
            // A card's shadow lies around it: where the card's solid face covers all that is repainted, it can't show.
            if (!deco.Well && dst.Role == Role.Card && Covers(shape, deco.Radius, clip)) continue;
            if (!area.IntersectsWith(clip)) continue;
            var saved = g.Save();
            if (visible is { } limit) g.SetClip(limit, CombineMode.Intersect);
            if (deco.Well) Painters.Well(d, g, shape, deco.Radius);
            else
            {
                // A card's solid face covers its own middle: only the ring around it needs the shadow
                // (drawing a big card's shadow under the card cost more than everything else together).
                if (dst.Role == Role.Card)
                {
                    var r = (int)Math.Ceiling(deco.Radius) + 1;
                    var middle = Rectangle.Inflate(shape, -r, -r);
                    if (middle.Width > 0 && middle.Height > 0) g.SetClip(middle, CombineMode.Exclude);
                }
                Depth.Outer(g, shape, deco.Radius, deco.Shades, s);
            }
            g.Restore(saved);
        }
        g.SmoothingMode = smoothing;
    }

    /// <summary>True when <paramref name="clip"/> lies inside the solid part of the rounded <paramref name="shape"/>.</summary>
    private static bool Covers(Rectangle shape, float radius, Rectangle clip)
    {
        var r = (int)Math.Ceiling(radius) + 1;
        return Rectangle.Inflate(shape, -1, -r).Contains(clip) || Rectangle.Inflate(shape, -r, -1).Contains(clip);
    }

    private static void Collect(Control parent, List<Control> into)
    {
        foreach (Control child in parent.Controls)
        {
            var st = Peek(child);
            if (st is null || st.Role == Role.Skip) continue;
            if (HasDecoration(st.Role)) into.Add(child);
            if (IsContainer(st.Role) && !IsOwnerRole(st.Role) || st.Role == Role.Tabs) Collect(child, into);
        }
    }

    /// <summary>
    /// Where <paramref name="d"/> sits in <paramref name="owner"/>'s coordinates, and the area it can be
    /// seen in when a scrolling panel between them clips it.
    /// </summary>
    private static bool Locate(Control owner, Control d, out Point offset, out Rectangle? visible)
    {
        offset = d.Location;
        visible = null;
        var p = d.Parent;
        while (p is not null && p != owner)
        {
            if (p is ScrollableControl { AutoScroll: true })
            {
                var view = new Rectangle(Point.Empty, p.ClientSize);
                if (visible is { } v)
                {
                    v.Intersect(view);
                    visible = v;
                }
                else visible = view;
            }
            offset.Offset(p.Left, p.Top);
            if (visible is { } moved)
            {
                moved.Offset(p.Left, p.Top);
                visible = moved;
            }
            p = p.Parent;
        }
        return p == owner;
    }

    private static Control? Owner(Control c)
    {
        var p = c.Parent;
        while (p is not null)
        {
            var st = Peek(p);
            if (st is null || st.Role == Role.Skip) return p;
            if (IsOwnerRole(st.Role) || p.Parent is null || Peek(p.Parent) is not { Role: not Role.Skip }) return p;
            p = p.Parent;
        }
        return null;
    }

    /// <summary>Repaints the area around a control's shadow or well (its old and new place).</summary>
    public static void InvalidateDecoration(Control c)
    {
        if (!On || Owner(c) is not { } owner) return;
        var st = Peek(c);
        if (st is not null && !st.Last.IsEmpty) owner.Invalidate(st.Last, true);
        if (st is null || DecorationOf(c, st) is not { } deco || !Locate(owner, c, out var offset, out _))
        {
            c.Invalidate();
            return;
        }
        var shape = deco.Shape;
        shape.Offset(offset);
        var reach = deco.Well ? 2 : Math.Max(Depth.Reach(L.RaiseHover, Scale(c)), Depth.Reach(deco.Shades, Scale(c)));
        var area = Rectangle.Inflate(shape, reach, reach);
        st.Last = area;
        owner.Invalidate(area, true);
    }
}
