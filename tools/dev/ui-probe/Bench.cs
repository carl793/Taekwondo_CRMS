using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;

// NTA_UI_BENCH=1: how fast the screens are and how much memory they take, on the Standard demo data.
// Run it twice to compare looks: as is (version 3), and with appsettings.Local.json beside the probe
// holding {"Ui":{"Look":"classic"}} (the plain look from before the overhaul). Nothing is checked.
// Painting is measured with DrawToBitmap (the window is off-screen, so Windows would not paint it).
static class Bench
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr process, uint flags);

    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;

    static string Memory()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var p = Process.GetCurrentProcess();
        p.Refresh();
        return $"private {p.PrivateMemorySize64 / 1048576.0:0} MB, working set {p.WorkingSet64 / 1048576.0:0} MB, " +
               $"managed {GC.GetTotalMemory(false) / 1048576.0:0} MB, GDI {GetGuiResources(p.Handle, 0)}, USER {GetGuiResources(p.Handle, 1)}";
    }

    /// <summary>Waits until the content has loaded (async loads show the wait cursor) and the queue is empty.</summary>
    static void Settle(Control content)
    {
        var waited = Stopwatch.StartNew();
        do Lab1Probe.Pump(20); while (content.UseWaitCursor && waited.Elapsed.TotalSeconds < 30);
        Lab1Probe.Pump(20);
    }

    /// <summary>Median milliseconds of <paramref name="runs"/> full repaints of the window.</summary>
    static double Paint(Form form, Bitmap bmp, int runs = 7)
    {
        var times = new List<double>();
        for (var i = 0; i < runs; i++)
        {
            var sw = Stopwatch.StartNew();
            form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        return times[times.Count / 2];
    }

    public static void Run(Assembly desk, object services)
    {
        Console.WriteLine($"      look: {(desk.GetType("NTA_CRMS.UI.Theme.Skin")!.GetProperty("On", Any)!.GetValue(null) is true ? "version 3 (skinned)" : "classic")}");
        Console.WriteLine($"      before the window: {Memory()}");
        // NTA_UI_BENCH=warm: first the background warm-up the app runs while the sign-in window is up (2026-12-07),
        // so the first visits are measured as they are after signing in. Otherwise every first visit is cold.
        if (Environment.GetEnvironmentVariable("NTA_UI_BENCH") == "warm")
        {
            var workstation = services.GetType().GetProperty("Workstation", Any)!.GetValue(services)!;
            var databases = workstation.GetType().GetProperty("Databases", Any)!.GetValue(workstation)!;
            var licences = workstation.GetType().GetProperty("Licences", Any)!.GetValue(workstation)!;
            var licence = licences.GetType().GetMethod("LoadLocal")!.Invoke(licences, null)!;
            var warm = Stopwatch.StartNew();
            desk.GetType("NTA_CRMS.UI.Warmup", true)!.GetMethod("Run", Any)!.Invoke(null, [databases, licence]);
            Console.WriteLine($"      warm-up (runs in the background during sign-in): {warm.Elapsed.TotalMilliseconds:0} ms");
        }
        var open = Stopwatch.StartNew();
        using var form = (Form)desk.GetType("NTA_CRMS.MainForm", true)!.GetConstructors(Any).First(c => c.GetParameters().Length == 2).Invoke([services, null]);
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.Location = new Point(-6000, -6000);
        form.Size = new Size(1366, 768);
        form.Show();
        var views = (System.Collections.IDictionary)Field(form, "_views");
        var first = ((TabControl)Field(views.Values.Cast<Control>().First(), "tabModule")).TabPages[0].Controls[0];
        Settle(first);
        Console.WriteLine($"      main window open with the Dashboard loaded: {open.Elapsed.TotalMilliseconds:0} ms");
        using var bmp = new Bitmap(form.Width, form.Height);
        Paint(form, bmp, 2);   // warm-up (fonts, brushes)

        var navigate = form.GetType().GetMethod("Navigate", Any)!;
        var navs = (List<Button>)Field(form, "_open");
        var rows = new List<(string Tab, double Switch, double Again, double Paint)>();
        // Each tab twice: the first visit (the tab is built and its queries run for the first time), then again
        // after the other tabs of its module (what moving back and forth costs).
        foreach (var nav in navs)
        {
            var sw = Stopwatch.StartNew();
            navigate.Invoke(form, [nav]);
            var tc = (TabControl)Field(views[nav]!, "tabModule");
            var firstVisit = new List<double>();
            for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < tc.TabPages.Count; i++)
            {
                if (pass == 1 && tc.TabPages.Count == 1)   // a module with one tab: come back to it from the dashboard
                {
                    navigate.Invoke(form, [navs[0]]);
                    Settle(((TabControl)Field(views[navs[0]]!, "tabModule")).TabPages[0].Controls[0]);
                    sw.Restart();
                    navigate.Invoke(form, [nav]);
                }
                else if (i > 0 || pass > 0) sw.Restart();
                tc.SelectedIndex = i;
                var content = tc.TabPages[i].Controls[0];
                Settle(content);
                var switched = sw.Elapsed.TotalMilliseconds;
                if (pass == 0)
                {
                    firstVisit.Add(switched);
                    continue;
                }
                rows.Add((tc.TabPages[i].Text, firstVisit[i], switched, Paint(form, bmp)));
                if (desk.GetType("NTA_CRMS.UI.Theme.Prof") is { } prof && new[] { "Dashboard", "Payments", "Promotion Tests", "Reports" }.Contains(tc.TabPages[i].Text))
                {
                    prof.GetMethod("Reset", Any)!.Invoke(null, null);
                    var ms = Paint(form, bmp, 5);
                    Console.WriteLine($"      PROFILE {tc.TabPages[i].Text}: {ms:0.0} ms per repaint; over 5 repaints: {prof.GetMethod("Report", Any)!.Invoke(null, null)}");
                }
            }
        }
        foreach (var (tab, switched, again, paint) in rows)
            Console.WriteLine($"      {tab,-24} first visit {switched,6:0} ms   again {again,6:0} ms   full repaint {paint,6:0.0} ms");
        Console.WriteLine($"      average: first visit {rows.Average(r => r.Switch):0} ms, again {rows.Average(r => r.Again):0} ms, full repaint {rows.Average(r => r.Paint):0.0} ms (slowest {rows.Max(r => r.Paint):0.0} ms)");

        // Scrolling the longest list (Attendance): repaint after each step down.
        var attendance = views.Values.Cast<Control>().SelectMany(v => ((TabControl)Field(v, "tabModule")).TabPages.Cast<TabPage>())
            .FirstOrDefault(p => p.Text.StartsWith("Attendance"));
        if (attendance is not null)
        {
            navigate.Invoke(form, [navs.First(b => b.Name == "btnNavAthletes")]);
            var tc = (TabControl)attendance.Parent!;
            tc.SelectedTab = attendance;
            var content = attendance.Controls[0];
            var dates = content.GetType().GetField("_dates", Any)!.GetValue(content)!;
            dates.GetType().GetMethod("Set", Any)!.Invoke(dates, [null, null, false]);   // any date: every check-in
            content.GetType().GetMethod("RefreshData")!.Invoke(content, null);
            Settle(content);
            var grid = (DataGridView)Field(content, "grid");
            var steps = new List<double>();
            for (var i = 0; i < 25 && grid.Rows.Count > 30; i++)
            {
                var sw = Stopwatch.StartNew();
                grid.FirstDisplayedScrollingRowIndex = Math.Min(grid.Rows.Count - 1, (i + 1) * 3);
                grid.DrawToBitmap(bmp, new Rectangle(0, 0, Math.Min(bmp.Width, grid.Width), Math.Min(bmp.Height, grid.Height)));
                steps.Add(sw.Elapsed.TotalMilliseconds);
            }
            if (steps.Count > 0)
                Console.WriteLine($"      scrolling Attendance ({grid.Rows.Count} rows): {steps.Average():0.0} ms per step, slowest {steps.Max():0.0} ms");
        }

        // A transaction at the counter: click an unpaid row, the counter is ready for the amount tendered.
        var payments = views.Values.Cast<Control>().SelectMany(v => ((TabControl)Field(v, "tabModule")).TabPages.Cast<TabPage>())
            .FirstOrDefault(p => p.Text.StartsWith("Payments"));
        if (payments is not null)
        {
            navigate.Invoke(form, [navs.First(b => b.Name == "btnNavPayments")]);
            ((TabControl)payments.Parent!).SelectedTab = payments;
            var content = payments.Controls[0];
            Settle(content);
            var grid = (DataGridView)Field(content, "grid");
            var counter = Field(content, "counter");
            var times = new List<double>();
            foreach (DataGridViewRow row in grid.Rows.Cast<DataGridViewRow>().Take(5))
            {
                var item = row.DataBoundItem!;
                var sw = Stopwatch.StartNew();
                counter.GetType().GetMethod("Begin", Any)!.Invoke(counter, [item.GetType().GetProperty("AthleteId")!.GetValue(item), null, item.GetType().GetProperty("ChargeId")!.GetValue(item)]);
                Lab1Probe.Pump(1);
                times.Add(sw.Elapsed.TotalMilliseconds);
            }
            if (times.Count > 0) Console.WriteLine($"      unpaid row into the counter: {times.Average():0} ms on average ({times.Count} rows)");
        }
        Console.WriteLine($"      after every tab: {Memory()}");
        form.Close();
    }
}
