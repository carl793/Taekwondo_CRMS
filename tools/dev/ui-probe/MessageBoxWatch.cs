using System.Runtime.InteropServices;
using System.Text;

/// <summary>Reads and closes any message box this process shows, so it is reported instead of blocking the run.</summary>
static class MessageBoxWatch
{
    public static readonly List<string> Seen = new();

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
                PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE
                Thread.Sleep(200);
                if (IsWindow(h)) PostMessage(h, 0x0111, (IntPtr)7, IntPtr.Zero);   // Yes/No boxes have no close: answer No
                return true;
            }, IntPtr.Zero);
        }
    }) { IsBackground = true }.Start();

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
