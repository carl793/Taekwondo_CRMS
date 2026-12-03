using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

// NTA_UI_SCROLL=folder: the Reports page on screen, scrolled the way the mouse wheel does (Angga, 2026-12-01:
// "the graphs and KPIs get bugged while scrolling"). Each step is pictured at once, after 40 ms, and settled;
// the settled picture is compared with a full repaint, so anything left broken shows as changed pixels.
static class ScrollCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dest, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool WaitMessage();

    static Bitmap Grab(Rectangle screen)
    {
        var bmp = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        var dest = g.GetHdc();
        var src = GetDC(IntPtr.Zero);
        try { BitBlt(dest, 0, 0, screen.Width, screen.Height, src, screen.X, screen.Y, 0x00CC0020 | 0x40000000); }
        finally { ReleaseDC(IntPtr.Zero, src); g.ReleaseHdc(dest); }
        return bmp;
    }

    static void Wait(double ms)
    {
        using var wake = new System.Windows.Forms.Timer { Interval = 10 };
        wake.Start();
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms) { WaitMessage(); Application.DoEvents(); }
    }

    /// <summary>Pixels that differ by more than a little (anti-aliasing noise is ignored).</summary>
    static int Differ(Bitmap a, Bitmap b)
    {
        var n = 0;
        for (var y = 0; y < a.Height; y += 2)
            for (var x = 0; x < a.Width; x += 2)
            {
                Color p = a.GetPixel(x, y), q = b.GetPixel(x, y);
                if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 24) n++;
            }
        return n * 4;
    }

    static void Save(string folder, string name, params Bitmap[] frames)
    {
        var w = frames[0].Width / 2; var h = frames[0].Height / 2;
        using var strip = new Bitmap(frames.Length * (w + 6), h);
        using (var g = Graphics.FromImage(strip))
        {
            g.Clear(Color.FromArgb(40, 40, 40));
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            for (var i = 0; i < frames.Length; i++) g.DrawImage(frames[i], i * (w + 6), 0, w, h);
        }
        strip.Save(Path.Combine(folder, name), ImageFormat.Png);
    }

    public static void Run(Assembly desk, object services, string folder)
    {
        Directory.CreateDirectory(folder);
        var work = Screen.PrimaryScreen!.WorkingArea;
        using var form = (Form)desk.GetType("NTA_CRMS.MainForm", true)!.GetConstructors(Any).First(c => c.GetParameters().Length == 2).Invoke([services, null]);
        form.StartPosition = FormStartPosition.Manual;
        form.Location = work.Location;
        form.Size = new Size(Math.Min(1366, work.Width), Math.Min(768, work.Height));
        form.TopMost = true;
        form.Show();
        form.Activate();
        Wait(2000);
        var navs = (List<Button>)Field(form, "_open");
        navs.First(b => b.Name == "btnNavReports").PerformClick();
        Wait(6000);   // the report loads and draws its graphs
        var views = (System.Collections.IDictionary)Field(form, "_views");
        var reports = ((TabControl)Field(views[navs.First(b => b.Name == "btnNavReports")]!, "tabModule")).TabPages[0].Controls[0];
        var scroll = (Panel)Field(reports, "pnlScroll");
        var area = scroll.RectangleToScreen(scroll.ClientRectangle);
        Console.WriteLine($"      page {scroll.DisplayRectangle.Height} px tall in a {scroll.ClientSize.Height} px view");
        var centre = new Point(area.X + area.Width / 2, area.Y + area.Height / 2);
        var lParam = (IntPtr)((centre.Y << 16) | (centre.X & 0xFFFF));
        var worst = 0;
        var times = new List<double>();
        for (var step = 1; step <= 8; step++)
        {
            var down = step <= 6;
            var sw = Stopwatch.StartNew();
            SendMessage(scroll.Handle, 0x020A, (IntPtr)((down ? -120 : 120) << 16), lParam);   // WM_MOUSEWHEEL
            var stepMs = sw.Elapsed.TotalMilliseconds;
            var atOnce = Grab(area);
            Wait(40);
            var soon = Grab(area);
            Wait(400);
            times.Add(sw.Elapsed.TotalMilliseconds);
            var settled = Grab(area);
            scroll.Refresh();   // a full, clean repaint of what is now in view
            Wait(200);
            var clean = Grab(area);
            var left = Differ(settled, clean);
            worst = Math.Max(worst, left);
            Console.WriteLine($"      step {step} ({(down ? "down" : "up")}, now at {-scroll.AutoScrollPosition.Y} px, the step took {stepMs:0} ms): " +
                              $"differ from a full repaint: at once {Differ(atOnce, clean):#,##0} px, after 40 ms {Differ(soon, clean):#,##0}, settled {left:#,##0}");
            if (step is 1 or 3 or 7) Save(folder, $"scroll-step{step}.png", atOnce, soon, settled, clean);
            foreach (var b in new[] { atOnce, soon, settled, clean }) b.Dispose();
        }
        Console.WriteLine($"      worst settled difference: {worst:#,##0} px (pictures: at once | 40 ms | settled | full repaint)");
        form.TopMost = false;
        form.Close();
    }
}
