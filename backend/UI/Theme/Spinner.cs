using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// The loading state (iOS's activity indicator): twelve spokes turning on a small raised badge in the
/// middle of the page. It shows only when a load takes longer than 180 ms (quick loads never flash it),
/// fades in, and fades out as soon as the data is there. <see cref="DataTabBase"/> runs it for every list.
/// </summary>
internal sealed class Spinner : Control
{
    private const int Spokes = 12;
    private const int ShowAfterMs = 180;

    private readonly System.Windows.Forms.Timer _turn = new() { Interval = 75 };   // about one turn a second
    private int _step;
    private float _alpha = 1f;

    private Spinner()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        TabStop = false;
        Skin.SetRole(this, Role.Skip);   // painted here, not by the skin
        _turn.Tick += (_, _) =>
        {
            _step = (_step + 1) % Spokes;
            Invalidate();
        };
    }

    // ---- One per page ----------------------------------------------------------------------------------

    private sealed class Pending
    {
        public System.Windows.Forms.Timer? Wait;
        public Spinner? Shown;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Pending> Pages = new();

    /// <summary>A load started on <paramref name="page"/>: the spinner appears if it is still loading in 180 ms.</summary>
    public static void Begin(Control page)
    {
        if (!Skin.On) return;
        var state = Pages.GetValue(page, _ => new Pending());
        if (state.Shown is not null || state.Wait is not null) return;
        var wait = new System.Windows.Forms.Timer { Interval = ShowAfterMs };
        state.Wait = wait;
        wait.Tick += (_, _) =>
        {
            wait.Stop();
            wait.Dispose();
            state.Wait = null;
            if (page.IsDisposed || !page.UseWaitCursor || !page.Visible) return;   // finished meanwhile
            state.Shown = Show(page);
        };
        wait.Start();
    }

    /// <summary>The load finished: the spinner fades out (or never appears).</summary>
    public static void End(Control page)
    {
        if (!Pages.TryGetValue(page, out var state)) return;
        if (state.Wait is { } wait)
        {
            wait.Stop();
            wait.Dispose();
            state.Wait = null;
        }
        if (state.Shown is not { } spinner) return;
        state.Shown = null;
        if (!Motion.On || spinner.IsDisposed)
        {
            spinner.Remove();
            return;
        }
        var from = spinner._alpha;
        Motion.Run(spinner, 150, p =>
        {
            if (spinner.IsDisposed) throw new ObjectDisposedException(nameof(Spinner));
            spinner._alpha = (float)(from * (1 - p));
            spinner.Invalidate();
        }, spinner.Remove);
    }

    private static Spinner Show(Control page)
    {
        var size = Skin.Px(page, 76);
        var spinner = new Spinner
        {
            Size = new Size(size, size),
            Location = new Point((page.ClientSize.Width - size) / 2, (page.ClientSize.Height - size) / 2),
            Anchor = AnchorStyles.None
        };
        page.Controls.Add(spinner);
        spinner.BringToFront();
        spinner._turn.Start();
        if (Motion.On)
        {
            spinner._alpha = 0f;
            Motion.Run(spinner, 150, p =>
            {
                if (spinner.IsDisposed) throw new ObjectDisposedException(nameof(Spinner));
                spinner._alpha = (float)p;
                spinner.Invalidate();
            });
        }
        return spinner;
    }

    private void Remove()
    {
        if (IsDisposed) return;
        Motion.Stop(this);
        _turn.Stop();
        Parent?.Controls.Remove(this);
        Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _turn.Dispose();
        base.Dispose(disposing);
    }

    // ---- Painting ----------------------------------------------------------------------------------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var look = Look.Current;
        var s = Skin.Scale(this);
        Skin.Backdrop(this, g, ClientRectangle);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // The badge, raised like the rest of the skin, with room around it for its shadow.
        var margin = (int)Math.Round(12 * s);
        var badge = Rectangle.Inflate(ClientRectangle, -margin, -margin);
        var radius = 16 * s;
        if (_alpha >= 0.99f)
        {
            Depth.Outer(g, badge, radius, look.RaiseSm, s);
            Depth.Face(g, badge, radius, look.FaceA, look.FaceB);
            Depth.Inner(g, badge, radius, look.BevelShades, s);
        }
        else
        {
            Depth.Outer(g, badge, radius, Painters.Faded(look.RaiseSm, _alpha), s);
            Depth.Face(g, badge, radius, Color.FromArgb((int)(255 * _alpha), look.FaceA), Color.FromArgb((int)(255 * _alpha), look.FaceB));
        }
        // Twelve spokes, the newest darkest, fading round the circle.
        var center = new PointF(badge.X + badge.Width / 2f, badge.Y + badge.Height / 2f);
        float inner = 7 * s, outer = 14 * s;
        using var pen = new Pen(look.Ink, 2.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        for (var i = 0; i < Spokes; i++)
        {
            var age = (_step - i + Spokes) % Spokes;   // 0 = the newest
            var strength = 1f - age / (float)Spokes * 0.85f;
            pen.Color = Color.FromArgb((int)(255 * strength * _alpha), look.Ink);
            var angle = i * (Math.PI * 2 / Spokes) - Math.PI / 2;
            var (cos, sin) = ((float)Math.Cos(angle), (float)Math.Sin(angle));
            g.DrawLine(pen, center.X + cos * inner, center.Y + sin * inner, center.X + cos * outer, center.Y + sin * outer);
        }
    }
}
