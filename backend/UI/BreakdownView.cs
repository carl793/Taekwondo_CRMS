using NTA.APPLICATION.Models;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI;

/// <summary>
/// What a key figure is made of (Reports, Angga 2026-12-02): its sections side by side, each a short list of
/// rows with the label, the value and a bar for its share. Painted here on the card's own face.
/// </summary>
internal sealed class BreakdownView : Control
{
    private List<BreakdownSection> _sections = new();
    private string? _message = "Loading…";
    private readonly ToolTip _tip = new();
    private readonly List<(Rectangle Area, string Text)> _cut = new();
    private string? _shown;

    public BreakdownView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Skin.SetRole(this, Role.Skip);   // it paints its own rows; the card's face comes from the skin's backdrop
        Disposed += (_, _) => _tip.Dispose();
    }

    private int Px(float v) => Skin.Px(this, v);
    private int RowHeight => Px(38);
    private int HeadingHeight => Px(26);

    public void ShowMessage(string text)
    {
        _sections = new();
        _message = text;
        Invalidate();
    }

    public void Show(List<BreakdownSection> sections)
    {
        _sections = sections;
        _message = sections.Count == 0 ? "Nothing to break down in this period." : null;
        Invalidate();
    }

    /// <summary>The height the rows need at this width.</summary>
    public int Needed => _message is not null ? Px(30) : HeadingHeight + Math.Max(1, _sections.Max(s => s.Rows.Count)) * RowHeight;

    private Font? _body, _strong, _heading;
    private Font Body => _body ??= Skin.On ? SkinFonts.Records(9f) : new Font("Segoe UI", 9f);
    private Font Strong => _strong ??= Skin.On ? SkinFonts.Records(9f, bold: true) : new Font("Segoe UI", 9f, FontStyle.Bold);
    private Font Heading => _heading ??= Skin.On ? SkinFonts.Records(8f, bold: true) : new Font("Segoe UI", 7.5f, FontStyle.Bold);

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Skin.On) Skin.Backdrop(this, e.Graphics, e.ClipRectangle);
        else e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Window);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        _cut.Clear();
        if (_message is not null)
        {
            TextRenderer.DrawText(g, _message, Body, new Rectangle(0, 0, Width, Px(30)), UiKit.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }
        var gap = Px(28);
        var columns = Math.Max(1, _sections.Count);
        var width = (Width - gap * (columns - 1)) / columns;
        var track = Skin.On ? Look.Current.Rule : Color.FromArgb(226, 230, 232);
        var fill = Skin.On ? Look.Current.Sage : UiKit.Brand;
        for (var c = 0; c < _sections.Count; c++)
        {
            var x = c * (width + gap);
            var section = _sections[c];
            TextRenderer.DrawText(g, section.Heading.ToUpperInvariant(), Heading, new Rectangle(x, 0, width, HeadingHeight - Px(6)),
                Skin.On ? Look.Current.Eyebrow : UiKit.Muted, TextFormatFlags.Bottom | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            for (var r = 0; r < section.Rows.Count; r++)
            {
                var row = section.Rows[r];
                var y = HeadingHeight + r * RowHeight;
                var valueWidth = TextRenderer.MeasureText(row.Value, Strong, Size.Empty, TextFormatFlags.NoPrefix).Width;
                var labelArea = new Rectangle(x, y, Math.Max(Px(40), width - valueWidth - Px(10)), Px(20));
                var labelWidth = TextRenderer.MeasureText(row.Label, Body, Size.Empty, TextFormatFlags.NoPrefix).Width;
                if (labelWidth > labelArea.Width) _cut.Add((labelArea, row.Label));
                TextRenderer.DrawText(g, row.Label, Body, labelArea, UiKit.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, row.Value, Strong, new Rectangle(x, y, width, Px(20)), UiKit.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix);
                // The share: a thin track with its part filled.
                var bar = new Rectangle(x, y + Px(23), width, Px(5));
                using (var back = new SolidBrush(track)) Fill(g, back, bar);
                var part = (int)Math.Round(bar.Width * Math.Clamp(row.Share, 0, 1));
                if (part > 0) using (var front = new SolidBrush(fill)) Fill(g, front, bar with { Width = Math.Max(Px(5), part) });
            }
        }
    }

    private static void Fill(Graphics g, Brush brush, Rectangle r)
    {
        var d = Math.Min(r.Height, r.Width);
        if (d <= 0) return;
        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 90, 180);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 180);
        path.CloseFigure();
        g.FillPath(brush, path);
    }

    /// <summary>A label cut short by its column shows in full when pointed at.</summary>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var text = _cut.FirstOrDefault(c => c.Area.Contains(e.Location)).Text;
        if (text == _shown) return;
        _shown = text;
        if (text is null) _tip.Hide(this);
        else _tip.Show(text, this, e.X + 12, e.Y + 14);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _shown = null;
        _tip.Hide(this);
    }
}
