using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// The app's own icons, drawn from the SVG symbols of docs/design/crms-redesign-v3.html (original
/// artwork made for this app; no licensed images). Each icon is vector paths: filled shapes, strokes,
/// and "cuts" (shapes punched out of the icon, which the mock-up drew in the surface colour).
/// Rendered icons are cached per size and colour.
/// </summary>
internal static class Icons
{
    public const string Belt = "belt";
    public const string Dashboard = "dash";
    public const string Leads = "leads";
    public const string Dobok = "dobok";
    public const string Pay = "pay";
    public const string Business = "biz";
    public const string Chart = "chart";
    public const string Check = "check";
    public const string Plus = "plus";
    public const string Search = "search";
    public const string Sync = "sync";
    public const string Down = "down";
    public const string Up = "up";
    public const string Calendar = "cal";
    public const string Bell = "bell";
    public const string Boards = "boards";
    public const string Help = "help";
    public const string Right = "right";
    public const string Mail = "mail";
    public const string Feedback = "feedback";
    public const string Settings = "settings";
    public const string Refresh = "refresh";

    private enum Kind { Fill, Stroke, CutFill, CutStroke }

    private sealed record Layer(Kind Kind, Func<GraphicsPath> Path, float Width = 0, bool Round = false);

    private sealed record Icon(SizeF ViewBox, Layer[] Layers);

    private static readonly Dictionary<string, Icon> All = new()
    {
        [Belt] = new(new SizeF(64, 40),
        [
            Fill("M2 9h22v8H2z"), Fill("M40 9h22v8H40z"), Fill("M25 4l14 1 2 15-17 1z"),
            Fill("M27 21h6L18 38l-7-4z"), Fill("M31 21h6l16 13-7 4z")
        ]),
        [Dashboard] = new(new SizeF(24, 24),
        [
            FillRect(3, 3, 8, 8, 2.5f), FillRect(13, 3, 8, 8, 2.5f), FillRect(3, 13, 8, 8, 2.5f), FillRect(13, 13, 8, 8, 2.5f)
        ]),
        [Leads] = new(new SizeF(24, 24),
        [
            Fill("M3 9.5h4l8-5v15l-8-5H3z"), Stroke("M18 8.5a5 5 0 0 1 0 7M7 14.5l1.5 5h3", 2, round: true)
        ]),
        [Dobok] = new(new SizeF(24, 24),
        [
            Fill("M8.5 3l3.5 4 3.5-4L21 6.5l-2.2 4.2-1.8-.9V21H7V9.8l-1.8.9L3 6.5z"),
            Cut("M12 7l-2.5 5.5M12 7l2.5 5.5M7.5 14h9", 1.4f)
        ]),
        [Pay] = new(new SizeF(24, 24),
        [
            FillRect(2.5f, 6, 19, 13, 3), Cut("M2.5 10h19", 1.6f), CutCircle(16.5f, 14.5f, 1.8f)
        ]),
        [Business] = new(new SizeF(24, 24),
        [
            Stroke("M9 6V4.5h6V6", 2), FillRect(3, 6.5f, 18, 13, 3), Cut("M3 12h18", 1.4f)
        ]),
        [Chart] = new(new SizeF(24, 24),
        [
            FillRect(3, 12, 4.5f, 9, 1.5f), FillRect(9.75f, 6, 4.5f, 15, 1.5f), FillRect(16.5f, 9, 4.5f, 12, 1.5f)
        ]),
        [Check] = new(new SizeF(24, 24), [Stroke("M4 12.5l5 5L20 6.5", 2.6f, round: true)]),
        [Plus] = new(new SizeF(24, 24), [Stroke("M12 5v14M5 12h14", 2.6f, round: true)]),
        [Search] = new(new SizeF(24, 24), [StrokeCircle(10.5f, 10.5f, 6, 2.2f), Stroke("M15 15l5 5", 2.4f, round: true)]),
        // A cloud with an arrow going up into it (Angga, 2026-11-30: instead of the two circling arrows).
        [Sync] = new(new SizeF(24, 24),
        [
            Stroke("M7 19h10.5a4.2 4.2 0 0 0 .7-8.35A6.2 6.2 0 0 0 6.4 9.2 4.9 4.9 0 0 0 7 19z", 2f, round: true),
            Stroke("M12 16.6v-5.6M9.4 13.4l2.6-2.6 2.6 2.6", 2f, round: true)
        ]),
        // An eight-tooth gear with a hole (the settings button).
        [Settings] = new(new SizeF(24, 24), [Fill("M18.88 9.87 L21.41 10.09 L21.41 13.91 L18.88 14.13 L18.37 15.36 L20.00 17.30 L17.30 20.00 L15.36 18.37 L14.13 18.88 L13.91 21.41 L10.09 21.41 L9.87 18.88 L8.64 18.37 L6.70 20.00 L4.00 17.30 L5.63 15.36 L5.12 14.13 L2.59 13.91 L2.59 10.09 L5.12 9.87 L5.63 8.64 L4.00 6.70 L6.70 4.00 L8.64 5.63 L9.87 5.12 L10.09 2.59 L13.91 2.59 L14.13 5.12 L15.36 5.63 L17.30 4.00 L20.00 6.70 L18.37 8.64z"), CutCircle(12, 12, 3.3f)]),
        // One circling arrow, clockwise (the Dashboard's refresh button).
        [Refresh] = new(new SizeF(24, 24),
        [
            Stroke("M19.5 12a7.5 7.5 0 1 1-2.2-5.3", 2.2f, round: true), Stroke("M18 3.2v4.1h-4.1", 2.2f, round: true)
        ]),
        [Down] = new(new SizeF(24, 24), [Stroke("M7 10l5 5 5-5", 2.4f, round: true)]),
        [Up] = new(new SizeF(24, 24), [Stroke("M7 14l5-5 5 5", 2.4f, round: true)]),
        [Right] = new(new SizeF(24, 24), [Stroke("M10 7l5 5-5 5", 2.4f, round: true)]),
        [Mail] = new(new SizeF(24, 24), [FillRect(2.5f, 5, 19, 14, 3), Cut("M4.5 7.5l7.5 5.5 7.5-5.5", 1.6f)]),
        [Feedback] = new(new SizeF(24, 24),
        [
            Fill("M5.5 4h13a3 3 0 0 1 3 3v7a3 3 0 0 1-3 3H11l-5 4v-4h-.5a3 3 0 0 1-3-3V7a3 3 0 0 1 3-3z"),
            CutCircle(8, 10.5f, 1.3f), CutCircle(12, 10.5f, 1.3f), CutCircle(16, 10.5f, 1.3f)
        ]),
        [Calendar] = new(new SizeF(24, 24),
        [
            StrokeRect(3.5f, 5, 17, 15, 3, 2), Stroke("M3.5 10h17M8 3v4M16 3v4", 2, round: true)
        ]),
        [Bell] = new(new SizeF(24, 24), [Fill("M12 3a6 6 0 0 0-6 6v4l-2 3h16l-2-3V9a6 6 0 0 0-6-6z"), FillCircle(12, 19.5f, 2)]),
        [Boards] = new(new SizeF(24, 24), [Fill("M2.5 13l9-4.5 5 2.5-9 4.5z"), Fill("M8 17.5l9-4.5 4.5 2.2-9 4.6z")]),
        [Help] = new(new SizeF(24, 24),
        [
            StrokeCircle(12, 12, 9, 2), Stroke("M9.5 9.5a2.6 2.6 0 1 1 3.6 2.4c-.8.4-1.1.9-1.1 1.8", 2, round: true), FillCircle(12, 17, 1.2f)
        ]),
    };

    private static readonly Dictionary<(string, int, int, int), Bitmap> Cache = new();

    public static bool Exists(string? name) => name is not null && All.ContainsKey(name);

    /// <summary>The icon's width : height (the belt is wide; the others are square).</summary>
    public static float Aspect(string name) => All.TryGetValue(name, out var icon) ? icon.ViewBox.Width / icon.ViewBox.Height : 1f;

    /// <summary>Draws the icon centred in <paramref name="box"/>, keeping its proportions.</summary>
    public static void Draw(Graphics g, string name, RectangleF box, Color color)
    {
        if (!All.TryGetValue(name, out var icon) || box.Width < 1 || box.Height < 1) return;
        var aspect = icon.ViewBox.Width / icon.ViewBox.Height;
        float w = box.Width, h = box.Height;
        if (w / h > aspect) w = h * aspect; else h = w / aspect;
        int pw = Math.Max(1, (int)Math.Round(w)), ph = Math.Max(1, (int)Math.Round(h));
        var key = (name, pw, ph, color.ToArgb());
        if (!Cache.TryGetValue(key, out var bmp))
        {
            if (Cache.Count > 400)
            {
                foreach (var old in Cache.Values) old.Dispose();
                Cache.Clear();
            }
            Cache[key] = bmp = Render(icon, pw, ph, color);
        }
        var x = (int)Math.Round(box.X + (box.Width - pw) / 2f);
        var y = (int)Math.Round(box.Y + (box.Height - ph) / 2f);
        g.DrawImage(bmp, new Rectangle(x, y, pw, ph), 0, 0, pw, ph, GraphicsUnit.Pixel);
    }

    private static Bitmap Render(Icon icon, int w, int h, Color color)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using var scale = new Matrix();
        scale.Scale(w / icon.ViewBox.Width, h / icon.ViewBox.Height);
        using (var g = Graphics.FromImage(bmp))
        {
            Paint(g, icon, scale, color, cut: false);
        }
        if (icon.Layers.Any(l => l.Kind is Kind.CutFill or Kind.CutStroke))
        {
            using var mask = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(mask)) Paint(g, icon, scale, Color.White, cut: true);
            Punch(bmp, mask);
        }
        return bmp;
    }

    private static void Paint(Graphics g, Icon icon, Matrix scale, Color color, bool cut)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var factor = scale.Elements[0];
        using var brush = new SolidBrush(color);
        foreach (var layer in icon.Layers)
        {
            var isCut = layer.Kind is Kind.CutFill or Kind.CutStroke;
            if (isCut != cut) continue;
            using var path = layer.Path();
            path.Transform(scale);
            if (layer.Kind is Kind.Fill or Kind.CutFill)
            {
                g.FillPath(brush, path);
                continue;
            }
            using var pen = new Pen(color, layer.Width * factor);
            if (layer.Round)
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
            }
            g.DrawPath(pen, path);
        }
    }

    /// <summary>Removes the cut shapes (white in <paramref name="mask"/>) from the icon, keeping soft edges.</summary>
    private static void Punch(Bitmap icon, Bitmap mask)
    {
        var rect = new Rectangle(0, 0, icon.Width, icon.Height);
        var a = icon.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
        var m = mask.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[a.Stride];
            var mrow = new byte[m.Stride];
            for (var y = 0; y < icon.Height; y++)
            {
                Marshal.Copy(a.Scan0 + y * a.Stride, row, 0, a.Stride);
                Marshal.Copy(m.Scan0 + y * m.Stride, mrow, 0, m.Stride);
                for (var x = 0; x < icon.Width; x++)
                {
                    var keep = 255 - mrow[x * 4 + 3];
                    for (var c = 0; c < 4; c++) row[x * 4 + c] = (byte)(row[x * 4 + c] * keep / 255);
                }
                Marshal.Copy(row, 0, a.Scan0 + y * a.Stride, a.Stride);
            }
        }
        finally
        {
            icon.UnlockBits(a);
            mask.UnlockBits(m);
        }
    }

    // ---- Layer builders --------------------------------------------------------------------

    private static Layer Fill(string d) => new(Kind.Fill, () => Svg.Parse(d));
    private static Layer Stroke(string d, float width, bool round = false) => new(Kind.Stroke, () => Svg.Parse(d), width, round);
    private static Layer Cut(string d, float width) => new(Kind.CutStroke, () => Svg.Parse(d), width);
    private static Layer FillRect(float x, float y, float w, float h, float r) => new(Kind.Fill, () => Depth.Round(new RectangleF(x, y, w, h), r));
    private static Layer StrokeRect(float x, float y, float w, float h, float r, float width) => new(Kind.Stroke, () => Depth.Round(new RectangleF(x, y, w, h), r), width);
    private static Layer FillCircle(float cx, float cy, float r) => new(Kind.Fill, () => Circle(cx, cy, r));
    private static Layer CutCircle(float cx, float cy, float r) => new(Kind.CutFill, () => Circle(cx, cy, r));
    private static Layer StrokeCircle(float cx, float cy, float r, float width) => new(Kind.Stroke, () => Circle(cx, cy, r), width);

    private static GraphicsPath Circle(float cx, float cy, float r)
    {
        var path = new GraphicsPath();
        path.AddEllipse(cx - r, cy - r, 2 * r, 2 * r);
        return path;
    }
}

/// <summary>Reads SVG path data (M L H V C S Q T A Z, absolute and relative) into a GraphicsPath.</summary>
internal static class Svg
{
    public static GraphicsPath Parse(string d)
    {
        var path = new GraphicsPath(FillMode.Winding);
        var reader = new Reader(d);
        PointF current = default, start = default, lastControl = default;
        var command = ' ';
        var previous = ' ';
        while (reader.More())
        {
            if (reader.PeekCommand() is { } next)
            {
                command = next;
                reader.Skip();
            }
            var relative = char.IsLower(command);
            var origin = relative ? current : PointF.Empty;
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                {
                    var p = Add(origin, reader.Point());
                    path.StartFigure();
                    current = start = p;
                    command = relative ? 'l' : 'L';   // later pairs are line-tos
                    previous = 'M';
                    continue;
                }
                case 'L':
                {
                    var p = Add(origin, reader.Point());
                    path.AddLine(current, p);
                    current = p;
                    break;
                }
                case 'H':
                {
                    var x = reader.Number() + (relative ? current.X : 0);
                    var p = new PointF(x, current.Y);
                    path.AddLine(current, p);
                    current = p;
                    break;
                }
                case 'V':
                {
                    var y = reader.Number() + (relative ? current.Y : 0);
                    var p = new PointF(current.X, y);
                    path.AddLine(current, p);
                    current = p;
                    break;
                }
                case 'C':
                {
                    PointF c1 = Add(origin, reader.Point()), c2 = Add(origin, reader.Point()), p = Add(origin, reader.Point());
                    path.AddBezier(current, c1, c2, p);
                    lastControl = c2;
                    current = p;
                    break;
                }
                case 'S':
                {
                    var c1 = "CS".Contains(char.ToUpperInvariant(previous)) ? Reflect(lastControl, current) : current;
                    PointF c2 = Add(origin, reader.Point()), p = Add(origin, reader.Point());
                    path.AddBezier(current, c1, c2, p);
                    lastControl = c2;
                    current = p;
                    break;
                }
                case 'Q':
                {
                    PointF q = Add(origin, reader.Point()), p = Add(origin, reader.Point());
                    AddQuad(path, current, q, p);
                    lastControl = q;
                    current = p;
                    break;
                }
                case 'T':
                {
                    var q = "QT".Contains(char.ToUpperInvariant(previous)) ? Reflect(lastControl, current) : current;
                    var p = Add(origin, reader.Point());
                    AddQuad(path, current, q, p);
                    lastControl = q;
                    current = p;
                    break;
                }
                case 'A':
                {
                    var rx = reader.Number();
                    var ry = reader.Number();
                    var rotation = reader.Number();
                    var large = reader.Flag();
                    var sweep = reader.Flag();
                    var p = Add(origin, reader.Point());
                    AddArc(path, current, rx, ry, rotation, large, sweep, p);
                    current = p;
                    break;
                }
                case 'Z':
                    path.CloseFigure();
                    current = start;
                    previous = 'Z';
                    command = ' ';
                    continue;
                default:
                    reader.Skip();
                    continue;
            }
            previous = command;
        }
        return path;
    }

    private static PointF Add(PointF a, PointF b) => new(a.X + b.X, a.Y + b.Y);

    private static PointF Reflect(PointF control, PointF about) => new(2 * about.X - control.X, 2 * about.Y - control.Y);

    private static void AddQuad(GraphicsPath path, PointF p0, PointF q, PointF p)
    {
        var c1 = new PointF(p0.X + 2f / 3f * (q.X - p0.X), p0.Y + 2f / 3f * (q.Y - p0.Y));
        var c2 = new PointF(p.X + 2f / 3f * (q.X - p.X), p.Y + 2f / 3f * (q.Y - p.Y));
        path.AddBezier(p0, c1, c2, p);
    }

    /// <summary>SVG elliptical arc (endpoint form) as cubic Béziers, per the SVG implementation notes.</summary>
    private static void AddArc(GraphicsPath path, PointF p0, float rx, float ry, float rotationDeg, bool large, bool sweep, PointF p1)
    {
        if (p0 == p1) return;
        rx = Math.Abs(rx);
        ry = Math.Abs(ry);
        if (rx < 1e-6 || ry < 1e-6)
        {
            path.AddLine(p0, p1);
            return;
        }
        var phi = rotationDeg * Math.PI / 180;
        double cos = Math.Cos(phi), sin = Math.Sin(phi);
        double dx = (p0.X - p1.X) / 2.0, dy = (p0.Y - p1.Y) / 2.0;
        double x1 = cos * dx + sin * dy, y1 = -sin * dx + cos * dy;
        double rxs = rx * rx, rys = ry * ry;
        var lambda = x1 * x1 / rxs + y1 * y1 / rys;
        if (lambda > 1)
        {
            var s = Math.Sqrt(lambda);
            rx = (float)(rx * s);
            ry = (float)(ry * s);
            rxs = rx * rx;
            rys = ry * ry;
        }
        var num = rxs * rys - rxs * y1 * y1 - rys * x1 * x1;
        var den = rxs * y1 * y1 + rys * x1 * x1;
        var coef = Math.Sqrt(Math.Max(0, num / den)) * (large == sweep ? -1 : 1);
        double cxp = coef * rx * y1 / ry, cyp = coef * -ry * x1 / rx;
        double cx = cos * cxp - sin * cyp + (p0.X + p1.X) / 2.0;
        double cy = sin * cxp + cos * cyp + (p0.Y + p1.Y) / 2.0;
        var theta1 = Angle(1, 0, (x1 - cxp) / rx, (y1 - cyp) / ry);
        var delta = Angle((x1 - cxp) / rx, (y1 - cyp) / ry, (-x1 - cxp) / rx, (-y1 - cyp) / ry);
        if (!sweep && delta > 0) delta -= 2 * Math.PI;
        else if (sweep && delta < 0) delta += 2 * Math.PI;
        var segments = (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2));
        var step = delta / segments;
        var k = 4.0 / 3.0 * Math.Tan(step / 4);
        var from = p0;
        for (var i = 0; i < segments; i++)
        {
            var a1 = theta1 + i * step;
            var a2 = a1 + step;
            PointF E(double a) => new((float)(cx + rx * Math.Cos(a) * cos - ry * Math.Sin(a) * sin),
                                      (float)(cy + rx * Math.Cos(a) * sin + ry * Math.Sin(a) * cos));
            PointF D(double a) => new((float)(-rx * Math.Sin(a) * cos - ry * Math.Cos(a) * sin),
                                      (float)(-rx * Math.Sin(a) * sin + ry * Math.Cos(a) * cos));
            var to = i == segments - 1 ? p1 : E(a2);
            var d1 = D(a1);
            var d2 = D(a2);
            var c1 = new PointF((float)(from.X + k * d1.X), (float)(from.Y + k * d1.Y));
            var c2 = new PointF((float)(to.X - k * d2.X), (float)(to.Y - k * d2.Y));
            path.AddBezier(from, c1, c2, to);
            from = to;
        }
    }

    private static double Angle(double ux, double uy, double vx, double vy)
    {
        var a = Math.Atan2(uy, ux);
        var b = Math.Atan2(vy, vx);
        var d = b - a;
        while (d > Math.PI) d -= 2 * Math.PI;
        while (d < -Math.PI) d += 2 * Math.PI;
        return d;
    }

    private sealed class Reader(string text)
    {
        private int _i;

        public bool More()
        {
            SkipSeparators();
            return _i < text.Length;
        }

        public char? PeekCommand()
        {
            SkipSeparators();
            return _i < text.Length && char.IsLetter(text[_i]) && text[_i] is not ('e' or 'E') ? text[_i] : null;
        }

        public void Skip() => _i++;

        public PointF Point() => new(Number(), Number());

        public bool Flag()
        {
            SkipSeparators();
            var flag = text[_i] == '1';
            _i++;
            return flag;
        }

        public float Number()
        {
            SkipSeparators();
            var start = _i;
            if (_i < text.Length && text[_i] is '+' or '-') _i++;
            var dot = false;
            while (_i < text.Length)
            {
                var c = text[_i];
                if (char.IsDigit(c)) _i++;
                else if (c == '.' && !dot) { dot = true; _i++; }
                else if (c is 'e' or 'E' && _i + 1 < text.Length && (char.IsDigit(text[_i + 1]) || text[_i + 1] is '-' or '+'))
                {
                    _i += 2;
                    while (_i < text.Length && char.IsDigit(text[_i])) _i++;
                    break;
                }
                else break;
            }
            return float.Parse(text.AsSpan(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private void SkipSeparators()
        {
            while (_i < text.Length && (char.IsWhiteSpace(text[_i]) || text[_i] == ',')) _i++;
        }
    }
}
