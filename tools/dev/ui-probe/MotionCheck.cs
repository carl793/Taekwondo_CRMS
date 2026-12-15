using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

// NTA_UI_MOTION=folder: shows the main window ON SCREEN for about half a minute and checks the four
// animations (the screen change, a button press, a dialog opening, the loading spinner). Each is timed
// once without pictures (taking a picture of the screen holds the app's thread, which would slow the
// frames it measures), then shown again while picture strips are saved in the folder.
static class MotionCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dest, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);

    /// <summary>The screen as it shows, layered windows included (the fading picture and a fading dialog are layered).</summary>
    static Bitmap Grab(Rectangle screen)
    {
        const int SrcCopy = 0x00CC0020, CaptureBlt = 0x40000000;
        var bmp = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        var dest = g.GetHdc();
        var src = GetDC(IntPtr.Zero);
        try { BitBlt(dest, 0, 0, screen.Width, screen.Height, src, screen.X, screen.Y, SrcCopy | CaptureBlt); }
        finally
        {
            ReleaseDC(IntPtr.Zero, src);
            g.ReleaseHdc(dest);
        }
        return bmp;
    }

    /// <summary>Frames side by side (scaled to <paramref name="width"/> each), with their times.</summary>
    static void Strip(string path, List<(double Ms, Bitmap Frame)> frames, int width)
    {
        if (frames.Count == 0) return;
        var scale = width / (double)frames[0].Frame.Width;
        var h = (int)(frames[0].Frame.Height * scale);
        using var strip = new Bitmap(frames.Count * (width + 8), h + 22);
        using (var g = Graphics.FromImage(strip))
        {
            g.Clear(Color.FromArgb(40, 40, 40));
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            using var font = new Font("Segoe UI", 9f);
            for (var i = 0; i < frames.Count; i++)
            {
                g.DrawImage(frames[i].Frame, i * (width + 8), 22, width, h);
                g.DrawString($"{frames[i].Ms:0} ms", font, Brushes.White, i * (width + 8) + 2, 3);
            }
        }
        strip.Save(path, ImageFormat.Png);
        foreach (var (_, f) in frames) f.Dispose();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool WaitMessage();

    /// <summary>
    /// Runs the message loop for <paramref name="ms"/> milliseconds the way the app's own loop does: it waits
    /// for the next message (Thread.Sleep(1) would sleep a whole 15.6 ms Windows tick and halve the frames).
    /// </summary>
    static void Wait(double ms)
    {
        using var wake = new System.Windows.Forms.Timer { Interval = 10 };   // never waits past the end
        wake.Start();
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            WaitMessage();
            Application.DoEvents();
        }
    }

    static List<double> GapList(Type motion) => (List<double>)motion.GetField("TickGaps", Any)!.GetValue(null)!;

    static string Gaps(Type motion)
    {
        var gaps = GapList(motion);
        List<double> sorted;
        lock (gaps)
        {
            sorted = gaps.OrderBy(g => g).ToList();
            gaps.Clear();
        }
        var stop = motion.GetField("LastStop", Any)!.GetValue(null) as string;
        motion.GetField("LastStop", Any)!.SetValue(null, null);
        if (sorted.Count == 0) return "no frames" + (stop is null ? "" : " | stopped early: " + stop);
        return $"{sorted.Count} frames, median gap {sorted[sorted.Count / 2]:0.0} ms (about {1000 / sorted[sorted.Count / 2]:0} a second), " +
               $"90% under {sorted[(int)(sorted.Count * 0.9)]:0.0} ms, longest {sorted[^1]:0.0} ms" + (stop is null ? "" : " | stopped early: " + stop);
    }

    public static void Run(Assembly desk, object services, string folder)
    {
        Directory.CreateDirectory(folder);
        var motion = desk.GetType("NTA_CRMS.UI.Theme.Motion", true)!;
        Console.WriteLine($"      animations on: {motion.GetProperty("On", Any)!.GetValue(null)}");
        var work = Screen.PrimaryScreen!.WorkingArea;
        using var form = (Form)desk.GetType("NTA_CRMS.MainForm", true)!.GetConstructors(Any).First(c => c.GetParameters().Length == 2).Invoke([services, null]);
        form.StartPosition = FormStartPosition.Manual;
        form.Location = work.Location;
        form.Size = new Size(Math.Min(1366, work.Width), Math.Min(768, work.Height));
        form.TopMost = true;   // on top for the pictures (only for this check)
        form.Show();
        form.Activate();
        Wait(2500);   // the dashboard loads
        var content = (Control)Field(form, "pnlContent");
        var area = content.RectangleToScreen(content.ClientRectangle);
        var navs = (List<Button>)Field(form, "_open");
        var views = (System.Collections.IDictionary)Field(form, "_views");
        Button Nav(string name) => navs.First(b => b.Name == name);
        Gaps(motion);

        // 1. Moving to another screen. Timed: Dashboard → Leads (built and loaded as it fades). Pictures: → Payments.
        var click = Stopwatch.StartNew();
        Nav("btnNavLeads").PerformClick();
        var ready = click.Elapsed.TotalMilliseconds;
        Wait(600);
        Console.WriteLine($"      screen change (timed): new screen ready under the picture after {ready:0} ms; fade: {Gaps(motion)}");
        Nav("btnNavDashboard").PerformClick();
        Wait(600);
        Console.WriteLine($"      screen change back to a screen already built: {Gaps(motion)}");
        var frames = new List<(double, Bitmap)>();
        click.Restart();
        Nav("btnNavPayments").PerformClick();
        ready = click.Elapsed.TotalMilliseconds;
        var clock = Stopwatch.StartNew();
        foreach (var at in new[] { 0, 50, 100, 150, 220 })
        {
            while (clock.Elapsed.TotalMilliseconds < at) { Application.DoEvents(); Thread.Sleep(1); }
            frames.Add((ready + clock.Elapsed.TotalMilliseconds, Grab(area)));
        }
        Strip(Path.Combine(folder, "motion-1-navigate.png"), frames, 330);
        Console.WriteLine($"      pictures run: {motion.GetField("LastFade", Any)!.GetValue(null)}; ready after {ready:0} ms");
        Wait(1500);
        Gaps(motion);

        // 2. A button press, as the mouse would (the counter's New payment: harmless).
        var payments = ((TabControl)Field(views[Nav("btnNavPayments")]!, "tabModule")).TabPages[0].Controls[0];
        var button = (Button)Field(Field(payments, "counter"), "btnNew");
        var down = typeof(Control).GetMethod("OnMouseDown", Any)!;
        var up = typeof(Control).GetMethod("OnMouseUp", Any)!;
        var at0 = new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0);
        down.Invoke(button, [at0]);
        Wait(130);
        up.Invoke(button, [at0]);
        Wait(400);
        Console.WriteLine($"      button press (timed, in and out): {Gaps(motion)}");
        // What one press frame costs: the button alone, and the button with its shadow's surroundings.
        var skin = desk.GetType("NTA_CRMS.UI.Theme.Skin", true)!;
        var invalidateShadow = skin.GetMethod("InvalidateDecoration", Any)!;
        double Frame(bool shadow)
        {
            var times = new List<double>();
            for (var i = 0; i < 9; i++)
            {
                Application.DoEvents();
                var sw = Stopwatch.StartNew();
                button.Invalidate();
                if (shadow) invalidateShadow.Invoke(null, [button]);
                Application.DoEvents();   // paints what was invalidated
                times.Add(sw.Elapsed.TotalMilliseconds);
            }
            times.Sort();
            return times[times.Count / 2];
        }
        Console.WriteLine($"      one press frame: button alone {Frame(false):0.0} ms, with its shadow's surroundings {Frame(true):0.0} ms");
        var around = button.RectangleToScreen(Rectangle.Inflate(button.ClientRectangle, 24, 18));
        frames.Clear();
        frames.Add((0, Grab(around)));
        clock.Restart();
        down.Invoke(button, [at0]);
        foreach (var at in new[] { 30, 60, 110 })
        {
            while (clock.Elapsed.TotalMilliseconds < at) { Application.DoEvents(); Thread.Sleep(1); }
            frames.Add((clock.Elapsed.TotalMilliseconds, Grab(around)));
        }
        up.Invoke(button, [at0]);
        var release = clock.Elapsed.TotalMilliseconds;
        foreach (var at in new[] { 60, 130, 280 })
        {
            while (clock.Elapsed.TotalMilliseconds < release + at) { Application.DoEvents(); Thread.Sleep(1); }
            frames.Add((clock.Elapsed.TotalMilliseconds, Grab(around)));
        }
        Strip(Path.Combine(folder, "motion-2-press.png"), frames, 220);
        Wait(300);
        Gaps(motion);

        // 3. A dialog opening (Log feedback on the Feedback tab). Timed, then pictures from when it shows.
        form.TopMost = false;   // a dialog is owned by the window; a topmost owner may keep it behind in some setups
        form.Activate();
        var tabs = (TabControl)Field(views[Nav("btnNavPayments")]!, "tabModule");
        tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().First(p => p.Text.StartsWith("Feedback"));
        Wait(1200);
        Gaps(motion);
        var log = (Button)Field(tabs.SelectedTab!.Controls[0], "btnLog");
        void Dialog(int[] marks, List<(double, Bitmap)>? into)
        {
            var timer = new System.Windows.Forms.Timer { Interval = 5 };
            Stopwatch? seen = null;
            var queue = new Queue<int>(marks);
            timer.Tick += (_, _) =>
            {
                var dialog = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f.Name != "OpeningForm");
                if (dialog is null || !dialog.Visible) return;
                seen ??= Stopwatch.StartNew();
                if (queue.Count > 0 && seen.Elapsed.TotalMilliseconds >= queue.Peek())
                {
                    queue.Dequeue();
                    into?.Add((seen.Elapsed.TotalMilliseconds, Grab(Rectangle.Inflate(dialog.Bounds, 10, 24))));
                    if (into is not null) Console.WriteLine($"        dialog at {seen.Elapsed.TotalMilliseconds:0} ms: opacity {dialog.Opacity:0.00}, bounds {dialog.Bounds}, foreground {GetForegroundWindow() == dialog.Handle}");
                }
                if (queue.Count == 0)
                {
                    timer.Stop();
                    dialog.DialogResult = DialogResult.Cancel;
                    dialog.Close();
                }
            };
            timer.Start();
            log.PerformClick();   // modal until the timer closes it
            timer.Dispose();
        }
        Dialog([400], null);
        Console.WriteLine($"      dialog opening (timed): {Gaps(motion)}");
        Wait(300);
        frames.Clear();
        Dialog([0, 50, 100, 150, 260], frames);
        Strip(Path.Combine(folder, "motion-3-dialog.png"), frames, 300);
        Gaps(motion);

        // 5 (Angga, 2026-11-30: an error when logging an action on At-Risk): as a person does it, with the mouse and animations on.
        var development = Nav("btnNavDevelopment");
        development.PerformClick();
        Wait(800);
        var devTabs = (TabControl)Field(views[development]!, "tabModule");
        devTabs.SelectedTab = devTabs.TabPages.Cast<TabPage>().First(p => p.Text.StartsWith("At-Risk"));
        var risk = devTabs.SelectedTab!.Controls[0];
        Wait(2500);
        var action = (Button)Field(risk, "btnAction");
        Console.WriteLine($"      at-risk: {((Label)Field(risk, "lblCount")).Text}; Log action enabled: {action.Enabled}");
        if (action.Enabled)
        {
            var answer = new System.Windows.Forms.Timer { Interval = 400 };
            answer.Tick += (_, _) =>
            {
                if (Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f.Name != "OpeningForm") is not { Visible: true } prompt) return;
                answer.Stop();
                ((TextBox)Field(prompt, "txtReason")).Text = "Called the parent (probe)";
                var ok = (Button)Field(prompt, "btnOk");
                down.Invoke(ok, [at0]);
                Wait(60);
                up.Invoke(ok, [at0]);   // the mouse's click
                if (prompt.Visible) ok.PerformClick();   // Windows didn't see the pointer over it
            };
            answer.Start();
            form.Activate();
            action.Focus();   // as a real click leaves it: the focus on Log action (the crash needed that)
            Console.WriteLine($"      Log action focused: {action.Focused}");
            down.Invoke(action, [at0]);
            Wait(80);
            up.Invoke(action, [at0]);   // opens the prompt (modal) through the button's own click
            if (answer.Enabled) action.PerformClick();   // Windows didn't see the pointer over it
            answer.Dispose();
            Wait(3000);   // the list reloads, the spinner comes and goes
            Console.WriteLine($"      at-risk after logging an action: {((Label)Field(risk, "lblCount")).Text}");
            // The same by double-clicking a row, as the help text offers: a real Windows double-click on the table.
            var riskGrid = (DataGridView)Field(risk, "grid");
            if (riskGrid.Rows.Count > 0)
            {
                var cell = riskGrid.GetCellDisplayRectangle(1, 0, false);
                var lParam = (IntPtr)(((cell.Y + cell.Height / 2) << 16) | ((cell.X + 10) & 0xFFFF));
                var answer2 = new System.Windows.Forms.Timer { Interval = 400 };
                answer2.Tick += (_, _) =>
                {
                    if (Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f.Name != "OpeningForm") is not { Visible: true } prompt) return;
                    answer2.Stop();
                    ((TextBox)Field(prompt, "txtReason")).Text = "Double-clicked (probe)";
                    ((Button)Field(prompt, "btnOk")).PerformClick();
                };
                answer2.Start();
                form.Activate();
                riskGrid.Focus();
                SendMessage(riskGrid.Handle, 0x0201, (IntPtr)1, lParam);   // button down
                SendMessage(riskGrid.Handle, 0x0202, IntPtr.Zero, lParam);  // up
                SendMessage(riskGrid.Handle, 0x0203, (IntPtr)1, lParam);   // double-click
                SendMessage(riskGrid.Handle, 0x0202, IntPtr.Zero, lParam);  // up
                Wait(3000);
                answer2.Dispose();
                Console.WriteLine($"      at-risk after a double-click: {((Label)Field(risk, "lblCount")).Text}");
            }
        }

        // 4. The loading spinner: Reports takes a few seconds.
        frames.Clear();
        clock.Restart();
        Nav("btnNavReports").PerformClick();
        foreach (var at in new[] { 150, 400, 700 })
        {
            while (clock.Elapsed.TotalMilliseconds < at) { Application.DoEvents(); Thread.Sleep(1); }
            frames.Add((clock.Elapsed.TotalMilliseconds, Grab(area)));
        }
        var reportPage = ((TabControl)Field(views[Nav("btnNavReports")]!, "tabModule")).TabPages[0].Controls[0];
        while (reportPage.UseWaitCursor && clock.Elapsed.TotalSeconds < 20) Wait(50);
        var loaded = clock.Elapsed.TotalMilliseconds;
        Wait(450);
        frames.Add((clock.Elapsed.TotalMilliseconds, Grab(area)));
        Strip(Path.Combine(folder, "motion-4-loading.png"), frames, 330);
        Console.WriteLine($"      loading: Reports ready after {loaded:0} ms");
        form.TopMost = false;
        form.Close();
    }
}
