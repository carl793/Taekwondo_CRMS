using System.Drawing.Drawing2D;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Dashboard;

/// <summary>
/// One dashboard number: an icon, a small uppercase label, the value and one line under it (in clay,
/// with a dot, when it needs action). The whole card opens its module.
/// </summary>
internal sealed class StatCard : Control
{
    public StatCard(string title, string icon, DashboardCard card, string feature)
    {
        Title = title;
        Icon = icon;
        Card = card;
        Feature = feature;
        Text = title;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Cursor = Cursors.Hand;
        if (Skin.On) Skin.SetRole(this, Role.Card);
        else BackColor = Color.White;
    }

    public string Title { get; }
    public string Icon { get; }
    public DashboardCard Card { get; }
    /// <summary>The module this card opens.</summary>
    public string Feature { get; }

    public string Value => Card.Display ?? Card.Value.ToString("#,##0");

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Skin.Hover(this, true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Skin.Hover(this, false);
    }

    // The classic look's card fonts, made once (not on every repaint).
    private static readonly Font ClassicTitle = new("Segoe UI", 9F, FontStyle.Bold);
    private static readonly Font ClassicValue = new("Segoe UI", 20F, FontStyle.Bold);
    private static readonly Font ClassicNote = new("Segoe UI", 8.25F);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);   // with the skin: the raised face (painted by the skin's handler)
        var g = e.Graphics;
        if (!Skin.On)
        {
            ControlPaint.DrawBorder(g, ClientRectangle, UiKit.Line, ButtonBorderStyle.Solid);
            TextRenderer.DrawText(g, Title, ClassicTitle, new Point(14, 12), UiKit.Ink);
            TextRenderer.DrawText(g, Value, ClassicValue, new Point(12, 32), Card.Attention ? UiKit.Warning : UiKit.Ink);
            TextRenderer.DrawText(g, Card.Note, ClassicNote, new Rectangle(14, Height - 26, Width - 28, 18),
                Card.Attention ? UiKit.Warning : UiKit.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            return;
        }
        var look = Look.Current;
        var s = Skin.Scale(this);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var pad = (int)Math.Round(14 * s);

        // icon in its round sage well, then the label beside it
        var well = new Rectangle(pad, pad, (int)Math.Round(28 * s), (int)Math.Round(28 * s));
        if (look.IconWell)
        {
            Painters.Fill(g, well, well.Width / 2f, look.IconWellBg);
            Depth.Inner(g, well, well.Width / 2f, look.InsetSm, s);
            Icons.Draw(g, Icon, RectangleF.Inflate(well, -6 * s, -6 * s), look.IconWellInk);
        }
        else
        {
            Icons.Draw(g, Icon, RectangleF.Inflate(well, -5 * s, -5 * s), look.IconWellInk);
        }
        var label = SkinFonts.Ui(7.5f, UiWeight.ExtraBold);
        var labelX = well.Right + (int)Math.Round(9 * s);
        Painters.Spaced(g, Title.ToUpperInvariant(), label, new Rectangle(labelX, well.Y, Width - labelX - pad, well.Height),
            look.Eyebrow, Painters.EyebrowSpacing(label, DeviceDpi), ContentAlignment.MiddleLeft);

        // the number, embossed
        var number = SkinFonts.Title(19f);
        var valueBox = new Rectangle(pad - 1, well.Bottom + (int)Math.Round(4 * s), Width - 2 * pad, number.Height + 2);
        const TextFormatFlags line = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        if (look.Emboss)
        {
            var shifted = valueBox;
            shifted.Offset(1, 1);
            TextRenderer.DrawText(g, Value, number, shifted, look.EmbossInk, line);
        }
        TextRenderer.DrawText(g, Value, number, valueBox, look.Ink, line);

        // the line under it
        var noteFont = SkinFonts.Records(8.75f, bold: Card.Attention);
        var noteBox = new Rectangle(pad, valueBox.Bottom, Width - 2 * pad, Math.Max(noteFont.Height + 4, Height - valueBox.Bottom - pad + 4));
        if (Card.Attention)
        {
            var d = 7 * s;
            using var clay = new SolidBrush(look.Clay);
            g.FillEllipse(clay, noteBox.X, noteBox.Y + (noteFont.Height - d) / 2f + 2, d, d);
            noteBox = new Rectangle(noteBox.X + (int)Math.Round(d + 6 * s), noteBox.Y, noteBox.Width - (int)Math.Round(d + 6 * s), noteBox.Height);
        }
        TextRenderer.DrawText(g, Card.Note, noteFont, new Rectangle(noteBox.X, noteBox.Y, noteBox.Width, noteFont.Height + 4),
            Card.Attention ? look.ClayInk : look.Ink2, line);
    }
}

/// <summary>One line of "Needs attention": a count in a carved box, what it counts, and an arrow. Opens the module that deals with it.</summary>
internal sealed class AttentionRow : Control
{
    private bool _hover;

    public AttentionRow(AttentionItem item)
    {
        Item = item;
        Text = $"{item.Count} {item.Text}";
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Cursor = Cursors.Hand;
        Height = Skin.Px(this, 38);
        Margin = Padding.Empty;
        if (!Skin.On) BackColor = Color.White;
    }

    public AttentionItem Item { get; }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (!Skin.On)
        {
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), Item.Urgent ? UiKit.Danger : UiKit.Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            return;
        }
        var look = Look.Current;
        var s = Skin.Scale(this);
        Skin.Backdrop(this, g, ClientRectangle);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_hover) Painters.Fill(g, new Rectangle(0, 1, Width, Height - 2), 12 * s, Look.Alpha(look.Hi, 0.4));
        var size = (int)Math.Round(30 * s);
        var box = new Rectangle((int)Math.Round(4 * s), (Height - size) / 2, size, size);
        var radius = 12 * s;
        var fill = Item.Urgent ? look.HotBg : look.CountBg;
        if (fill.A > 0) Painters.Fill(g, box, radius, fill);
        Depth.Inner(g, box, radius, look.InsetSm, s);
        TextRenderer.DrawText(g, Item.Count.ToString("#,##0"), SkinFonts.Ui(9.5f, UiWeight.ExtraBold), box, Item.Urgent ? look.WarnInk : look.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        var arrow = (int)Math.Round(16 * s);
        var textX = box.Right + (int)Math.Round(12 * s);
        TextRenderer.DrawText(g, Item.Text, SkinFonts.Records(9.25f, bold: _hover), new Rectangle(textX, 0, Width - textX - arrow - (int)(10 * s), Height), look.Ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        Icons.Draw(g, Icons.Right, new RectangleF(Width - arrow - 6 * s, (Height - arrow) / 2f, arrow, arrow), _hover ? look.Ink : look.Ink2);
    }
}
