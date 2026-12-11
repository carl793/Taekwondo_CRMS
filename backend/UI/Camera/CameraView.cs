using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NTA_CRMS.UI.Theme;
using OpenCvSharp;
using Size = System.Drawing.Size;
using Point = System.Drawing.Point;

namespace NTA_CRMS.UI.Camera;

/// <summary>What the camera is doing.</summary>
public enum CameraState { Off, Starting, Running, Failed }

/// <summary>
/// The PC's camera, live (a webcam or the built-in camera, through OpenCV: DirectShow, else Media Foundation).
/// It shows the picture mirrored, like a mirror, while every frame it keeps or reads is the true, unmirrored one.
/// Optionally it reads QR codes from the frames (ZXing, <see cref="QrReading"/>) and reports each new code once.
///
/// One thread per camera session opens the camera, reads it and closes it again, so the camera is never used from
/// two threads, and a camera that hangs can't be released while it is still being read. The camera turns on only
/// when <see cref="Start"/> is called and off with <see cref="Stop"/> or when the window closes.
/// Painted here (the skin leaves it alone).
/// </summary>
public sealed class CameraView : Control
{
    /// <summary>Tests and the screenshot probe set this: the view never opens a real camera, it shows a placeholder.</summary>
    public static bool Disabled { get; set; }

    /// <summary>One camera session: its own stop flag, so an old session that is slow to end can't touch a new one.</summary>
    private sealed class Session
    {
        public volatile bool Stop;
        public int RepaintPosted;
        public Thread? Thread;
        /// <summary>The camera to go back to when this one isn't there ("Switch camera" on a PC with one camera).</summary>
        public int? Fallback;
        public string? Notice;
    }

    private readonly object _gate = new();
    private Session? _session;
    private Bitmap? _frame;
    private string _status = "Camera off";
    private string? _lastCode;
    private DateTime _lastCodeAt;

    public CameraView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Skin.SetRole(this, Role.Skip);
        Size = new Size(320, 240);
        TabStop = false;
    }

    /// <summary>Read QR codes from the picture (check-in). Off for taking photos.</summary>
    [DefaultValue(false)]
    public bool ScanCodes { get; set; }

    /// <summary>Draws a round face guide (photos) instead of the square code guide.</summary>
    [DefaultValue(false)]
    public bool FaceGuide { get; set; }

    /// <summary>Which camera (0 = the first). <see cref="NextCamera"/> moves on.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CameraIndex { get; private set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CameraState Status { get; private set; }

    [Browsable(false)]
    public bool IsRunning => Status == CameraState.Running;

    /// <summary>A QR code was read (on the UI thread). The same code is reported again only after a pause.</summary>
    public event Action<string>? CodeRead;

    /// <summary>
    /// The camera is starting, running, off, or failed (with the reason), on the UI thread. While running, the text
    /// is empty or a notice (e.g. "Only one camera was found.").
    /// </summary>
    public event Action<CameraState, string>? StatusChanged;

    /// <summary>Turns the camera on. A camera other than the first that isn't there falls back to the first.</summary>
    public void Start(int cameraIndex = 0) => Start(cameraIndex, cameraIndex == 0 ? null : 0, null);

    /// <summary>Tries the next camera (a PC with a webcam AND a built-in camera); with only one, it stays on that one.</summary>
    public void NextCamera()
    {
        var next = CameraIndex >= 3 ? 0 : CameraIndex + 1;
        Start(next, CameraIndex, "Only one camera was found.");
    }

    private void Start(int cameraIndex, int? fallback, string? notice)
    {
        Stop();
        CameraIndex = cameraIndex;
        if (Disabled)
        {
            SetStatus(CameraState.Off, "Camera preview");
            return;
        }
        var session = new Session { Fallback = fallback == cameraIndex ? null : fallback, Notice = notice };
        _session = session;
        SetStatus(CameraState.Starting, "Starting the camera…");
        session.Thread = new Thread(() => Run(session, cameraIndex)) { IsBackground = true, Name = "Camera" };
        session.Thread.Start();
    }

    /// <summary>Turns the camera off (its light goes out).</summary>
    public void Stop()
    {
        var session = _session;
        _session = null;
        if (session is not null)
        {
            session.Stop = true;
            // The session's thread closes its own camera; wait a little so the light is off when this returns.
            if (session.Thread is { } thread && thread != Thread.CurrentThread) thread.Join(1500);
        }
        lock (_gate)
        {
            _frame?.Dispose();
            _frame = null;
        }
        if (session is not null && !IsDisposed) SetStatus(CameraState.Off, "Camera off");
    }

    /// <summary>A copy of the current picture, unmirrored (null when the camera isn't showing anything).</summary>
    public Bitmap? TakeFrame()
    {
        lock (_gate) return _frame is null ? null : new Bitmap(_frame);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Stop();
        base.Dispose(disposing);
    }

    // ---- The camera's thread ------------------------------------------------------------------

    private void Run(Session session, int index)
    {
        VideoCapture? capture = null;
        try
        {
            try
            {
                capture = Open(index);
            }
            catch (Exception ex) when (ex is DllNotFoundException or TypeInitializationException or BadImageFormatException or OpenCVException or SEHException)
            {
                Post(session, () => SetStatus(CameraState.Failed, "The camera can't be used on this PC (its camera support files are missing)."));
                return;
            }
            if (capture is null)
            {
                if (session.Fallback is { } back)
                    Post(session, () => Start(back, null, session.Notice ?? (index == 0 ? null : $"Camera {index + 1} isn't available.")));
                else
                    Post(session, () => SetStatus(CameraState.Failed, index == 0 ? "No camera found, or another app is using it." : $"Camera {index + 1} isn't available."));
                return;
            }
            if (session.Stop) return;
            var notice = session.Fallback is null ? session.Notice : null;   // a switch that worked needs no notice
            Post(session, () => SetStatus(CameraState.Running, notice ?? ""));

            using var mat = new Mat();
            using var bgr = new Mat();
            using var gray = new Mat();
            var count = 0;
            var misses = 0;
            while (!session.Stop)
            {
                bool read;
                try { read = capture.Read(mat) && !mat.Empty(); }
                catch (Exception) { read = false; }
                if (!read)
                {
                    if (++misses > 60)
                    {
                        Post(session, () => SetStatus(CameraState.Failed, "The camera stopped sending pictures (unplugged, or taken by another app)."));
                        return;
                    }
                    Thread.Sleep(30);
                    continue;
                }
                misses = 0;
                var frame = AsBgr(mat, bgr);
                var bitmap = ToBitmap(frame);
                lock (_gate)
                {
                    if (session.Stop)
                    {
                        bitmap.Dispose();
                        break;
                    }
                    _frame?.Dispose();
                    _frame = bitmap;
                }
                if (Interlocked.Exchange(ref session.RepaintPosted, 1) == 0)
                    Post(session, () =>
                    {
                        Interlocked.Exchange(ref session.RepaintPosted, 0);
                        Invalidate();
                    });

                // About 7 reads a second: quick enough to feel instant, light on an 8 GB laptop.
                if (ScanCodes && ++count % 4 == 0 && Decode(frame, gray) is { } text)
                    Post(session, () => Report(text));
            }
        }
        finally
        {
            try
            {
                capture?.Release();
                capture?.Dispose();
            }
            catch (Exception) { /* closing a camera that already went away */ }
        }
    }

    private static VideoCapture? Open(int index)
    {
        foreach (var api in new[] { VideoCaptureAPIs.DSHOW, VideoCaptureAPIs.MSMF })   // some cameras only answer Media Foundation
        {
            var capture = new VideoCapture(index, api);
            if (!capture.IsOpened())
            {
                capture.Dispose();
                continue;
            }
            // Compressed frames let most webcams send 720p at full speed over USB (ignored by cameras without it).
            if (api == VideoCaptureAPIs.DSHOW) capture.Set(VideoCaptureProperties.FourCC, FourCC.FromFourChars('M', 'J', 'P', 'G'));
            capture.Set(VideoCaptureProperties.FrameWidth, 1280);
            capture.Set(VideoCaptureProperties.FrameHeight, 720);
            return capture;
        }
        return null;
    }

    /// <summary>The frame as 8-bit BGR (what nearly every camera sends; grey or BGRA ones are converted).</summary>
    private static Mat AsBgr(Mat frame, Mat bgr)
    {
        if (frame.Type() == MatType.CV_8UC3) return frame;
        switch (frame.Channels())
        {
            case 1: Cv2.CvtColor(frame, bgr, ColorConversionCodes.GRAY2BGR); break;
            case 4: Cv2.CvtColor(frame, bgr, ColorConversionCodes.BGRA2BGR); break;
            default: frame.ConvertTo(bgr, MatType.CV_8UC3); break;
        }
        return bgr;
    }

    private static string? Decode(Mat frame, Mat gray)
    {
        try
        {
            Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
            var bytes = new byte[gray.Rows * gray.Cols];
            if (gray.IsContinuous()) Marshal.Copy(gray.Data, bytes, 0, bytes.Length);
            else for (var y = 0; y < gray.Rows; y++) Marshal.Copy(gray.Ptr(y), bytes, y * gray.Cols, gray.Cols);
            return QrReading.Read(bytes, gray.Cols, gray.Rows);
        }
        catch (Exception)
        {
            return null;   // a frame that can't be read is just skipped
        }
    }

    /// <summary>OpenCV's BGR picture as a 24-bit bitmap (the same byte order), row by row.</summary>
    private static Bitmap ToBitmap(Mat mat)
    {
        var bitmap = new Bitmap(mat.Cols, mat.Rows, PixelFormat.Format24bppRgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        try
        {
            var row = new byte[mat.Cols * 3];
            for (var y = 0; y < mat.Rows; y++)
            {
                Marshal.Copy(mat.Ptr(y), row, 0, row.Length);
                Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, row.Length);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return bitmap;
    }

    // ---- The UI thread ---------------------------------------------------------------------------

    /// <summary>Runs on the UI thread, unless this session was stopped meanwhile (a stopped camera says nothing more).</summary>
    private void Post(Session session, Action action)
    {
        if (session.Stop || IsDisposed || !IsHandleCreated) return;
        try
        {
            BeginInvoke(() =>
            {
                if (!session.Stop && !IsDisposed) action();
                else Interlocked.Exchange(ref session.RepaintPosted, 0);
            });
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException) { }
    }

    /// <summary>Each code once; the same code again after 3 seconds (an athlete who tries twice).</summary>
    private void Report(string text)
    {
        if (text == _lastCode && DateTime.UtcNow - _lastCodeAt < TimeSpan.FromSeconds(3)) return;
        _lastCode = text;
        _lastCodeAt = DateTime.UtcNow;
        CodeRead?.Invoke(text);
    }

    private void SetStatus(CameraState state, string text)
    {
        Status = state;
        _status = state == CameraState.Running ? "" : text;
        Invalidate();
        StatusChanged?.Invoke(state, text);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var s = DeviceDpi / 96f;
        var look = Look.Current;
        if (Skin.On) Skin.Backdrop(this, g, ClientRectangle);
        else g.Clear(Parent?.BackColor ?? UiKit.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var box = new Rectangle(0, 0, Width - 1, Height - 1);
        var radius = 14f * s;
        using var clip = Depth.Round(box, radius);
        var state = g.Save();
        g.SetClip(clip, CombineMode.Intersect);
        using (var dark = new SolidBrush(Color.FromArgb(28, 33, 27))) g.FillRectangle(dark, box);

        var showing = false;
        lock (_gate)
        {
            if (_frame is { } frame)
            {
                // Mirrored on screen only (it feels natural to the person in front of it).
                showing = true;
                var cover = Cover(frame.Size, box);
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.TranslateTransform(box.Width, 0);
                g.ScaleTransform(-1, 1);
                g.DrawImage(frame, cover);
                g.ResetTransform();
            }
        }
        if (showing) DrawGuide(g, box, s);
        else
        {
            using var font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold);
            TextRenderer.DrawText(g, _status.Length > 0 ? _status : "Starting the camera…", font, Rectangle.Inflate(box, -16, -16), Color.FromArgb(230, 226, 214),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
        g.Restore(state);

        if (Skin.On) Depth.Inner(g, box, radius, look.InsetSm, s);
    }

    /// <summary>Where to hold the code (a square with corner marks) or the face (a circle).</summary>
    private void DrawGuide(Graphics g, Rectangle box, float s)
    {
        using var pen = new Pen(Color.FromArgb(220, 248, 246, 238), 3f * s) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        var side = (int)(Math.Min(box.Width, box.Height) * (FaceGuide ? 0.78 : 0.62));
        var r = new Rectangle(box.X + (box.Width - side) / 2, box.Y + (box.Height - side) / 2, side, side);
        if (FaceGuide)
        {
            using var dash = new Pen(Color.FromArgb(170, 248, 246, 238), 2f * s) { DashStyle = DashStyle.Dash };
            g.DrawEllipse(dash, r);
            return;
        }
        var arm = side / 5;
        foreach (var (x, y, dx, dy) in new[] { (r.Left, r.Top, 1, 1), (r.Right, r.Top, -1, 1), (r.Left, r.Bottom, 1, -1), (r.Right, r.Bottom, -1, -1) })
        {
            g.DrawLine(pen, x, y, x + dx * arm, y);
            g.DrawLine(pen, x, y, x, y + dy * arm);
        }
    }

    private static Rectangle Cover(Size image, Rectangle box)
    {
        var scale = Math.Max(box.Width / (double)image.Width, box.Height / (double)image.Height);
        var w = (int)Math.Ceiling(image.Width * scale);
        var h = (int)Math.Ceiling(image.Height * scale);
        return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }
}
