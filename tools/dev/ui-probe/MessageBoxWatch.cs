using System.Runtime.InteropServices;
using System.Text;

/// <summary>Reads and closes any message box this process shows, so it is reported instead of blocking the run.</summary>
static class MessageBoxWatch
{
    public static readonly List<string> Seen = new();

    /// <summary>Set to a .png path: the next message box is pictured there before it is closed (documentation pictures).</summary>
    public static volatile string NextShot;

    public static void Start() => new Thread(() =>
    {
        while (true)
        {
            Thread.Sleep(300);
            EnumWindows((h, _) =>
            {
                GetWindowThreadProcessId(h, out var pid);
                if (pid != Environment.ProcessId || Class(h) != "#32770" || !IsWindowVisible(h)) return true;
                var text = new StringBuilder(Text(h));
                EnumChildWindows(h, (c, _) => { if (Class(c) == "Static" && Text(c).Length > 0) text.Append(" | ").Append(Text(c)); return true; }, IntPtr.Zero);
                var line = text.ToString().Replace("\r", " ").Replace("\n", " ");
                lock (Seen) Seen.Add(line);
                Console.WriteLine("      MESSAGE BOX: " + line);
                if (NextShot is { } shot)
                {
                    NextShot = null;
                    Picture(h, shot);
                }
                PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE
                Thread.Sleep(200);
                if (IsWindow(h)) PostMessage(h, 0x0111, (IntPtr)7, IntPtr.Zero);   // Yes/No boxes have no close: answer No
                return true;
            }, IntPtr.Zero);
        }
    }) { IsBackground = true }.Start();

    static void Picture(IntPtr h, string path)
    {
        try
        {
            GetWindowRect(h, out var r);
            using var bmp = new System.Drawing.Bitmap(r.Right - r.Left, r.Bottom - r.Top);
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                var dc = g.GetHdc();
                PrintWindow(h, dc, 2);   // PW_RENDERFULLCONTENT: works off-screen too
                g.ReleaseHdc(dc);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        catch (Exception ex) { Console.WriteLine("      (message box picture failed: " + ex.Message + ")"); }
    }

    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);

    static string Class(IntPtr h) { var s = new StringBuilder(64); GetClassName(h, s, 64); return s.ToString(); }
    static string Text(IntPtr h) { var s = new StringBuilder(1024); GetWindowText(h, s, 1024); return s.ToString(); }

    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
}
