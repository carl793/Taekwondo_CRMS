using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NTA_CRMS.Infrastructure;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// The skin's motion, modelled on iOS: short ease-out curves (no bounce) at up to 60 frames a second,
/// all on one shared clock, and only while something moves.
///   - <see cref="Crossfade"/>: moving to another screen (the sidebar, a module's tab pills). The old
///     screen fades out over the new one in 220 ms while drifting up 6 px. It is a picture in a borderless
///     layered window that Windows itself blends, run on its own thread, so it keeps its pace while the
///     app's thread binds and paints the new screen.
///   - <see cref="Press"/>: a button sinks into its pressed look in 90 ms and springs back in 240 ms.
///   - <see cref="Present"/>: a dialog fades in while rising 14 px into place (200 ms).
///   - <see cref="Spinner"/>: an activity indicator when a list takes longer than 180 ms to load.
/// Off with Ui:Animations = false (appsettings), with Windows' "Animation effects" switched off
/// (Settings → Accessibility → Visual effects, the counterpart of iOS's Reduce Motion), in the classic
/// look, and for windows that aren't on a screen (the UI probe). Everything then changes at once, as before.
/// </summary>
internal static class Motion
{
    [DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(int action, int param, out bool value, int winIni);

    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, int flags);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);

    private const int SpiGetClientAreaAnimation = 0x1042;
    private const int RdwInvalidate = 0x1, RdwUpdateNow = 0x100, RdwAllChildren = 0x80;

    private static readonly bool Setting = ReadSetting();

    private static bool ReadSetting()
    {
        try
        {
            return !string.Equals(AppConfig.Configuration["Ui:Animations"], "false", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;   // the Visual Studio designer can't read the settings
        }
    }

    /// <summary>Animations are on: the skin, the setting and Windows' own "Animation effects" all allow them.</summary>
    public static bool On
    {
        get
        {
            if (!Skin.On || !Setting) return false;
            try
            {
                return !SystemParametersInfo(SpiGetClientAreaAnimation, 0, out var on, 0) || on;
            }
            catch
            {
                return true;
            }
        }
    }

    // ---- The clock ----------------------------------------------------------------------------------

    private sealed class Tween
    {
        public required object Key;
        public required double Duration;
        public required long Start;
        public required Action<double> Step;
        public Action? Done;
    }

    private static readonly List<Tween> Running = new();
    private static System.Windows.Forms.Timer? _clock;

    /// <summary>
    /// Runs <paramref name="step"/> with the eased progress (0 → 1) for <paramref name="ms"/> milliseconds,
    /// then <paramref name="done"/>. A new animation with the same key replaces the running one.
    /// </summary>
    public static void Run(object key, double ms, Action<double> step, Action? done = null)
    {
        Stop(key);
        var tween = new Tween { Key = key, Duration = Math.Max(1, ms), Start = Stopwatch.GetTimestamp(), Step = step, Done = done };
        Running.Add(tween);
        Apply(tween, 0);
        if (_clock is null)
        {
            _clock = new System.Windows.Forms.Timer { Interval = 15 };   // the screen's pace (about 60 a second)
            _clock.Tick += (_, _) => Tick();
        }
        _clock.Start();
    }

    /// <summary>Ends an animation where it is (its last step and its end are not run).</summary>
    public static void Stop(object key)
    {
        for (var i = Running.Count - 1; i >= 0; i--)
            if (Equals(Running[i].Key, key)) Running.RemoveAt(i);
    }

    /// <summary>For the UI probe: milliseconds between the clock's ticks while something moved (60 a second is about 16).</summary>
    internal static readonly List<double> TickGaps = new();
    private static long _lastTick;

    private static void Tick()
    {
        var now = Stopwatch.GetTimestamp();
        if (_lastTick != 0)
            lock (TickGaps)
                if (TickGaps.Count < 4096) TickGaps.Add((now - _lastTick) * 1000.0 / Stopwatch.Frequency);
        _lastTick = now;
        foreach (var tween in Running.ToList())
        {
            if (!Running.Contains(tween)) continue;
            var t = Math.Min(1, (now - tween.Start) * 1000.0 / Stopwatch.Frequency / tween.Duration);
            if (!Apply(tween, t)) t = 1;   // its control went away
            if (t < 1) continue;
            Running.Remove(tween);
            End(tween);
        }
        if (Running.Count == 0)
        {
            _clock?.Stop();
            _lastTick = 0;
        }
    }

    /// <summary>For the UI probe: why the last animation stopped early (its control went away), if one did.</summary>
    internal static string? LastStop;

    private static bool Apply(Tween tween, double t)
    {
        try
        {
            tween.Step(Ease(t));
            return true;
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            LastStop = ex.GetType().Name + ": " + ex.Message;
            return false;
        }
    }

    private static void End(Tween tween)
    {
        try { tween.Done?.Invoke(); }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    /// <summary>
    /// The curve: cubic-bezier(0.2, 0.9, 0.3, 1), a quick start that settles softly, close to iOS's default
    /// spring without a bounce.
    /// </summary>
    public static double Ease(double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        const double x1 = 0.2, y1 = 0.9, x2 = 0.3, y2 = 1.0;
        static double Bezier(double u, double a, double b) => 3 * a * u * (1 - u) * (1 - u) + 3 * b * u * u * (1 - u) + u * u * u;
        // Solve x(u) = t for u (Newton, then bisection when the slope is flat), then return y(u).
        var u = t;
        for (var i = 0; i < 6; i++)
        {
            var x = Bezier(u, x1, x2) - t;
            var slope = 3 * x1 * (1 - u) * (1 - u) + 6 * (x2 - x1) * u * (1 - u) + 3 * (1 - x2) * u * u;
            if (Math.Abs(x) < 1e-5) break;
            if (Math.Abs(slope) < 1e-6) break;
            u = Math.Clamp(u - x / slope, 0, 1);
        }
        return Bezier(u, y1, y2);
    }

    /// <summary>True when the rectangle (screen coordinates) shows on a screen.</summary>
    private static bool OnScreen(Rectangle r) => Screen.AllScreens.Any(s => s.Bounds.IntersectsWith(r));

    /// <summary>Paints a window and everything in it now (not when the message queue gets to it).</summary>
    private static void PaintNow(Control c)
    {
        if (c.IsHandleCreated) RedrawWindow(c.Handle, IntPtr.Zero, IntPtr.Zero, RdwInvalidate | RdwUpdateNow | RdwAllChildren);
    }

    // ---- Moving to another screen --------------------------------------------------------------------

    private static Fade? _fade;

    /// <summary>
    /// Makes <paramref name="change"/> (showing another screen in <paramref name="area"/>) with a
    /// crossfade: a picture of the old screen covers the area, the new screen paints beneath it, then the
    /// picture fades out while drifting up. <paramref name="extra"/> widens the faded area (e.g. the title).
    /// </summary>
    public static void Crossfade(Control area, Action change, Control? extra = null)
    {
        if (!On || !area.IsHandleCreated || !area.Visible || area.FindForm() is not { Visible: true } form
            || form.WindowState == FormWindowState.Minimized)
        {
            change();
            return;
        }
        var rect = area.RectangleToScreen(area.ClientRectangle);
        if (extra is { IsHandleCreated: true, Visible: true }) rect = Rectangle.Union(rect, extra.RectangleToScreen(extra.ClientRectangle));
        if (rect.Width <= 0 || rect.Height <= 0 || !OnScreen(rect))
        {
            change();
            return;
        }
        _fade?.Cut();   // a quick second click ends the first fade at once

        Bitmap shot;
        try
        {
            shot = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(shot);
            g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
        }
        catch (Exception ex) when (ex is ArgumentException or System.ComponentModel.Win32Exception or ExternalException)
        {
            change();
            return;
        }
        var fade = new Fade(shot, rect, form.TopMost, 6 * Skin.Scale(area));
        _fade = fade;
        try
        {
            change();
        }
        finally
        {
            PaintNow(form);   // the new screen is fully painted before the picture starts to fade
            fade.Go();
        }
    }

    /// <summary>
    /// Dark mode on or off (<paramref name="change"/>) as one slow dissolve of the whole window, title bar included:
    /// a picture of the window in the old colours fades out, without drifting, over the window in the new ones.
    /// </summary>
    public static void Wash(Form form, Action change)
    {
        if (!On || !form.IsHandleCreated || !form.Visible || form.WindowState == FormWindowState.Minimized)
        {
            change();
            return;
        }
        var rect = FrameBounds(form);
        if (rect.Width <= 0 || rect.Height <= 0 || !OnScreen(rect))
        {
            change();
            return;
        }
        _fade?.Cut();
        Bitmap shot;
        try
        {
            shot = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(shot);
            g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
        }
        catch (Exception ex) when (ex is ArgumentException or System.ComponentModel.Win32Exception or ExternalException)
        {
            change();
            return;
        }
        var fade = new Fade(shot, rect, form.TopMost, 0, 420);
        _fade = fade;
        try
        {
            change();
        }
        finally
        {
            PaintNow(form);
            fade.Go();
        }
    }

    /// <summary>The window as seen on screen (without the invisible resize border Windows 10 and 11 add around it).</summary>
    private static Rectangle FrameBounds(Form form)
    {
        try
        {
            if (DwmGetWindowAttribute(form.Handle, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out var r, Marshal.SizeOf<NativeRect>()) == 0)
                return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
        }
        return form.Bounds;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out NativeRect value, int size);

    /// <summary>
    /// A crossfade on its own thread (as iOS runs animations outside the app's main thread): the picture
    /// keeps its pace while the app's thread binds and paints the new screen's data.
    /// </summary>
    /// <summary>For the UI probe: how the last crossfade started.</summary>
    internal static string? LastFade;

    private sealed class Fade
    {
        private readonly ManualResetEventSlim _shown = new(), _go = new();
        private volatile bool _cut;

        public Fade(Bitmap shot, Rectangle rect, bool topMost, float drift, double milliseconds = 220)
        {
            var thread = new Thread(() =>
            {
                using var layer = new Layer(shot) { Bounds = rect, TopMost = topMost };
                // Not owned (an owner on another thread would tie the two threads' input together): it is
                // shown on top without taking the focus, and clicks pass through it.
                layer.Show();
                // On top of its band, explicitly (showing without the focus doesn't promise that), still without the focus.
                const int NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10, ShowWindow = 0x40;
                SetWindowPos(layer.Handle, topMost ? new IntPtr(-1) : IntPtr.Zero, 0, 0, 0, 0, NoSize | NoMove | NoActivate | ShowWindow);
                layer.Update();
                _shown.Set();
                _go.Wait(2000);   // the new screen is painted beneath it first
                var clock = Stopwatch.StartNew();
                var last = clock.Elapsed.TotalMilliseconds;
                while (!_cut)
                {
                    var t = Math.Min(1, clock.Elapsed.TotalMilliseconds / milliseconds);
                    var p = Ease(t);
                    layer.Opacity = Math.Max(0, 0.999 * (1 - p));
                    layer.Top = rect.Top - (int)Math.Round(drift * p);
                    Application.DoEvents();
                    var now = clock.Elapsed.TotalMilliseconds;
                    lock (TickGaps)
                        if (TickGaps.Count < 4096) TickGaps.Add(now - last);
                    last = now;
                    if (t >= 1) break;
                    Thread.Sleep(10);
                }
                layer.Close();
            }) { IsBackground = true, Name = "Crossfade" };
            thread.SetApartmentState(ApartmentState.STA);
            var wait = Stopwatch.StartNew();
            thread.Start();
            var covered = _shown.Wait(500);   // the old screen is covered before it changes
            LastFade = $"picture shown {(covered ? "in" : "NOT within")} {wait.Elapsed.TotalMilliseconds:0} ms";
        }

        public void Go() => _go.Set();

        public void Cut()
        {
            _cut = true;
            _go.Set();
        }
    }

    /// <summary>The picture of the old screen: borderless, see-through to clicks, never activated.</summary>
    private sealed class Layer : Form
    {
        private const int WsExNoActivate = 0x08000000, WsExToolWindow = 0x80, WsExTransparent = 0x20;
        private readonly Bitmap _picture;

        public Layer(Bitmap picture)
        {
            _picture = picture;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ControlBox = false;
            Text = "";
            Opacity = 0.999;   // layered from the start: Windows blends it
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WsExNoActivate | WsExToolWindow | WsExTransparent;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e) =>
            e.Graphics.DrawImage(_picture, new Rectangle(0, 0, _picture.Width, _picture.Height), 0, 0, _picture.Width, _picture.Height, GraphicsUnit.Pixel);

        protected override void Dispose(bool disposing)
        {
            if (disposing) _picture.Dispose();
            base.Dispose(disposing);
        }
    }

    // ---- Opening a dialog ------------------------------------------------------------------------------

    /// <summary>A dialog (a modal form the skin attaches to) fades in while rising into place.</summary>
    public static void Present(Form form)
    {
        var rise = 0;
        var top = 0;
        form.Load += (_, _) =>
        {
            if (!On || !form.Modal) return;
            form.Opacity = 0;   // still hidden: it is shown fully painted, then fades in
            rise = (int)Math.Round(14 * Skin.Scale(form));
        };
        form.Shown += (_, _) =>
        {
            if (rise == 0) return;
            if (!OnScreen(form.Bounds))
            {
                form.Opacity = 1;
                return;
            }
            top = form.Top;
            form.Top = top + rise;
            PaintNow(form);
            Run(form, 200, p =>
            {
                form.Opacity = Math.Min(1, p);
                form.Top = top + (int)Math.Round(rise * (1 - p));
            }, () =>
            {
                form.Opacity = 1;   // no longer layered: Windows wants it painted again (ClearType text returns)
                form.Top = top;
                PaintNow(form);
            });
        };
        form.FormClosed += (_, _) => Stop(form);
    }

    // ---- Pressing a button -----------------------------------------------------------------------------

    /// <summary>Moves a button's press (0 = raised, 1 = pressed) towards <paramref name="down"/>, repainting it and its shadow.</summary>
    public static void Press(Control c, SkinState st, bool down)
    {
        var target = down ? 1f : 0f;
        var key = (c, "press");
        if (!On || !c.IsHandleCreated)
        {
            Stop(key);
            st.Press = target;
            return;
        }
        var from = st.Press;
        if (Math.Abs(from - target) < 0.001f) return;
        Run(key, down ? 90 : 240, p =>
        {
            if (c.IsDisposed) throw new ObjectDisposedException(c.Name);
            st.Press = (float)(from + (target - from) * p);
            c.Invalidate();
            Skin.InvalidateDecoration(c);
        });
    }
}
