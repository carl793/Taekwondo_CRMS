using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

/// <summary>
/// NFR round 2 (2026-12-11), on screen: (1) a dialog asks before typed changes are lost, and only then;
/// (2) a dialog's data is read in the background: quick reads open straight away, slow ones show "Opening...",
/// which closes itself or can be cancelled, and an error in the read still comes out; (3) the front-desk keys
/// (Ctrl+number, F1, Ctrl+F, Esc, Ctrl+N, F5); (4) closing the main window with changes not backed up asks first,
/// while Close() from code (what the other checks use) still closes at once.
/// </summary>
static class DeskCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;

    static int Seen(string text)
    {
        lock (MessageBoxWatch.Seen) return MessageBoxWatch.Seen.Count(l => l.Contains(text));
    }

    public static string Run(Assembly desk, object services)
    {
        var report = new List<string>();
        report.Add(Unsaved(desk));
        report.Add(Opening(desk));
        report.Add(KeysAndClosing(desk, services));
        return string.Join("; ", report);
    }

    // ---- 1. Unsaved changes ------------------------------------------------------------------------------

    static string Unsaved(Assembly desk)
    {
        var guard = desk.GetType("NTA_CRMS.UI.UnsavedChanges", true)!;
        var disabled = guard.GetProperty("Disabled", Any)!;
        disabled.SetValue(null, false);
        try
        {
            (Form form, TextBox box) Make()
            {
                var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), Size = new Size(300, 200) };
                var box = new TextBox { Text = "Kim" };
                form.Controls.Add(box);
                form.Controls.Add(new CheckBox { Top = 40 });
                guard.GetMethod("Guard", Any)!.Invoke(null, [form]);
                form.Show();
                Lab1Probe.Pump(400);   // the starting values are taken just after Shown
                return (form, box);
            }

            var asked = Seen("Discard changes");
            var (untouched, _) = Make();
            untouched.Close();
            Lab1Probe.Pump(300);
            if (!untouched.IsDisposed || Seen("Discard changes") != asked) throw new Exception("an untouched dialog asked before closing");

            var (typed, box) = Make();
            box.Text = "Kimberly";
            typed.Close();   // the watcher answers No: the dialog must stay open
            Lab1Probe.Pump(300);
            if (Seen("Discard changes") != asked + 1) throw new Exception("typing and closing did not ask \"Close without saving?\"");
            if (typed.IsDisposed || !typed.Visible) throw new Exception("No (keep editing) still closed the dialog");
            box.Text = "Kim";   // typed back as it was: nothing to lose
            typed.Close();
            Lab1Probe.Pump(300);
            if (!typed.IsDisposed || Seen("Discard changes") != asked + 1) throw new Exception("a dialog typed back to its starting values still asked");

            var (saved, box2) = Make();
            box2.Text = "Kimberly";
            saved.DialogResult = DialogResult.OK;   // what every save does before closing
            saved.Close();
            Lab1Probe.Pump(300);
            if (!saved.IsDisposed || Seen("Discard changes") != asked + 1) throw new Exception("a saved dialog asked before closing");
            return "unsaved changes: asks only when something typed would be lost (No keeps the dialog open)";
        }
        finally
        {
            disabled.SetValue(null, true);
        }
    }

    // ---- 2. Background reads for dialogs -----------------------------------------------------------------------

    static string Opening(Assembly desk)
    {
        var load = desk.GetType("NTA_CRMS.UI.Opening", true)!.GetMethod("Load", Any)!.MakeGenericMethod(typeof(int));
        (bool ok, int value, bool sawWindow, long ms) Run(Func<int> read, bool cancel = false)
        {
            var saw = false;
            using var timer = new System.Windows.Forms.Timer { Interval = 100 };
            timer.Tick += (_, _) =>
            {
                if (Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Name == "OpeningForm" && f.Visible) is not { } wait) return;
                saw = true;
                if (cancel) ((Button)Field(wait, "btnCancel")).PerformClick();
            };
            timer.Start();
            var watch = Stopwatch.StartNew();
            object?[] args = [null, read, null, "Opening..."];
            try
            {
                var ok = (bool)load.Invoke(null, args)!;
                return (ok, ok ? (int)args[2]! : 0, saw, watch.ElapsedMilliseconds);
            }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        }

        var quick = Run(() => 7);
        if (!quick.ok || quick.value != 7 || quick.sawWindow) throw new Exception($"a quick read: {quick}");
        var slow = Run(() => { Thread.Sleep(900); return 8; });
        if (!slow.ok || slow.value != 8 || !slow.sawWindow) throw new Exception($"a slow read should show \"Opening...\" and then open: {slow}");
        var cancelled = Run(() => { Thread.Sleep(6000); return 9; }, cancel: true);
        if (cancelled.ok || !cancelled.sawWindow || cancelled.ms > 3000) throw new Exception($"Cancel should stop waiting at once: {cancelled}");
        foreach (var delay in new[] { 0, 600 })
        {
            try
            {
                Run(() => { Thread.Sleep(delay); throw new InvalidOperationException("probe read failed"); });
                throw new Exception("an error in the read was swallowed");
            }
            catch (InvalidOperationException ex) when (ex.Message == "probe read failed") { }
        }
        return $"opening: quick read opens straight away, slow read shows \"Opening...\" ({slow.ms} ms), Cancel stops waiting ({cancelled.ms} ms), errors come out";
    }

    // ---- 3 and 4. Keys, and the reminder on closing --------------------------------------------------------

    static string KeysAndClosing(Assembly desk, object services)
    {
        using var form = (Form)Activator.CreateInstance(desk.GetType("NTA_CRMS.MainForm", true)!, Any, null, [services, null], null)!;
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.Location = new Point(-6000, -6000);
        form.Size = new Size(1366, 768);
        form.Show();
        Lab1Probe.Pump(1500);
        var processKey = form.GetType().GetMethod("ProcessCmdKey", Any, null, [typeof(Message).MakeByRefType(), typeof(Keys)], null)!;
        bool Key(Keys keys)
        {
            var used = (bool)processKey.Invoke(form, [new Message(), keys])!;
            Lab1Probe.Pump(250);
            return used;
        }
        object Current() => Field(form, "_current");
        string Module() => (string)Current().GetType().GetProperty("Title")!.GetValue(Current())!;
        Control Tab()
        {
            var tabs = (TabControl)Field(Current(), "tabModule");
            return tabs.SelectedTab!.Controls[0];
        }
        void Settle()
        {
            var waited = Stopwatch.StartNew();
            do Lab1Probe.Pump(200); while (Tab().UseWaitCursor && waited.Elapsed.TotalSeconds < 30);
        }

        // Ctrl+2: the second module in the sidebar (Leads & Inquiries for an Admin).
        if (!Key(Keys.Control | Keys.D2)) throw new Exception("Ctrl+2 was not used");
        Lab1Probe.Pump(800);
        Settle();
        if (Module() != "Leads & Inquiries") throw new Exception("Ctrl+2 opened " + Module());

        // F1: the help card opens and lists the page's keys.
        Key(Keys.F1);
        var help = (bool)Current().GetType().GetProperty("HelpOpen")!.GetValue(Current())!;
        var note = ((Label)Field(Current(), "lblHelpNote")).Text;
        if (!help || !note.Contains("F5 reloads the page") || !note.Contains("Ctrl+F") || !note.Contains("Ctrl+N: Add lead"))
            throw new Exception($"F1: card open {help}, keys line \"{note}\"");
        Key(Keys.F1);
        if ((bool)Current().GetType().GetProperty("HelpOpen")!.GetValue(Current())!) throw new Exception("F1 again did not close the card");

        // Ctrl+F goes to the search box; Esc there clears it.
        var search = (TextBox)Field(Tab(), "txtSearch");
        if (!Key(Keys.Control | Keys.F) || !search.Focused) throw new Exception("Ctrl+F did not put the cursor in the search box");
        search.Text = "zz";
        Settle();
        if (!Key(Keys.Escape) || search.Text.Length != 0) throw new Exception("Esc did not clear the search");
        Settle();

        // F5 reloads; Ctrl+N presses Add lead (the dialog is closed again unsaved).
        if (!Key(Keys.F5)) throw new Exception("F5 was not used");
        Settle();
        string? title = null;
        Lab2Probe.Answer(() => Key(Keys.Control | Keys.N), dialog => { title = dialog.Text; dialog.Close(); });
        if (title != "Add Lead") throw new Exception("Ctrl+N opened " + (title ?? "nothing"));

        // Closing from the title bar with changes not backed up asks first (the watcher's close = Cancel: stay).
        var asked = Seen("not backed up to the cloud yet");
        var wndProc = form.GetType().GetMethod("WndProc", Any, null, [typeof(Message).MakeByRefType()], null)!;
        wndProc.Invoke(form, [Message.Create(form.Handle, 0x0112, (IntPtr)0xF060, IntPtr.Zero)]);
        var waited = Stopwatch.StartNew();
        while (Seen("not backed up to the cloud yet") == asked && waited.Elapsed.TotalSeconds < 15) Lab1Probe.Pump(200);
        Lab1Probe.Pump(500);
        if (Seen("not backed up to the cloud yet") != asked + 1) throw new Exception("closing from the title bar did not mention the changes not backed up");
        if (form.IsDisposed || !form.Visible) throw new Exception("Cancel on the backup question still closed the window");
        var line = ((Label)Field(form, "lblSync")).Text;
        form.Close();   // from code: closes at once, as every other check relies on
        Lab1Probe.Pump(300);
        if (!form.IsDisposed) throw new Exception("Close() from code was held up");
        return $"keys: Ctrl+2, F1 (card lists the keys), Ctrl+F, Esc, F5, Ctrl+N; closing asks about the backup (\"{line}\"), Cancel stays";
    }
}
