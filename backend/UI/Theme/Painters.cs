using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;

namespace NTA_CRMS.UI.Theme;

/// <summary>How each kind of skinned control draws itself (after <see cref="Skin.Backdrop"/> painted what is behind it).</summary>
internal static class Painters
{
    private static Look L => Look.Current;

    private const TextFormatFlags Line = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;

    private static readonly PropertyInfo FocusCues = typeof(Control).GetProperty("ShowFocusCues", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly PropertyInfo KeyboardCues = typeof(Control).GetProperty("ShowKeyboardCues", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Mnemonic underlines show only after Alt is pressed, as in standard Windows controls.</summary>
    private static TextFormatFlags Prefix(Control c) => KeyboardCues.GetValue(c) is true ? 0 : TextFormatFlags.HidePrefix;

    /// <summary>
    /// For the UI probe's fit check: told about every text a painter could not show whole (the control, the
    /// whole text, and "shortened" when it ends in "…" or "tight" when it fits only by giving up its side room).
    /// Null in the app, where nothing extra is measured.
    /// </summary>
    internal static Action<Control, string, string>? Misfit = null;

    /// <summary>For the fit check: reports <paramref name="text"/> when it needs more than <paramref name="room"/> pixels.</summary>
    internal static void Fits(Control c, Graphics g, string text, Font font, int room)
    {
        if (Misfit is null || text.Length == 0) return;
        var width = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        if (width > room) Misfit(c, text, "shortened");
    }

    // ---- Surfaces --------------------------------------------------------------------------

    public static float CardRadius(Control c) => 18 * Skin.Scale(c);

    /// <summary>A card's or track's face (the parent's scene is already painted behind its corners).</summary>
    public static void Face(Control c, SkinState st, Graphics g)
    {
        var s = Skin.Scale(c);
        var rect = new Rectangle(0, 0, c.Width, c.Height);
        if (st.Role == Role.Track)
        {
            var pill = c.Height / 2f;
            if (L.TrackRaised)
            {
                Depth.Face(g, rect, pill, L.FaceA, L.FaceB);
                Depth.Inner(g, rect, pill, L.BevelShades, s);
            }
            else
            {
                Fill(g, rect, pill, L.Surface);
                Depth.Inner(g, rect, pill, L.InsetSm, s);
            }
            return;
        }
        var radius = CardRadius(c);
        if (HoldsTable(c)) Depth.Face(g, rect, radius, L.Surface, L.Surface);
        else if (c.Width * c.Height > 120_000 * s * s) Depth.Face(g, rect, radius, L.FaceLgA, L.FaceLgB, 160);
        else Depth.Face(g, rect, radius, L.FaceA, L.FaceB);
        Depth.Inner(g, rect, radius, L.BevelShades, s);
        if (c is GroupBox { Text.Length: > 0 } box)
        {
            // Painted with GDI+: this also runs when a transparent child repaints the box behind itself,
            // and Windows' text drawing loses the child's offset there (the caption would land on the child).
            var font = SkinFonts.Ui(7.5f, UiWeight.ExtraBold);
            SpacedPlus(g, Mnemonic(box.Text).ToUpperInvariant(), font, new PointF(16 * s, 5 * s), L.Eyebrow, EyebrowSpacing(font, c.DeviceDpi));
        }
    }

    /// <summary>Designer text with mnemonics as shown: "&&" is an ampersand, a single "&" marks a shortcut key.</summary>
    public static string Mnemonic(string text) => text.Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&");

    /// <summary>Spaced capitals drawn with GDI+ (safe in any painting context).</summary>
    private static void SpacedPlus(Graphics g, string text, Font font, PointF origin, Color ink, float spacing)
    {
        using var brush = new SolidBrush(ink);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        var hint = g.TextRenderingHint;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var x = origin.X;
        foreach (var ch in text)
        {
            var piece = ch.ToString();
            g.DrawString(piece, font, brush, x, origin.Y, format);
            x += g.MeasureString(piece, font, PointF.Empty, format).Width + spacing;
        }
        g.TextRenderingHint = hint;
    }

    /// <summary>Cards holding a table get a flat face, so the table's own background matches it.</summary>
    private static bool HoldsTable(Control c)
    {
        foreach (Control child in c.Controls)
        {
            if (child is DataGridView) return true;
            if (child is not (Button or Label or TextBoxBase) && Skin.State(child).Role != Role.Card && HoldsTable(child)) return true;
        }
        return false;
    }

    /// <summary>The carved well an input sits in.</summary>
    public static void Well(Control input, Graphics g, Rectangle shape, float radius)
    {
        var s = Skin.Scale(input);
        Fill(g, shape, radius, input.Enabled ? L.Surface : Look.Mix(L.Floor, L.Surface, 0.5));
        Depth.Inner(g, shape, radius, L.Well, s);
        if (Skin.State(input).Icon is { } icon && Icons.Exists(icon) && input is TextBoxBase)
        {
            var size = 16 * s;
            Icons.Draw(g, icon, new RectangleF(shape.X + 11 * s, shape.Y + (shape.Height - size) / 2f, size, size), L.Ink2);
        }
        if (input.ContainsFocus && input.Enabled)
        {
            using var pen = new Pen(Look.Alpha(L.Sage, 0.75), 1.5f * s);
            using var rim = Depth.Round(RectangleF.Inflate(shape, -0.75f * s, -0.75f * s), Math.Max(0, radius - 0.75f * s));
            g.DrawPath(pen, rim);
        }
    }

    public static void Fill(Graphics g, RectangleF rect, float radius, Color color)
    {
        if (color.A == 0) return;
        using var path = Depth.Round(rect, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    /// <summary>A carved selection (version 3: sage; version 2: neutral; version 1: a raised face).</summary>
    public static void Selection(Graphics g, Rectangle rect, float radius, float s)
    {
        if (L.Selection == SelectionStyle.Raised)
        {
            Depth.Face(g, rect, radius, L.FaceA, L.FaceB);
            return;
        }
        Depth.Face(g, rect, radius, L.SelA, L.SelB);
        Depth.Inner(g, rect, radius, L.SelShade, s);
    }

    // ---- Buttons ---------------------------------------------------------------------------

    public static void PaintButton(ButtonBase b, SkinState st, Graphics g)
    {
        var s = Skin.Scale(b);
        Skin.Backdrop(b, g, new Rectangle(Point.Empty, b.Size));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        switch (st.Role)
        {
            case Role.Nav:
                Nav(b, st, g, s);
                break;
            case Role.Segment:
                Segment(b, st, g, s);
                break;
            case Role.Field:
                Field(b, st, g, s);
                break;
            case Role.Round or Role.Help:
                Round(b, st, g, s, Circle(b));
                break;
            case Role.Action:
                Round(b, st, g, s, ActionCircle(b));
                var caption = new Rectangle(0, ActionCircle(b).Bottom + (int)(5 * s), b.Width, b.Height);
                var ink = b.Enabled ? st.Hover ? L.Ink : L.Ink2 : Unavailable;
                Fits(b, g, b.Text, SkinFonts.Ui(8.25f, UiWeight.SemiBold), caption.Width);
                TextRenderer.DrawText(g, b.Text, SkinFonts.Ui(8.25f, UiWeight.SemiBold), caption, ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                break;
            default:
                Pill(b, st, g, s);
                break;
        }
    }

    private static Rectangle Circle(Control c)
    {
        var d = Math.Min(c.Width, c.Height);
        return new Rectangle((c.Width - d) / 2, (c.Height - d) / 2, d, d);
    }

    public static Rectangle ActionCircle(Control c)
    {
        var d = Math.Min((int)Math.Round(46 * Skin.Scale(c)), Math.Min(c.Width, c.Height));
        return new Rectangle((c.Width - d) / 2, 0, d, d);
    }

    /// <summary>A primary button's pressed shading.</summary>
    private static readonly Shade[] PrimaryPressed = [new Shade(2, 2, 6, Look.Alpha(Color.Black, 0.35))];

    /// <summary>How far a button is pressed in (0 raised, 1 pressed); a disabled button is never pressed.</summary>
    private static float PressOf(ButtonBase b, SkinState st) => b.Enabled ? Math.Clamp(st.Press, 0f, 1f) : 0f;

    /// <summary>
    /// Shades at a fraction of their strength, in eighths, so each step is made once (the shadow
    /// pictures are kept by their colours).
    /// </summary>
    internal static IReadOnlyList<Shade> Faded(IReadOnlyList<Shade> shades, float strength)
    {
        var step = (int)Math.Round(Math.Clamp(strength, 0f, 1f) * 8);
        if (step >= 8) return shades;
        if (FadedShades.TryGetValue((shades, step), out var faded)) return faded;
        faded = shades.Select(x => x with { Color = Color.FromArgb(x.Color.A * step / 8, x.Color) }).ToArray();
        FadedShades[(shades, step)] = faded;
        return faded;
    }

    private static readonly Dictionary<(IReadOnlyList<Shade>, int), Shade[]> FadedShades = new();

    private static Color Fade(Color c, float strength) => Color.FromArgb((int)Math.Round(c.A * Math.Clamp(strength, 0f, 1f)), c);

    /// <summary>
    /// Text and icons of a control that can't be used now: muted but crisp (3.5:1 by day, 6:1 at night).
    /// 2026-12-07 (Angga: buttons looked "faded or blurred"): a disabled button used to wash its face with the
    /// surface and mix its text into it, leaving 1.9:1 on a dark button (Save payment, Use photo) and 2-2.4:1 elsewhere.
    /// </summary>
    internal static Color Unavailable => Look.Mix(L.Ink2, L.Floor, 0.85);   // Mix keeps 85% of the first colour

    /// <summary>The smallest text (in points) that keeps the letterpress edge; smaller text is drawn plain.</summary>
    internal const float EmbossFrom = 12f;

    /// <summary>A button that can't be used now: a flat shape lightly carved into the surface, the same for every kind.</summary>
    private static void UnavailableFace(Graphics g, Rectangle shape, float radius, float s)
    {
        Fill(g, shape, radius, L.Floor);
        Depth.Inner(g, shape, radius, Faded(L.InsetSm, 0.5f), s);
    }

    private static void Pill(ButtonBase b, SkinState st, Graphics g, float s)
    {
        var rect = new Rectangle(0, 0, b.Width, b.Height);
        var radius = b.Height / 2f;
        if (!b.Enabled)
        {
            UnavailableFace(g, rect, radius, s);
            Content(g, b, st, rect, Unavailable, s);
            return;
        }
        var primary = st.Role == Role.Primary;
        // Pressing: the face sinks a little (about 3%) and the raised look eases into the carved one.
        var press = PressOf(b, st);
        var sink = (int)Math.Round(1.5f * s * press);
        var face = Rectangle.Inflate(rect, -sink, -sink);
        var faceRadius = face.Height / 2f;
        if (press < 1f)
        {
            if (primary)
            {
                Depth.Face(g, face, faceRadius, L.PrimaryA, L.PrimaryB);
                Depth.Inner(g, face, faceRadius, L.PrimaryInner, s);
            }
            else
            {
                Depth.Face(g, face, faceRadius, L.FaceA, L.FaceB);
                Depth.Inner(g, face, faceRadius, L.BevelShades, s);
            }
        }
        if (press > 0f)
        {
            if (primary)
            {
                Depth.Face(g, face, faceRadius, Fade(L.PrimaryB, press), Fade(L.PrimaryA, press));
                Depth.Inner(g, face, faceRadius, Faded(PrimaryPressed, press), s);
            }
            else
            {
                Fill(g, face, faceRadius, Fade(L.Floor, press));
                Depth.Inner(g, face, faceRadius, Faded(L.Carve, press), s);
            }
        }
        var ink = primary ? L.OnPrimary : st.Role == Role.Danger ? L.ClayInk : L.Ink;
        Content(g, b, st, rect, ink, s);
        FocusRing(b, g, rect, radius, s);
    }

    /// <summary>Icon, label and badge, centred as one group (or left-aligned for left-aligned buttons).</summary>
    private static void Content(Graphics g, ButtonBase b, SkinState st, Rectangle area, Color ink, float s)
    {
        var flags = Line | Prefix(b);
        if (b is Button { UseMnemonic: false }) flags |= TextFormatFlags.NoPrefix;
        var font = b.Font;
        var text = b.Text;
        var textWidth = text.Length > 0 ? TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue), flags).Width : 0;
        var hasIcon = Icons.Exists(st.Icon);
        // TextBeforeImage (set in the designer): the icon follows the label, as the chevron of a "More" menu button.
        var iconAfter = b.TextImageRelation == TextImageRelation.TextBeforeImage;
        // The cloud of Sync to cloud is drawn larger, so the button reads at a glance (Angga, 2026-11-30).
        var icon = hasIcon ? (int)Math.Round((iconAfter ? 16 : st.Icon == Icons.Sync ? 24 : 18) * s) : 0;
        var gap = (int)Math.Round(8 * s);
        var badgeFont = SkinFonts.Records(8f, bold: true);
        var badgeSize = Size.Empty;
        if (st.Badge is { Length: > 0 } badge)
        {
            var measured = TextRenderer.MeasureText(g, badge, badgeFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            badgeSize = new Size(Math.Max(measured.Width + (int)(12 * s), (int)(20 * s)), (int)Math.Round(20 * s));
        }
        var side = (int)Math.Round(Math.Max(14 * s, b.Padding.Left));
        var fixedPart = icon + (icon > 0 && textWidth > 0 ? gap : 0) + (badgeSize.Width > 0 ? gap + badgeSize.Width : 0);
        // Designer buttons were sized for the old, narrower face: give up side room before cutting the label.
        if (textWidth + fixedPart > area.Width - 2 * side) side = (int)Math.Round(Math.Max(6 * s, (area.Width - textWidth - fixedPart) / 2f));
        var room = area.Width - 2 * side;
        if (Misfit is not null && text.Length > 0)
        {
            if (textWidth > room - fixedPart) Misfit(b, text, "shortened");
            else if (side < 10 * s) Misfit(b, text, "tight");
        }
        textWidth = Math.Max(0, Math.Min(textWidth, room - fixedPart));
        var total = fixedPart + textWidth;
        var left = b.TextAlign is ContentAlignment.MiddleLeft or ContentAlignment.TopLeft or ContentAlignment.BottomLeft;
        var x = left ? area.X + side : area.X + (area.Width - total) / 2;
        if (icon > 0 && !iconAfter)
        {
            Icons.Draw(g, st.Icon!, new RectangleF(x, area.Y + (area.Height - icon) / 2f, icon, icon), ink);
            x += icon + (textWidth > 0 ? gap : 0);
        }
        if (textWidth > 0)
        {
            TextRenderer.DrawText(g, text, font, new Rectangle(x, area.Y, textWidth + 1, area.Height), ink, flags);
            x += textWidth;
        }
        if (icon > 0 && iconAfter)
        {
            x += textWidth > 0 ? (int)Math.Round(4 * s) : 0;
            Icons.Draw(g, st.Icon!, new RectangleF(x, area.Y + (area.Height - icon) / 2f, icon, icon), ink);
            x += icon;
        }
        if (badgeSize.Width > 0)
        {
            x += gap;
            var pill = new Rectangle(x, area.Y + (area.Height - badgeSize.Height) / 2, badgeSize.Width, badgeSize.Height);
            Depth.Face(g, pill, pill.Height / 2f, L.BadgeA, L.BadgeB);
            TextRenderer.DrawText(g, st.Badge, badgeFont, pill, L.Paper,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>A button that reads as a field: its icon and text over the well its owner carved for it.</summary>
    private static void Field(ButtonBase b, SkinState st, Graphics g, float s)
    {
        var x = (int)Math.Round(8 * s);
        var iconInk = !b.Enabled ? Unavailable : st.Hover || b.Focused ? L.Ink : L.Ink2;
        if (Icons.Exists(st.Icon))
        {
            var size = 16 * s;
            Icons.Draw(g, st.Icon!, new RectangleF(x, (b.Height - size) / 2f, size, size), iconInk);
            x += (int)Math.Round(size + 8 * s);
        }
        var ink = b.ForeColor == SystemColors.ControlText ? L.Ink2 : b.ForeColor;
        if (!b.Enabled) ink = Unavailable;
        Fits(b, g, b.Text, b.Font, Math.Max(0, b.Width - x - (int)(6 * s)));
        TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(x, 0, Math.Max(0, b.Width - x - (int)(6 * s)), b.Height), ink,
            Line | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }

    /// <summary>A box carved into its card, deeper than an input well (the payment counter's amount due).</summary>
    public static void Carved(Control c, Graphics g)
    {
        var s = Skin.Scale(c);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Depth.Inner(g, new Rectangle(0, 0, c.Width, c.Height), 16 * s, L.Inset, s);
        g.SmoothingMode = smoothing;
    }

    private static void Nav(ButtonBase b, SkinState st, Graphics g, float s)
    {
        var rect = new Rectangle(0, 0, b.Width, b.Height);
        var radius = 14 * s;
        var on = st.Pressed;
        if (on) Selection(g, rect, radius, s);
        else if (st.Hover && b.Enabled) Fill(g, rect, radius, Look.Alpha(L.Hi, 0.35));
        var iconSize = 18 * s;
        var x = 14 * s;
        var iconInk = on ? L.NavOnIcon : L.NavIcon;
        var ink = on || st.Hover && b.Enabled ? L.Ink : L.Ink2;
        if (!b.Enabled) iconInk = ink = Unavailable;
        if (st.Icon is { } icon) Icons.Draw(g, icon, new RectangleF(x, (b.Height - iconSize) / 2f, iconSize, iconSize), iconInk);
        var font = on && L.SelHeavy ? SkinFonts.Ui(9.5f, UiWeight.ExtraBold) : SkinFonts.Ui(9.5f, UiWeight.SemiBold);
        var textX = (int)Math.Round(x + iconSize + 11 * s);
        var textRect = new Rectangle(textX, 0, b.Width - textX - (int)(6 * s), b.Height);
        var flags = Line | TextFormatFlags.Left | Prefix(b);
        Fits(b, g, Mnemonic(b.Text), font, textRect.Width);
        Emboss(g, b.Text, font, textRect, ink, flags, on);
        FocusRing(b, g, rect, radius, s);
    }

    private static void Segment(ButtonBase b, SkinState st, Graphics g, float s)
    {
        var rect = new Rectangle(0, 0, b.Width, b.Height);
        var radius = b.Height / 2f;
        var on = st.Pressed;
        if (on) Selection(g, rect, radius, s);
        var points = SkinFonts.IsSkinFont(b.Font) ? Math.Min(b.Font.SizeInPoints, 8.75f) : 8.75f;   // compact pills are 8.25
        var font = on && L.SelHeavy ? SkinFonts.Ui(points, UiWeight.ExtraBold) : SkinFonts.Ui(points, UiWeight.SemiBold);
        var ink = on || st.Hover ? L.Ink : L.Ink2;
        if (!b.Enabled) ink = Unavailable;
        var flags = Line | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix;
        Fits(b, g, b.Text, font, rect.Width - (int)(8 * s));
        Emboss(g, b.Text, font, rect, ink, flags, on);
        FocusRing(b, g, rect, radius, s);
    }

    private static void Round(ButtonBase b, SkinState st, Graphics g, float s, Rectangle circle)
    {
        var radius = circle.Width / 2f;
        if (!b.Enabled)
        {
            UnavailableFace(g, circle, radius, s);
            var off = st.Icon ?? (st.Role == Role.Help ? Icons.Help : null);
            if (Icons.Exists(off))
            {
                var size = Math.Min(20 * s, circle.Width * 0.5f);
                Icons.Draw(g, off!, new RectangleF(circle.X + (circle.Width - size) / 2f, circle.Y + (circle.Height - size) / 2f, size, size), Unavailable);
            }
            else if (st.Role != Role.Action)
                TextRenderer.DrawText(g, b.Text, b.Font, circle, Unavailable, TextFormatFlags.HorizontalCenter | Line);
            return;
        }
        // Toggled on (Pressed) is fully carved; a press eases from raised to carved.
        var press = st.Pressed ? 1f : PressOf(b, st);
        var primary = st.Primary && press < 0.5f;
        if (press < 1f)
        {
            if (st.Primary)
            {
                Depth.Face(g, circle, radius, L.PrimaryA, L.PrimaryB);
                Depth.Inner(g, circle, radius, L.PrimaryInner, s);
            }
            else
            {
                Depth.Face(g, circle, radius, L.FaceA, L.FaceB);
                Depth.Inner(g, circle, radius, L.BevelShades, s);
            }
        }
        if (press > 0f)
        {
            Fill(g, circle, radius, Fade(L.Floor, press));
            Depth.Inner(g, circle, radius, Faded(L.Carve, press), s);
        }
        var ink = primary ? L.OnPrimary : L.Ink;
        var icon = st.Icon ?? (st.Role == Role.Help ? Icons.Help : null);
        if (Icons.Exists(icon))
        {
            var size = Math.Min(20 * s, circle.Width * 0.5f);
            Icons.Draw(g, icon!, new RectangleF(circle.X + (circle.Width - size) / 2f, circle.Y + (circle.Height - size) / 2f, size, size), ink);
        }
        else if (st.Role != Role.Action)
        {
            Fits(b, g, b.Text, b.Font, circle.Width);
            TextRenderer.DrawText(g, b.Text, b.Font, circle, ink, TextFormatFlags.HorizontalCenter | Line);
        }
        FocusRing(b, g, circle, radius, s);
    }

    private static void FocusRing(Control c, Graphics g, Rectangle rect, float radius, float s)
    {
        if (!c.Focused || FocusCues.GetValue(c) is false) return;
        var inset = 2f * s;
        using var pen = new Pen(Look.Alpha(L.Sage, 0.9), 1.5f * s);
        using var path = Depth.Round(RectangleF.Inflate(rect, -inset, -inset), Math.Max(0, radius - inset));
        g.DrawPath(pen, path);
    }

    /// <summary>
    /// Text with the version 3 letterpress edge (a light copy 1 px down and right) when <paramref name="on"/>.
    /// Only large text gets it (2026-12-07): on the sidebar, the pills and other small text the copy read as a blur.
    /// </summary>
    private static void Emboss(Graphics g, string text, Font font, Rectangle rect, Color ink, TextFormatFlags flags, bool on)
    {
        if (on && L.Emboss && font.SizeInPoints >= EmbossFrom)
        {
            var shifted = rect;
            shifted.Offset(1, 1);
            TextRenderer.DrawText(g, text, font, shifted, L.EmbossInk, flags);
        }
        TextRenderer.DrawText(g, text, font, rect, ink, flags);
    }

    // ---- Check boxes and radio buttons ------------------------------------------------------

    public static void PaintCheck(ButtonBase b, Graphics g)
    {
        var s = Skin.Scale(b);
        var size = (int)Math.Round(15 * s);
        var align = b is CheckBox c ? c.CheckAlign : ((RadioButton)b).CheckAlign;
        var x = align is ContentAlignment.MiddleRight or ContentAlignment.TopRight or ContentAlignment.BottomRight ? b.Width - size - 1 : 0;
        var y = align is ContentAlignment.TopLeft or ContentAlignment.TopRight ? (int)(2 * s) : (b.Height - size) / 2;
        var box = new Rectangle(x, y, size, size);
        var erase = Rectangle.Intersect(Rectangle.Inflate(box, 2, 2), new Rectangle(Point.Empty, b.Size));
        Skin.Backdrop(b, g, erase);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radio = b is RadioButton;
        var radius = radio ? size / 2f : 4.5f * s;
        var state = b is CheckBox check ? check.CheckState : ((RadioButton)b).Checked ? CheckState.Checked : CheckState.Unchecked;
        if (state != CheckState.Unchecked && !radio)
        {
            Depth.Face(g, box, radius, L.ToggleA, L.ToggleB);
            Depth.Inner(g, box, radius, L.PrimaryInner, s);
            if (state == CheckState.Checked) Icons.Draw(g, Icons.Check, RectangleF.Inflate(box, -2.5f * s, -2.5f * s), L.OnPrimary);
            else Fill(g, new RectangleF(box.X + 4 * s, box.Y + box.Height / 2f - 1.2f * s, box.Width - 8 * s, 2.4f * s), 1.2f * s, L.OnPrimary);
        }
        else
        {
            Fill(g, box, radius, L.Surface);
            Depth.Inner(g, box, radius, L.InsetSm, s);
            if (state == CheckState.Checked)
            {
                var dot = RectangleF.Inflate(box, -4f * s, -4f * s);
                Depth.Face(g, dot, dot.Width / 2f, L.ToggleA, L.ToggleB);
            }
        }
        if (!b.Enabled) Fill(g, box, radius, Look.Alpha(L.Surface, 0.45));
        FocusRing(b, g, Rectangle.Inflate(box, (int)(2 * s), (int)(2 * s)), radius + 2 * s, s);
    }

    // ---- Labels with a look of their own ------------------------------------------------------

    public static void PaintLabel(Control c, SkinState st, Graphics g)
    {
        var s = Skin.Scale(c);
        var full = new Rectangle(Point.Empty, c.Size);
        Skin.Backdrop(c, g, full);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var align = c is Label label ? label.TextAlign : ContentAlignment.MiddleLeft;
        var prefix = c is Label { UseMnemonic: false } ? TextFormatFlags.NoPrefix : TextFormatFlags.HidePrefix;
        switch (st.Role)
        {
            case Role.Title:
                // Same measuring as the label's own AutoSize (no side padding), so a title is never cut.
                var cut = c is Label { AutoSize: true } ? 0 : TextFormatFlags.EndEllipsis;
                if (cut != 0) Fits(c, g, c.Text, c.Font, full.Width);
                Emboss(g, c.Text, c.Font, full, c.ForeColor, Align(align) | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | cut | prefix, true);
                break;
            case Role.Eyebrow:
                if (Misfit is not null && SpacedSize(c.Text.ToUpperInvariant(), c.Font, EyebrowSpacing(c)).Width > full.Width) Misfit(c, c.Text, "shortened");
                Spaced(g, c.Text.ToUpperInvariant(), c.Font, full, c.ForeColor, EyebrowSpacing(c), align);
                break;
            case Role.Avatar:
            {
                var circle = Circle(c);
                Depth.Face(g, circle, circle.Width / 2f, L.FaceA, L.FaceB);
                Depth.Inner(g, circle, circle.Width / 2f, L.BevelShades, s);
                TextRenderer.DrawText(g, c.Text, c.Font, circle, L.Ink, TextFormatFlags.HorizontalCenter | Line | TextFormatFlags.NoPrefix);
                break;
            }
            case Role.Brand:
            {
                if (L.LogoTile)
                {
                    var radius = 11 * s;
                    Depth.Face(g, full, radius, L.PrimaryA, L.PrimaryB);
                    Depth.Inner(g, full, radius, L.PrimaryInner, s);
                    var w = c.Width * 0.67f;
                    Icons.Draw(g, Icons.Belt, new RectangleF((c.Width - w) / 2f, 0, w, c.Height), L.BrandInk);
                }
                else
                {
                    Icons.Draw(g, Icons.Belt, full, L.BrandInk);
                }
                break;
            }
            case Role.Chip:
                Chip(g, c, full, c.Text, st.Attention, s);
                break;
        }
    }

    public static void Chip(Graphics g, Control c, Rectangle rect, string text, bool attention, float s)
    {
        var radius = rect.Height / 2f;
        Fill(g, rect, radius, attention ? L.WarnBg : L.ChipBg);
        Depth.Inner(g, rect, radius, L.InsetSm, s);
        var inner = rect;
        if (attention)
        {
            var d = 7 * s;
            var dot = new RectangleF(rect.X + 10 * s, rect.Y + (rect.Height - d) / 2f, d, d);
            using var clay = new SolidBrush(L.Clay);
            g.FillEllipse(clay, dot);
            inner = new Rectangle((int)(dot.Right + 2 * s), rect.Y, rect.Right - (int)(dot.Right + 2 * s), rect.Height);
        }
        Fits(c, g, text, c.Font, inner.Width);
        TextRenderer.DrawText(g, text, c.Font, inner, attention ? L.WarnInk : L.ChipInk,
            TextFormatFlags.HorizontalCenter | Line | TextFormatFlags.NoPrefix);
    }

    // ---- Spaced capitals (eyebrows, table headers) --------------------------------------------

    public static float EyebrowSpacing(Control c) => EyebrowSpacing(c.Font, c.DeviceDpi);

    public static float EyebrowSpacing(Font font, int dpi) => font.SizeInPoints * dpi / 72f * 0.16f;

    public static Size SpacedSize(string text, Font font, float spacing)
    {
        if (text.Length == 0) return new Size(0, font.Height);
        var width = 0f;
        foreach (var ch in text) width += CharWidth(font, ch);
        return new Size((int)Math.Ceiling(width + spacing * (text.Length - 1)), font.Height);
    }

    /// <summary>
    /// Each character's width in a font, measured once (speed, 2026-12-07): spaced capitals (eyebrows, every
    /// table header) measured every letter twice on each repaint. The skin's fonts are shared and kept for the
    /// life of the app; a font that is let go takes its widths with it.
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Font, Dictionary<char, int>> CharWidths = new();

    private static int CharWidth(Font font, char ch)
    {
        var widths = CharWidths.GetValue(font, _ => new Dictionary<char, int>());
        if (!widths.TryGetValue(ch, out var width))
            widths[ch] = width = TextRenderer.MeasureText(ch.ToString(), font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        return width;
    }

    public static void Spaced(Graphics g, string text, Font font, Rectangle rect, Color ink, float spacing, ContentAlignment align)
    {
        if (text.Length == 0) return;
        var size = SpacedSize(text, font, spacing);
        float x = align switch
        {
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => rect.X + (rect.Width - size.Width) / 2f,
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => rect.Right - size.Width,
            _ => rect.X
        };
        var y = align switch
        {
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => rect.Y,
            ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => rect.Bottom - size.Height,
            _ => rect.Y + (rect.Height - size.Height) / 2
        };
        foreach (var ch in text)
        {
            var piece = ch.ToString();
            TextRenderer.DrawText(g, piece, font, new Point((int)Math.Round(x), y), ink, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            x += CharWidth(font, ch) + spacing;
        }
    }

    public static TextFormatFlags Align(ContentAlignment a)
    {
        var flags = a switch
        {
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => TextFormatFlags.Right,
            _ => TextFormatFlags.Left
        };
        return flags | a switch
        {
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => TextFormatFlags.Top,
            ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => TextFormatFlags.Bottom,
            _ => TextFormatFlags.VerticalCenter
        };
    }
}
