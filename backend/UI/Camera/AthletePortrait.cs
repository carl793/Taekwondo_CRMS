using System.ComponentModel;
using System.Drawing.Drawing2D;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI.Camera;

/// <summary>
/// An athlete's photo, their check-in QR code, or (with neither) their initials, in a rounded frame carved
/// into the surface. The QR code always sits on white, so it scans the same by day and at night.
/// Painted here, not by the skin (<see cref="Role.Skip"/>), so it looks right in every theme.
/// </summary>
public sealed class AthletePortrait : Control
{
    private Image? _picture;
    private string _initials = "";
    private string? _note;
    private bool _code;

    public AthletePortrait()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
                 | ControlStyles.SupportsTransparentBackColor, true);
        Skin.SetRole(this, Role.Skip);
        Size = new Size(120, 120);
        TabStop = false;
    }

    /// <summary>The photo (or QR code) to show; the portrait keeps its own copy and disposes it.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Picture
    {
        get => _picture;
        set
        {
            var old = _picture;
            _picture = value is null ? null : new Bitmap(value);
            old?.Dispose();
            Invalidate();
        }
    }

    /// <summary>True when <see cref="Picture"/> is a QR code: drawn crisp, on white, with a margin.</summary>
    [DefaultValue(false)]
    public bool IsCode
    {
        get => _code;
        set { _code = value; Invalidate(); }
    }

    /// <summary>Shown when there is no picture, e.g. "JD".</summary>
    [DefaultValue("")]
    public string Initials
    {
        get => _initials;
        set { _initials = value ?? ""; Invalidate(); }
    }

    /// <summary>A short line across the bottom of the frame (e.g. "Waiting to upload"), or null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Note
    {
        get => _note;
        set { _note = value; Invalidate(); }
    }

    /// <summary>"Juan Dela Cruz" → "JD".</summary>
    public static string InitialsOf(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(p => char.IsLetter(p[0])).Take(2).Select(p => char.ToUpperInvariant(p[0])));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _picture?.Dispose();
            _picture = null;
        }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var look = Look.Current;
        var s = DeviceDpi / 96f;
        var frame = new Rectangle(0, 0, Width - 1, Height - 1);
        var radius = Math.Min(16f * s, Math.Min(Width, Height) / 4f);
        if (Skin.On) Skin.Backdrop(this, g, ClientRectangle);
        else g.Clear(Parent?.BackColor ?? UiKit.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var inner = Rectangle.Inflate(frame, -(int)Math.Round(3 * s), -(int)Math.Round(3 * s));
        if (Skin.On)
        {
            Painters.Fill(g, frame, radius, look.Floor);
            Depth.Inner(g, frame, radius, look.InsetSm, s);
        }
        else
        {
            using var line = new Pen(UiKit.Line);
            using var path = Depth.Round(frame, radius);
            g.DrawPath(line, path);
        }

        using var clip = Depth.Round(inner, Math.Max(2f, radius - 3 * s));
        if (_picture is { } picture)
        {
            var state = g.Save();
            g.SetClip(clip, CombineMode.Intersect);
            if (_code)
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                var margin = (int)Math.Round(Math.Min(inner.Width, inner.Height) * 0.04);
                var side = Math.Min(inner.Width, inner.Height) - 2 * margin;
                g.DrawImage(picture, new Rectangle(inner.X + (inner.Width - side) / 2, inner.Y + (inner.Height - side) / 2, side, side));
            }
            else
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(picture, Cover(picture.Size, inner));
            }
            g.Restore(state);
        }
        else
        {
            // No photo: the initials on a raised face.
            if (Skin.On) Depth.Face(g, inner, Math.Max(2f, radius - 3 * s), look.FaceA, look.FaceB);
            else
            {
                using var fill = new SolidBrush(UiKit.BrandPale);
                g.FillPath(fill, clip);
            }
            if (_initials.Length > 0)
            {
                var points = Math.Max(8f, inner.Height * 0.28f / s);
                // The skin's fonts are shared (cached): only a font made here is disposed here.
                using var own = Skin.On ? null : new Font(Font.FontFamily, points, FontStyle.Bold);
                TextRenderer.DrawText(g, _initials, own ?? SkinFonts.Title(points), inner, Skin.On ? look.Ink2 : UiKit.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        if (_note is { Length: > 0 } note && inner.Height > 60 * s)
        {
            var band = new Rectangle(inner.X, inner.Bottom - (int)(26 * s), inner.Width, (int)(26 * s));
            var state = g.Save();
            g.SetClip(clip, CombineMode.Intersect);
            using (var shade = new SolidBrush(Color.FromArgb(190, 26, 32, 24))) g.FillRectangle(shade, band);
            g.Restore(state);
            using var small = new Font(Font.FontFamily, 8f, FontStyle.Bold);
            TextRenderer.DrawText(g, note, small, band, Color.FromArgb(248, 246, 238),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Fills the frame without stretching (crops the overflow, like CSS object-fit: cover).</summary>
    private static Rectangle Cover(Size image, Rectangle box)
    {
        var scale = Math.Max(box.Width / (double)image.Width, box.Height / (double)image.Height);
        var w = (int)Math.Ceiling(image.Width * scale);
        var h = (int)Math.Ceiling(image.Height * scale);
        return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }
}
