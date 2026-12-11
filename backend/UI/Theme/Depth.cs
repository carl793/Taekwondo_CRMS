using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Soft depth for the neumorphic look: CSS-style outer and inset box shadows rendered as blurred
/// bitmaps, convex faces and rounded shapes. Blurred shadows are cached by size; long shapes are drawn
/// nine-slice from a small rendering, so resizing a window never re-blurs anything.
/// Speed (2026-11-30): a control's background is painted again for every control inside it, so each
/// painter first looks at what is being repainted (the Graphics clip): a face is filled as a plain
/// rectangle where the area lies inside its solid middle, and an inset shadow is skipped where the area
/// is beyond its reach from the edges. Small shapes keep one ready-made picture of all their shades
/// (one draw instead of up to eighteen slices). The pixels are the same.
/// </summary>
internal static class Depth
{
    private readonly record struct Key(bool Inner, int W, int H, int Radius10, int Dx, int Dy, int Blur, int Argb);

    private static readonly Dictionary<Key, Bitmap> Cache = new();

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        radius = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2f));
        if (radius < 0.5f)
        {
            path.AddRectangle(r);
            return path;
        }
        var d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Fills a rounded shape with a CSS linear gradient (<paramref name="cssAngle"/> in CSS degrees).</summary>
    public static void Face(Graphics g, RectangleF r, float radius, Color a, Color b, float cssAngle = 145f)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        if (Inside(g, r, 0.5f, radius + 0.5f) is { } area)
        {
            // Only the solid middle is being repainted: the same colours, without the rounded outline.
            if (a.ToArgb() == b.ToArgb())
            {
                using var plain = new SolidBrush(a);
                g.FillRectangle(plain, area);
            }
            else
            {
                using var shaded = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), a, b, cssAngle - 90f, false);
                g.FillRectangle(shaded, area);
            }
            return;
        }
        using var path = Round(r, radius);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (a.ToArgb() == b.ToArgb())
        {
            using var solid = new SolidBrush(a);
            g.FillPath(solid, path);
        }
        else
        {
            // GDI+ measures clockwise from the x axis; CSS from the top. The brush is 1px larger than the
            // shape so the gradient's tiling seam never shows on its edge.
            using var brush = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), a, b, cssAngle - 90f, false);
            g.FillPath(brush, path);
        }
        g.SmoothingMode = smoothing;
    }

    /// <summary>Outer shadows (drawn around and beneath the shape).</summary>
    public static void Outer(Graphics g, Rectangle r, float radius, IReadOnlyList<Shade> shades, float scale)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        if (Whole(g, inner: false, r, radius, shades, scale)) return;
        foreach (var s in shades) OuterOne(g, r, radius, s, scale);
    }

    /// <summary>Inset shadows (drawn inside the shape, as if it were carved).</summary>
    public static void Inner(Graphics g, Rectangle r, float radius, IReadOnlyList<Shade> shades, float scale)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        var reach = 0;
        foreach (var s in shades)
            reach = Math.Max(reach, Pad(Px(s.Blur * scale)) + Math.Max(Math.Abs(Px(s.Dx * scale)), Math.Abs(Px(s.Dy * scale))) + 1);
        if (Inside(g, r, reach, reach + radius) is not null) return;   // the repainted area is beyond the shadow's reach
        if (Whole(g, inner: true, r, radius, shades, scale)) return;
        foreach (var s in shades) InnerOne(g, r, radius, s, scale);
    }

    /// <summary>
    /// The part of <paramref name="r"/> being repainted, when all of it lies at least <paramref name="edge"/>
    /// from the sides and also <paramref name="corner"/> from the top and bottom (or the other way round),
    /// where a rounded shape is solid and its edge effects can't reach; otherwise null.
    /// </summary>
    private static RectangleF? Inside(Graphics g, RectangleF r, float edge, float corner)
    {
        if (g.IsClipEmpty) return null;
        var clip = g.ClipBounds;
        if (clip.Width <= 0 || clip.Height <= 0 || clip.Width > 100_000) return null;   // no clip: the whole shape is painted
        var tall = RectangleF.Inflate(r, -edge, -corner);
        var wide = RectangleF.Inflate(r, -corner, -edge);
        if (!(tall.Width > 0 && tall.Height > 0 && tall.Contains(clip)) && !(wide.Width > 0 && wide.Height > 0 && wide.Contains(clip))) return null;
        return clip;
    }

    // ---- Whole pictures of small shapes -------------------------------------------------------------

    /// <summary>Keyed by the shades' values (up to three), so a list made anew on each call is found again.</summary>
    private readonly record struct WholeKey(bool Inner, int W, int H, int Radius10, int Scale100, int Count, Shade S0, Shade S1, Shade S2);

    private static readonly Dictionary<WholeKey, (Bitmap Bmp, int Pad)> Wholes = new();
    private static long _wholeBytes;

    /// <summary>Shapes up to this many pixels (padding included) get one picture of all their shades.</summary>
    private const int WholeLimit = 160_000;

    /// <summary>The pictures share this much memory; past it they are made again as needed.</summary>
    private const long WholeBudget = 32L * 1024 * 1024;

    /// <summary>Draws every shade of a small shape with one picture made once; false when the shape is too big for one.</summary>
    private static bool Whole(Graphics g, bool inner, Rectangle r, float radius, IReadOnlyList<Shade> shades, float scale)
    {
        if (shades.Count is 0 or > 3) return false;
        var pad = 0;
        if (!inner)
            foreach (var s in shades)
                pad = Math.Max(pad, Pad(Px(s.Blur * scale)) + Math.Max(Math.Abs(Px(s.Dx * scale)), Math.Abs(Px(s.Dy * scale))));
        long w = r.Width + 2L * pad, h = r.Height + 2L * pad;
        if (w * h > WholeLimit) return false;
        var key = new WholeKey(inner, r.Width, r.Height, (int)(radius * 10), (int)Math.Round(scale * 100), shades.Count,
            shades[0], shades.Count > 1 ? shades[1] : default, shades.Count > 2 ? shades[2] : default);
        if (!Wholes.TryGetValue(key, out var entry))
        {
            if (_wholeBytes + w * h * 4 > WholeBudget)
            {
                foreach (var old in Wholes.Values) old.Bmp.Dispose();
                Wholes.Clear();
                _wholeBytes = 0;
            }
            entry = (RenderWhole(inner, r.Width, r.Height, radius, shades, scale, pad), pad);
            Wholes[key] = entry;
            _wholeBytes += w * h * 4;
        }
        var bmp = entry.Bmp;
        g.DrawImage(bmp, new Rectangle(r.X - entry.Pad, r.Y - entry.Pad, bmp.Width, bmp.Height), 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel);
        return true;
    }

    /// <summary>All the shades of a shape in one picture, each placed as <see cref="OuterOne"/> / <see cref="InnerOne"/> would draw it.</summary>
    private static Bitmap RenderWhole(bool inner, int w, int h, float radius, IReadOnlyList<Shade> shades, float scale, int pad)
    {
        var bmp = new Bitmap(w + 2 * pad, h + 2 * pad, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.CompositingMode = CompositingMode.SourceOver;
        foreach (var s in shades)
        {
            if (s.Color.A == 0) continue;
            int dx = Px(s.Dx * scale), dy = Px(s.Dy * scale), blur = Px(s.Blur * scale);
            if (inner)
            {
                using var one = RenderInner(w, h, radius, dx, dy, blur, s.Color);
                g.DrawImage(one, new Rectangle(0, 0, one.Width, one.Height), 0, 0, one.Width, one.Height, GraphicsUnit.Pixel);
            }
            else
            {
                var p = Pad(blur);
                using var one = RenderOuter(w, h, radius, blur, p, s.Color);
                g.DrawImage(one, new Rectangle(pad - p + dx, pad - p + dy, one.Width, one.Height), 0, 0, one.Width, one.Height, GraphicsUnit.Pixel);
            }
        }
        return bmp;
    }

    /// <summary>How far outer shadows reach beyond the shape (for invalidating the area around it).</summary>
    public static int Reach(IReadOnlyList<Shade> shades, float scale)
    {
        var reach = 0;
        foreach (var s in shades)
            reach = Math.Max(reach, (int)Math.Ceiling((Math.Max(Math.Abs(s.Dx), Math.Abs(s.Dy)) + s.Blur * 1.6f) * scale) + 2);
        return reach;
    }

    private static void OuterOne(Graphics g, Rectangle r, float radius, Shade s, float scale)
    {
        if (r.Width <= 0 || r.Height <= 0 || s.Color.A == 0) return;
        int dx = Px(s.Dx * scale), dy = Px(s.Dy * scale), blur = Px(s.Blur * scale);
        var pad = Pad(blur);
        var cap = 2 * ((int)Math.Ceiling(radius) + 2 * pad) + 6;
        int bw = Math.Min(r.Width, cap), bh = Math.Min(r.Height, cap);
        var key = new Key(false, bw, bh, (int)(radius * 10), 0, 0, blur, s.Color.ToArgb());
        var bmp = Cached(key, () => RenderOuter(bw, bh, radius, blur, pad, s.Color));
        var dest = new Rectangle(r.X - pad + dx, r.Y - pad + dy, r.Width + 2 * pad, r.Height + 2 * pad);
        DrawSliced(g, bmp, dest, bw < r.Width, bh < r.Height);
    }

    private static void InnerOne(Graphics g, Rectangle r, float radius, Shade s, float scale)
    {
        if (r.Width <= 0 || r.Height <= 0 || s.Color.A == 0) return;
        int dx = Px(s.Dx * scale), dy = Px(s.Dy * scale), blur = Px(s.Blur * scale);
        var reach = Pad(blur) + Math.Max(Math.Abs(dx), Math.Abs(dy));
        var cap = 2 * ((int)Math.Ceiling(radius) + reach) + 6;
        int bw = Math.Min(r.Width, cap), bh = Math.Min(r.Height, cap);
        var key = new Key(true, bw, bh, (int)(radius * 10), dx, dy, blur, s.Color.ToArgb());
        var bmp = Cached(key, () => RenderInner(bw, bh, radius, dx, dy, blur, s.Color));
        // Sliced both ways, the middle of an inset shadow is empty (beyond its reach): it isn't drawn.
        DrawSliced(g, bmp, r, bw < r.Width, bh < r.Height, skipMiddle: true);
    }

    private static int Px(float v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

    /// <summary>Room for a Gaussian blur of CSS radius <paramref name="blur"/> (sigma = blur / 2) to fade out.</summary>
    private static int Pad(int blur) => blur <= 0 ? 1 : (int)Math.Ceiling(blur * 1.5f) + 1;

    /// <summary>Drops every shadow picture made so far (after a switch to dark mode or back, the old colours are not needed again).</summary>
    public static void Clear()
    {
        foreach (var bmp in Cache.Values) bmp.Dispose();
        Cache.Clear();
        foreach (var whole in Wholes.Values) whole.Bmp.Dispose();
        Wholes.Clear();
        _wholeBytes = 0;
    }

    private static Bitmap Cached(Key key, Func<Bitmap> render)
    {
        if (Cache.TryGetValue(key, out var bmp)) return bmp;
        if (Cache.Count > 600)
        {
            foreach (var old in Cache.Values) old.Dispose();
            Cache.Clear();
        }
        return Cache[key] = render();
    }

    private static Bitmap RenderOuter(int bw, int bh, float radius, int blur, int pad, Color color)
    {
        int w = bw + 2 * pad, h = bh + 2 * pad;
        var alpha = ShapeAlpha(w, h, new RectangleF(pad, pad, bw, bh), radius);
        if (blur > 0) Blur(alpha, w, h, blur / 2f);
        return Colorize(alpha, w, h, color);
    }

    private static Bitmap RenderInner(int bw, int bh, float radius, int dx, int dy, int blur, Color color)
    {
        var pad = Pad(blur) + Math.Max(Math.Abs(dx), Math.Abs(dy)) + 1;
        int w = bw + 2 * pad, h = bh + 2 * pad;
        // Everything outside the shape, moved by the offset, casts the shadow; then it is blurred and
        // kept only inside the shape.
        var outside = ShapeAlpha(w, h, new RectangleF(pad + dx, pad + dy, bw, bh), radius);
        for (var i = 0; i < outside.Length; i++) outside[i] = (byte)(255 - outside[i]);
        if (blur > 0) Blur(outside, w, h, blur / 2f);
        var shape = ShapeAlpha(w, h, new RectangleF(pad, pad, bw, bh), radius);
        var result = new byte[bw * bh];
        for (var y = 0; y < bh; y++)
        for (var x = 0; x < bw; x++)
        {
            var i = (y + pad) * w + x + pad;
            result[y * bw + x] = (byte)(outside[i] * shape[i] / 255);
        }
        return Colorize(result, bw, bh, color);
    }

    /// <summary>Anti-aliased coverage of a rounded rectangle, one byte per pixel.</summary>
    private static byte[] ShapeAlpha(int w, int h, RectangleF shape, float radius)
    {
        using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using var path = Round(shape, radius);
            g.FillPath(Brushes.White, path);
        }
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[data.Stride];
            var alpha = new byte[w * h];
            for (var y = 0; y < h; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, data.Stride);
                for (var x = 0; x < w; x++) alpha[y * w + x] = row[x * 4 + 3];
            }
            return alpha;
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static Bitmap Colorize(byte[] alpha, int w, int h, Color color)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var row = new byte[data.Stride];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var a = alpha[y * w + x] * color.A / 255;
                    row[x * 4] = (byte)(color.B * a / 255);
                    row[x * 4 + 1] = (byte)(color.G * a / 255);
                    row[x * 4 + 2] = (byte)(color.R * a / 255);
                    row[x * 4 + 3] = (byte)a;
                }
                Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, data.Stride);
            }
        }
        finally
        {
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    /// <summary>Draws <paramref name="bmp"/> into <paramref name="dest"/>, stretching only its middle row/column when sliced.</summary>
    private static void DrawSliced(Graphics g, Bitmap bmp, Rectangle dest, bool sliceX, bool sliceY, bool skipMiddle = false)
    {
        int sw = bmp.Width, sh = bmp.Height;
        if (!sliceX && !sliceY && sw == dest.Width && sh == dest.Height)
        {
            g.DrawImage(bmp, dest, 0, 0, sw, sh, GraphicsUnit.Pixel);
            return;
        }
        var interpolation = g.InterpolationMode;
        var offset = g.PixelOffsetMode;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        var xs = Slices(sw, dest.Width, sliceX);
        var ys = Slices(sh, dest.Height, sliceY);
        for (var j = 0; j < ys.Length; j++)
        for (var i = 0; i < xs.Length; i++)
        {
            if (skipMiddle && i == 1 && j == 1 && xs.Length == 3 && ys.Length == 3) continue;
            var (sx, sw2, dx, dw) = xs[i];
            var (sy, sh2, dy, dh) = ys[j];
            if (dw > 0 && dh > 0 && sw2 > 0 && sh2 > 0)
                g.DrawImage(bmp, new Rectangle(dest.X + dx, dest.Y + dy, dw, dh), sx, sy, sw2, sh2, GraphicsUnit.Pixel);
        }
        g.InterpolationMode = interpolation;
        g.PixelOffsetMode = offset;
    }

    private static (int Src, int SrcLen, int Dst, int DstLen)[] Slices(int source, int dest, bool slice)
    {
        if (!slice) return [(0, source, 0, dest)];
        var mid = source / 2;
        var tail = source - (mid + 1);
        return
        [
            (0, mid - 1, 0, mid - 1),
            (mid - 1, 2, mid - 1, dest - (mid - 1) - tail),
            (mid + 1, tail, dest - tail, tail)
        ];
    }

    // ---- Gaussian blur as three box blurs ------------------------------------------------------

    private static void Blur(byte[] a, int w, int h, float sigma)
    {
        var temp = new byte[a.Length];
        foreach (var size in BoxSizes(sigma, 3))
        {
            var r = (size - 1) / 2;
            BoxH(a, temp, w, h, r);
            BoxV(temp, a, w, h, r);
        }
    }

    private static int[] BoxSizes(float sigma, int n)
    {
        var ideal = Math.Sqrt(12 * sigma * sigma / n + 1);
        var lower = (int)Math.Floor(ideal);
        if (lower % 2 == 0) lower--;
        var upper = lower + 2;
        var m = (int)Math.Round((12 * sigma * sigma - n * lower * lower - 4 * n * lower - 3 * n) / (-4.0 * lower - 4));
        var sizes = new int[n];
        for (var i = 0; i < n; i++) sizes[i] = i < m ? lower : upper;
        return sizes;
    }

    private static void BoxH(byte[] src, byte[] dst, int w, int h, int r)
    {
        if (r <= 0)
        {
            Array.Copy(src, dst, src.Length);
            return;
        }
        var div = 2 * r + 1;
        for (var y = 0; y < h; y++)
        {
            var row = y * w;
            int first = src[row], last = src[row + w - 1];
            // Window [x - r, x + r], edges repeated: before x = 0 it holds [-r, r - 1].
            var sum = r * first;
            for (var x = 0; x < r; x++) sum += src[row + Math.Min(x, w - 1)];
            for (var x = 0; x < w; x++)
            {
                sum += x + r < w ? src[row + x + r] : last;
                dst[row + x] = (byte)(sum / div);
                sum -= x - r >= 0 ? src[row + x - r] : first;
            }
        }
    }

    private static void BoxV(byte[] src, byte[] dst, int w, int h, int r)
    {
        if (r <= 0)
        {
            Array.Copy(src, dst, src.Length);
            return;
        }
        var div = 2 * r + 1;
        for (var x = 0; x < w; x++)
        {
            int first = src[x], last = src[(h - 1) * w + x];
            var sum = r * first;
            for (var y = 0; y < r; y++) sum += src[Math.Min(y, h - 1) * w + x];
            for (var y = 0; y < h; y++)
            {
                sum += y + r < h ? src[(y + r) * w + x] : last;
                dst[y * w + x] = (byte)(sum / div);
                sum -= y - r >= 0 ? src[(y - r) * w + x] : first;
            }
        }
    }
}
