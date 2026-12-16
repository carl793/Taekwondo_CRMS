using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

// Lab 2: every Standard screen and dialog with real demo data, off-screen. Set NTA_UI_SHOTS to a folder to
// save a picture of each one (for checking layouts by eye).
static class Lab2Probe
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly string Shots = Environment.GetEnvironmentVariable("NTA_UI_SHOTS");

    static object Prop(object o, string name) => o.GetType().GetProperty(name, Any)!.GetValue(o)!;
    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;
    static object New(Assembly a, string type, params object[] args) =>
        a.GetType(type, true)!.GetConstructors(Any).First(c => c.GetParameters().Length == args.Length).Invoke(args);

    internal static void Shoot(Control c, string name)
    {
        if (string.IsNullOrEmpty(Shots)) return;
        Directory.CreateDirectory(Shots);
        using var bmp = new Bitmap(c.Width, c.Height);
        c.DrawToBitmap(bmp, new Rectangle(0, 0, c.Width, c.Height));
        bmp.Save(Path.Combine(Shots, name + ".png"), ImageFormat.Png);
    }

    /// <summary>Opens a modal dialog off-screen (centred on an off-screen owner), looks at it, and closes it.</summary>
    internal static string Modal(Action open, string name, Action<Form> look = null)
    {
        string problem = null, title = null;
        var started = Stopwatch.StartNew();
        using var timer = new System.Windows.Forms.Timer { Interval = 400 };
        timer.Tick += (_, _) =>
        {
            var form = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f.Name != "OpeningForm");
            if (form is null)
            {
                if (started.Elapsed.TotalSeconds > 20) problem = "never opened";
                return;
            }
            timer.Stop();
            try
            {
                title = form.Text;
                look?.Invoke(form);
                Lab1Probe.Pump(150);
                FitCheck.Report(form, name);
                // Every control must fit inside the dialog.
                foreach (Control c in form.Controls)
                    if (c.Visible && (c.Right > form.ClientSize.Width + 1 || c.Bottom > form.ClientSize.Height + 1)) problem ??= $"{c.Name} is cut off ({c.Bounds} in {form.ClientSize})";
                // Listed, not failed: a control wider than the card it sits in (e.g. a long check box label).
                var inner = CutOff(form).ToList();
                if (inner.Count > 0) Console.WriteLine($"      {name} (look): " + string.Join(" | ", inner));
                Shoot(form, name);
            }
            catch (Exception ex) { problem = ex.GetBaseException().Message; }
            finally { form.DialogResult = DialogResult.Cancel; form.Close(); }
        };
        timer.Start();
        open();
        if (problem is not null) throw new Exception($"{name}: {problem}");
        if (title is null) throw new Exception($"{name}: did not open");
        return title;
    }

    public static string Screens(Assembly desk, object services, Action<Form> onForm = null)
    {
        using var form = (Form)New(desk, "NTA_CRMS.MainForm", services, null);
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.Location = new Point(-6000, -6000);
        form.Size = new Size(1366, 768);
        form.Show();
        var navigate = form.GetType().GetMethod("Navigate", Any)!;
        var open = (List<Button>)Field(form, "_open");
        var views = (System.Collections.IDictionary)Field(form, "_views");
        var names = new List<string>();
        var strips = new List<string>();
        var stuck = new List<string>();
        var pagers = new List<string>();
        foreach (var nav in open)
        {
            navigate.Invoke(form, [nav]);
            var tc = (TabControl)Field(views[nav]!, "tabModule");
            // The skin shows a module's tabs as pills and hides the TabControl's own headers.
            var pills = ((FlowLayoutPanel)Field(views[nav]!, "flpTabs")).Controls.Count;
            Lab1Probe.Pump(200);
            if (tc.TabPages.Count > 1 && pills != tc.TabPages.Count) strips.Add($"{nav.Name}: {pills} pills for {tc.TabPages.Count} tabs");
            if (tc.DisplayRectangle.Top > 1) strips.Add($"{nav.Name}: tab headers still shown ({tc.DisplayRectangle})");
            for (var i = 0; i < tc.TabPages.Count; i++)
            {
                tc.SelectedIndex = i;
                var content = tc.TabPages[i].Controls[0];
                var waited = Stopwatch.StartNew();
                do Lab1Probe.Pump(400); while (content.UseWaitCursor && waited.Elapsed.TotalSeconds < 30);
                Lab1Probe.Pump(500);   // second-stage loads (selected event, movements)
                if (content.GetType().Name == "ComingSoonTab") { names.Add(tc.TabPages[i].Text + "=coming soon"); continue; }
                foreach (var cut in CutOff(content)) names.Add($"{tc.TabPages[i].Text}: {cut}");
                FitCheck.Report(form, "tab-" + Safe(tc.TabPages[i].Text));
                stuck.AddRange(Stuck(form, content).Select(s => $"{tc.TabPages[i].Text}: {s}"));
                Shoot(form, "tab-" + Safe(tc.TabPages[i].Text));
                ShootScrolled(form, content, "tab-" + Safe(tc.TabPages[i].Text));
                if (content.GetType().Name == "ReportsTab") names.Add("Reports: " + OpenBreakdowns(form, content));
                if (content.GetType().Name == "ReportsTab") names.Add("Reports: " + Findings(form, content));
                pagers.AddRange(PagerProblems(content).Select(p => $"{tc.TabPages[i].Text}: {p}"));
                ShootAllStatuses(content, form, "tab-" + Safe(tc.TabPages[i].Text));
                ShootCards(content, form, "tab-" + Safe(tc.TabPages[i].Text));
                if (Environment.GetEnvironmentVariable("NTA_UI_SEARCHDIAG") is { Length: > 0 } && content.GetType().GetField("txtSearch", Any)?.GetValue(content) is TextBox search)
                {
                    var st = search.GetType().Assembly == typeof(Form).Assembly ? null : (object)null;
                    var state = content.GetType().Assembly.GetType("NTA_CRMS.UI.Theme.Skin")!.GetMethod("State", Any)!.Invoke(null, [search])!;
                    Console.WriteLine($"      search {tc.TabPages[i].Text}: bounds {search.Bounds}, height {search.Height}, font {search.Font.Size}, well {state.GetType().GetField("Well")!.GetValue(state)}, focused {search.Focused}, parent {search.Parent?.Name} {search.Parent?.Size}");
                }
                names.Add(tc.TabPages[i].Text);
            }
        }
        if (strips.Count > 0) throw new Exception("pill switcher: " + string.Join(" | ", strips));
        if (stuck.Count > 0) throw new Exception("controls that don't follow a wider window: " + string.Join(" | ", stuck));
        if (pagers.Count > 0) throw new Exception("lists not shown ten rows a page: " + string.Join(" | ", pagers));
        onForm?.Invoke(form);
        form.Close();
        var cutOff = names.Where(n => n.Contains("CUT OFF") && new[] { "Promotion", "Tournament", "At-Risk", "Inventory", "Reports" }.Any(n.StartsWith)).ToList();
        if (cutOff.Count > 0) throw new Exception(string.Join(" | ", cutOff));
        return string.Join(" | ", names);
    }

    /// <summary>
    /// QA round (2026-12-16): "Flagged in this report" shows under the comparison line, with one action (or a note) per
    /// finding. A picture of it.
    /// </summary>
    static string Findings(Form form, Control reports)
    {
        var card = Field(reports, "_flags");
        var panel = (Control)card.GetType().GetProperty("Panel")!.GetValue(card)!;
        var data = Field(reports, "_data");
        var findings = (System.Collections.ICollection)data.GetType().GetProperty("Findings")!.GetValue(data)!;
        if (!panel.Visible || panel.Height < 60) throw new Exception($"the findings card is not showing ({panel.Bounds})");
        var wide = panel.Controls.Cast<Control>().Where(c => c.Visible && c.Right > panel.ClientSize.Width + 1).Select(c => c.Name + c.Bounds).ToList();
        if (wide.Count > 0) throw new Exception("the findings card cuts off: " + string.Join(", ", wide));
        var scroll = (ScrollableControl)Field(reports, "pnlScroll");
        scroll.ScrollControlIntoView(panel);
        Lab1Probe.Pump(300);
        Shoot(form, "reports-findings");
        scroll.AutoScrollPosition = Point.Empty;
        return $"{findings.Count} finding(s) flagged, {panel.Controls.OfType<Button>().Count()} with an action button";
    }

    /// <summary>
    /// QA round (2026-12-16): every list shows at most ten rows, with its « ‹ Page x of n › » strip under it (not over it).
    /// </summary>
    static IEnumerable<string> PagerProblems(Control content)
    {
        var allRows = content.GetType().Assembly.GetType("NTA_CRMS.UI.GridPager", true)!.GetMethod("AllRows", Any)!;
        foreach (var grid in Each(content).OfType<DataGridView>())
        {
            if (allRows.Invoke(null, [grid]) is not System.Collections.IList all) continue;
            if (grid.Rows.Count > 10) yield return $"{grid.Name} shows {grid.Rows.Count} rows";
            var strip = grid.Parent?.Controls[grid.Name + "Pager"];
            if (strip is null) yield return $"{grid.Name} has no page strip";
            else if (grid.Visible && (!strip.Visible || strip.Top < grid.Bottom - 1)) yield return $"{grid.Name}'s page strip is hidden or overlaps it ({strip.Bounds} under {grid.Bounds})";
        }

        static IEnumerable<Control> Each(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (var inner in Each(c)) yield return inner;
            }
        }
    }

    /// <summary>
    /// Reports (Angga, 2026-12-02): every key figure is clicked as the mouse would, and must open its breakdown under
    /// its row, loaded, with rows to show; a second click on the last one closes it. Pictures of two of them.
    /// </summary>
    static string OpenBreakdowns(Form form, Control reports)
    {
        var numbers = (System.Collections.IEnumerable)Field(reports, "_numbers");
        var click = typeof(Control).GetMethod("OnClick", Any)!;
        var opened = new List<string>();
        Control? last = null;
        foreach (FlowLayoutPanel strip in numbers)
            foreach (Control item in strip.Controls)
            {
                var key = (string)item.Tag!;
                click.Invoke(item.Controls[1], [EventArgs.Empty]);   // the number itself
                var view = Field(reports, "_breakdown");
                var sw = Stopwatch.StartNew();
                while (view.GetType().GetField("_message", Any)!.GetValue(view) is "Loading…" && sw.ElapsedMilliseconds < 15000) Lab1Probe.Pump(100);
                if (view.GetType().GetField("_message", Any)!.GetValue(view) is string problem && problem != "Nothing to break down in this period.")
                    throw new Exception($"{key}: {problem}");
                var detail = (Control)Field(reports, "_detail");
                var sections = ((System.Collections.ICollection)view.GetType().GetField("_sections", Any)!.GetValue(view)!).Count;
                if (!detail.Visible || detail.Height < 60) throw new Exception($"{key}: the breakdown card is not showing ({detail.Bounds})");
                opened.Add($"{key} ({sections})");
                if (key is "Collected" or "Let-ins")
                {
                    var scroll = (ScrollableControl)Field(reports, "pnlScroll");
                    scroll.ScrollControlIntoView(detail);
                    Lab1Probe.Pump(300);
                    Shoot(form, "breakdown-" + Safe(key));
                    scroll.AutoScrollPosition = Point.Empty;
                }
                last = item;
            }
        if (last is not null)
        {
            click.Invoke(last.Controls[1], [EventArgs.Empty]);
            Lab1Probe.Pump(200);
            if (Field(reports, "_detail") is not null) throw new Exception("a second click did not close the breakdown");
        }
        return $"{opened.Count} figures open their breakdown: " + string.Join(", ", opened);
    }

    /// <summary>
    /// Pictures only: a page that scrolls inside its own panel (Reports: pnlScroll) also gets a picture of
    /// each further screenful (name-2, name-3, ...), then goes back to the top. Nothing is checked here.
    /// </summary>
    static void ShootScrolled(Form form, Control content, string name)
    {
        if (string.IsNullOrEmpty(Shots) || content.GetType().GetField("pnlScroll", Any)?.GetValue(content) is not ScrollableControl scroll || !scroll.VerticalScroll.Visible) return;
        var page = Math.Max(100, scroll.ClientSize.Height - 40);   // a little overlap between pictures
        for (var n = 2; n <= 5; n++)
        {
            var before = scroll.AutoScrollPosition.Y;   // negative once scrolled
            scroll.AutoScrollPosition = new Point(0, -before + page);
            Lab1Probe.Pump(400);
            if (scroll.AutoScrollPosition.Y == before) break;   // already at the end
            Shoot(form, $"{name}-{n}");
        }
        scroll.AutoScrollPosition = Point.Empty;
        Lab1Probe.Pump(200);
    }

    /// <summary>
    /// Pictures only: Trial bookings opens on Scheduled, and the demo data may have no trial coming up. Then it
    /// also gets a picture with "All statuses" (name-all), and goes back to what it showed. Nothing is checked here.
    /// </summary>
    static void ShootAllStatuses(Control content, Form form, string name)
    {
        if (string.IsNullOrEmpty(Shots) || content.GetType().Name != "TrialBookingsTab") return;
        var grid = (DataGridView)Field(content, "grid");
        var status = (ComboBox)Field(content, "cboStatus");
        if (grid.Rows.Count > 0 || status.Items.Count == 0) return;
        void Reload(int index)
        {
            status.SelectedIndex = index;   // the tab reloads itself after its 300 ms pause
            Lab1Probe.Pump(700);
            var waited = Stopwatch.StartNew();
            while (content.UseWaitCursor && waited.Elapsed.TotalSeconds < 30) Lab1Probe.Pump(400);
            Lab1Probe.Pump(300);
        }
        var before = status.SelectedIndex;
        Reload(0);   // All statuses
        Shoot(form, name + "-all");
        Reload(before);
    }

    /// <summary>Pictures only: a page with a Table / Cards switch also gets a picture of its cards (name-cards), then goes back to the table.</summary>
    static void ShootCards(Control content, Form form, string name)
    {
        if (string.IsNullOrEmpty(Shots) || content.GetType().GetField("flpView", Any)?.GetValue(content) is not FlowLayoutPanel view) return;
        var pills = view.Controls.OfType<Button>().ToList();
        if (pills.Count < 2) return;
        pills[1].PerformClick();   // Cards
        WaitLoaded(content);
        Shoot(form, name + "-cards");
        pills[0].PerformClick();   // Table
        WaitLoaded(content);
    }

    /// <summary>Shows the main window off-screen at 1366 x 768 on its first module and saves a picture of it.</summary>
    public static string ShootMain(Assembly desk, object services, string name)
    {
        using var form = (Form)New(desk, "NTA_CRMS.MainForm", services, null);
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.WindowState = FormWindowState.Normal;
        form.Location = new Point(-6000, -6000);
        form.Size = new Size(1366, 768);
        form.Show();
        var views = (System.Collections.IDictionary)Field(form, "_views");
        var content = ((TabControl)Field(views.Values.Cast<Control>().First(), "tabModule")).TabPages[0].Controls[0];
        var waited = Stopwatch.StartNew();
        do Lab1Probe.Pump(400); while (content.UseWaitCursor && waited.Elapsed.TotalSeconds < 30);
        Lab1Probe.Pump(600);
        var cards = content.GetType().GetField("_cards", Any)?.GetValue(content) is System.Collections.IList list ? list.Count : -1;
        Shoot(form, name);
        form.Close();
        return $"{name}: {cards} cards";
    }

    /// <summary>
    /// Right-anchored controls that don't follow their panel when the window gets 300 px wider: on a bigger
    /// screen they would sit in the middle of the page (added 2026-11-30 with the overhaul's rounds 3 to 6).
    /// </summary>
    static List<string> Stuck(Form form, Control content)
    {
        static IEnumerable<Control> Each(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (var d in Each(c)) yield return d;
            }
        }
        var anchored = Each(content).Where(c => c.Visible && c.Dock == DockStyle.None && (c.Anchor & AnchorStyles.Right) != 0
                                                && c.Parent is { } p && p is not (FlowLayoutPanel or TableLayoutPanel) && p.ClientSize.Width > 0).ToList();
        var before = anchored.ToDictionary(c => c, c => c.Parent!.ClientSize.Width - c.Right);
        var size = form.Size;
        form.Size = new Size(size.Width + 300, size.Height);
        Lab1Probe.Pump(300);
        var stuck = anchored.Where(c => !c.IsDisposed && Math.Abs(c.Parent!.ClientSize.Width - c.Right - before[c]) > 2)
            .Select(c => $"STUCK {c.Name} in {c.Parent!.Name} (gap {before[c]} → {c.Parent!.ClientSize.Width - c.Right})").ToList();
        form.Size = size;
        Lab1Probe.Pump(300);
        return stuck;
    }

    /// <summary>Controls wider or taller than the (non-scrolling) container that shows them.</summary>
    static IEnumerable<string> CutOff(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            if (!c.Visible) continue;
            var scrolls = parent is ScrollableControl { AutoScroll: true };
            if (!scrolls && parent is not (DataGridView or NumericUpDown or TabControl or TabPage) && (c.Right > parent.ClientSize.Width + 1 || c.Bottom > parent.ClientSize.Height + 1))
                yield return $"CUT OFF {c.Name} {c.Bounds} in {parent.Name} {parent.ClientSize}";
            foreach (var deeper in CutOff(c)) yield return deeper;
        }
    }

    public static string Safe(string s) => new(s.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());

    static Control Tab(Form form, string caption)
    {
        var views = (System.Collections.IDictionary)Field(form, "_views");
        return views.Values.Cast<Control>().SelectMany(v => ((TabControl)Field(v, "tabModule")).TabPages.Cast<TabPage>()).Single(p => p.Text.StartsWith(caption)).Controls[0];
    }

    static void Show(Form form, string caption)
    {
        var views = (System.Collections.IDictionary)Field(form, "_views");
        foreach (System.Collections.DictionaryEntry e in views)
        {
            var tc = (TabControl)Field(e.Value!, "tabModule");
            var page = tc.TabPages.Cast<TabPage>().FirstOrDefault(p => p.Text.StartsWith(caption));
            if (page is null) continue;
            form.GetType().GetMethod("Navigate", Any)!.Invoke(form, [e.Key]);
            tc.SelectedTab = page;
            Lab1Probe.Pump(1500);
            return;
        }
    }

    static Button Btn(Control tab, string name) => (Button)Field(tab, name);

    /// <summary>Opens a modal dialog with <paramref name="open"/> and lets <paramref name="fill"/> answer it (it clicks the dialog's own OK).</summary>
    internal static void Answer(Action open, Action<Form> fill)
    {
        var answered = false;
        using var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) =>
        {
            if (answered || Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f.Name != "OpeningForm") is not { Visible: true } form) return;
            answered = true;
            timer.Stop();
            fill(form);
        };
        timer.Start();
        open();   // an exception in what the dialog's answer starts comes out here
        if (!answered) throw new Exception("the dialog never opened");
    }

    /// <summary>Waits until a tab's background load has finished.</summary>
    internal static void WaitLoaded(Control tab)
    {
        var waited = Stopwatch.StartNew();
        do Lab1Probe.Pump(200); while (tab.UseWaitCursor && waited.Elapsed.TotalSeconds < 30);
        Lab1Probe.Pump(300);
    }

    /// <summary>Clicks through every Lab 2 dialog with demo data behind it.</summary>
    public static List<string> Dialogs(Assembly desk, object services, Form form)
    {
        var done = new List<string>();
        void Click(Control tab, string button, string shot, Action<Form> look = null)
        {
            var b = Btn(tab, button);
            if (!b.Enabled) throw new Exception($"{shot}: {button} is not enabled");
            done.Add(Modal(b.PerformClick, shot, look));
        }
        // Round 4: the event's own actions (Edit, Cancel, lists) sit in the "More" menu of the event screens.
        void Menu(Control tab, string item, string shot, Action<Form> look = null)
        {
            var more = Btn(tab, "btnMore");
            var m = (ToolStripMenuItem)Field(tab, item);
            if (!more.Enabled || !m.Enabled) throw new Exception($"{shot}: More → {item} is not enabled");
            done.Add(Modal(m.PerformClick, shot, look));
        }
        /// Selects the event whose status matches, then waits for its detail.
        void PickEvent(Control tab, Func<object, bool> match)
        {
            var grid = (DataGridView)Field(tab, "gridEvents");
            var row = grid.Rows.Cast<DataGridViewRow>().First(r => match(r.DataBoundItem!));
            grid.CurrentCell = row.Cells[grid.Columns.Cast<DataGridViewColumn>().First(c => c.Visible).Name];
            Lab1Probe.Pump(1500);
        }
        void PickRow(Control tab, Func<object, bool> match)
        {
            var grid = (DataGridView)Field(tab, "grid");
            var row = grid.Rows.Cast<DataGridViewRow>().First(r => match(r.DataBoundItem!));
            grid.CurrentCell = row.Cells[grid.Columns.Cast<DataGridViewColumn>().First(c => c.Visible).Name];
            Lab1Probe.Pump(100);
        }
        string P(object o, string n) => Prop(o, n) as string ?? "";

        // ---- promotion tests
        Show(form, "Promotion Tests");
        var tests = Tab(form, "Promotion Tests");
        Click(tests, "btnNew", "dlg-new-test", f =>
        {
            var picker = (Control)Field(f, "picker");
            ((Button)Field(picker, "btnAll")).PerformClick();
            var count = (int)Prop(picker, "Count");
            if (count == 0) throw new Exception("'Select all shown' picked nobody");
            if (!((Button)Field(f, "btnSave")).Text.Contains(count.ToString())) throw new Exception("the count is not on the button");
            ((CheckBox)Field(picker, "chkEveryone")).Checked = true;
            if ((int)Prop(picker, "Count") != count) throw new Exception("the selection did not survive a reload");
        });
        PickEvent(tests, r => P(r, "Status") == "Upcoming");
        Shoot(form, "tab-test-open");
        Click(tests, "btnAdd", "dlg-add-athletes");
        Menu(tests, "mnuEdit", "dlg-edit-test");
        Click(tests, "btnCollect", "dlg-collect-fees", f =>
        {
            ((NumericUpDown)Field(f, "numTendered")).Value = 100000;
            if (!((Button)Field(f, "btnSave")).Enabled) throw new Exception("save not enabled with enough money");
        });
        PickRow(tests, r => (bool)Prop(r, "IsOwed"));
        Click(tests, "btnAllowUnpaid", "dlg-allow-unpaid");
        Click(tests, "btnWaive", "dlg-waive");
        Click(tests, "btnPay", "dlg-pay", f =>
        {
            var charge = (ComboBox)Field(Field(f, "counter"), "cboCharge");   // round 3: the dialog holds the payment counter
            if (!charge.Text.StartsWith("Open charge: Promotion test:")) throw new Exception("Pay does not preselect the event fee: " + charge.Text);
            var banner = (Label)Field(Field(f, "counter"), "lblAutoFill");
            if (!banner.Text.StartsWith("Paying an open charge: Promotion test")) throw new Exception("the counter does not say which charge is paid: " + banner.Text);
        });
        PickRow(tests, r => P(r, "Payment") == "Paid");
        Click(tests, "btnWithdraw", "dlg-withdraw-refund", f => { if (!((CheckBox)Field(f, "chkRefund")).Visible) throw new Exception("an Admin is not offered the refund"); });
        Menu(tests, "mnuCancelEvent", "dlg-cancel-test");
        PickEvent(tests, r => P(r, "Status") == "Completed");
        Shoot(form, "tab-test-completed");
        PickRow(tests, r => P(r, "ResultCode") == "Passed");
        Click(tests, "btnCorrect", "dlg-correct-result");
        // Results form: built directly on the open test (its button needs the test date).
        PickEvent(tests, r => P(r, "Status") == "Upcoming");
        dynamic detail = Field(tests, "_detail");
        using (var results = (Form)New(desk, "NTA_CRMS.Dialogs.RecordResultsForm", services, (Guid)detail.Form.PromotionTestId, (object)detail))
            done.Add(Modal(() => results.ShowDialog(form), "dlg-results", f =>
            {
                ((Button)Field(f, "btnAllPassed")).PerformClick();
                var totals = ((Label)Field(f, "lblTotals")).Text;
                if (!totals.Contains(" 0 to record")) throw new Exception("Mark all passed: " + totals);
            }));

        // ---- tournaments
        Show(form, "Tournament Rosters");
        var tours = Tab(form, "Tournament Rosters");
        Click(tours, "btnNew", "dlg-new-tournament");
        PickEvent(tours, r => P(r, "Status") == "Upcoming");
        Shoot(form, "tab-tournament-open");
        Click(tours, "btnAdd", "dlg-add-entries");
        PickRow(tours, r => (bool)Prop(r, "IsActive"));
        Click(tours, "btnDiscipline", "dlg-discipline");
        Menu(tours, "mnuEdit", "dlg-edit-tournament");
        PickEvent(tours, r => P(r, "StatusCode") == "Submitted");
        Shoot(form, "tab-tournament-submitted");

        // ---- retention, inventory
        Show(form, "At-Risk");
        var retention = Tab(form, "At-Risk");
        Click(retention, "btnAction", "dlg-log-action");
        Click(retention, "btnDismiss", "dlg-dismiss");
        // Log an action for real, as staff do (Angga, 2026-11-30: it ended in an error). The list must reload.
        Answer(Btn(retention, "btnAction").PerformClick, f =>
        {
            ((TextBox)Field(f, "txtReason")).Text = "Probe: called the parent";
            ((Button)Field(f, "btnOk")).PerformClick();
        });
        WaitLoaded(retention);
        done.Add("log action saved: " + ((Label)Field(retention, "lblCount")).Text);
        // Lab 2 revision (2026-12-03): Retention Insights, each step of the loop, and a campaign from an opportunity.
        Show(form, "Retention Insights");
        var insights = Tab(form, "Retention Insights");
        WaitLoaded(insights);
        var pillSelect = desk.GetType("NTA_CRMS.UI.Pills")!.GetMethod("Select", Any)!;
        var views = (FlowLayoutPanel)Field(insights, "flpView");
        foreach (var view in new[] { "opportunities", "campaigns", "works" })
        {
            pillSelect.Invoke(null, [views, view, true]);
            WaitLoaded(insights);
            var rows = ((DataGridView)Field(insights, "grid")).Rows.Count;
            Shoot(form, "insights-" + view);
            done.Add($"insights {view}: {rows} rows");
            if (view == "opportunities" && rows > 0) Click(insights, "btnMain", "dlg-new-campaign");
        }
        Show(form, "Inventory");
        var inventory = Tab(form, "Inventory");
        Click(inventory, "btnAdd", "dlg-new-item");
        Click(inventory, "btnMove", "dlg-stock-movement", f => ((NumericUpDown)Field(f, "numQuantity")).Value = 3);

        // ---- membership cancellation, belt correction, profile
        dynamic records = Prop(services, "AthleteRecords");
        dynamic refunds = Prop(services, "Refunds");
        var filterType = ((object)records).GetType().Assembly.GetType("NTA.APPLICATION.Models.AthleteRecordFilter")!;
        Guid member = Guid.Empty;
        foreach (dynamic r in (System.Collections.IEnumerable)records.List((dynamic)Activator.CreateInstance(filterType)!))
            if (refunds.PreviewMembership(r.AthleteId).Succeeded) { member = r.AthleteId; break; }
        var cancelForm = desk.GetType("NTA_CRMS.Dialogs.CancelMembershipForm")!.GetMethod("Open", Any)!;
        done.Add(Modal(() => cancelForm.Invoke(null, [form, services, member]), "dlg-cancel-membership"));
        var profileOpen = desk.GetType("NTA_CRMS.Dialogs.AthleteProfileForm")!.GetMethod("Open", Any)!;
        done.Add(Modal(() => profileOpen.Invoke(null, [form, services, member]), "dlg-profile", f =>
        {
            if (!((Button)Field(f, "_btnBelt")).Visible || !((Button)Field(f, "_btnCancelMembership")).Visible) throw new Exception("Admin actions missing on the profile");
        }));
        done.Add(Modal(() => profileOpen.Invoke(null, [form, services, member]), "dlg-profile-development", f => ((TabControl)Field(f, "tabs")).SelectedIndex = 2));
        var editOpen = desk.GetType("NTA_CRMS.Dialogs.AthleteEditForm")!.GetMethods(Any).Single(m => m.Name == "Open");
        done.Add(Modal(() => editOpen.Invoke(null, [form, services, member]), "dlg-edit-athlete", f => { if (((ComboBox)Field(f, "cboBelt")).Enabled) throw new Exception("the belt is editable"); }));
        // Check in for this member: a picture, and every control must fit (its rules are checked in the Lab 1
        // pass). It closes with Cancel, so nothing is recorded.
        var checkInOpen = desk.GetType("NTA_CRMS.Dialogs.CheckInForm")!.GetMethod("Open", Any)!;
        done.Add(Modal(() => checkInOpen.Invoke(null, [form, services, (Guid?)member]), "dlg-checkin"));

        // ---- athlete photo and check-in QR code (2026-12-07). The probe never opens the PC's camera
        // (CameraView.Disabled: a placeholder shows), and every dialog closes with Cancel, so nothing is saved.
        var readQr = desk.GetType("NTA_CRMS.UI.Camera.QrReading", true)!.GetMethod("Read", [typeof(Bitmap)])!;
        dynamic athleteSvc30 = Prop(services, "Athletes");
        string payload = athleteSvc30.QrCode(member, 8).Value.Payload;
        done.Add(Modal(() => profileOpen.Invoke(null, [form, services, member]), "dlg-profile-qr", f =>
        {
            var switcher = (Button)Field(f, "btnShowCode");
            if (switcher.Text != "Show QR code") throw new Exception("the profile's switcher reads: " + switcher.Text);
            switcher.PerformClick();
            Lab1Probe.Pump(100);
            var portrait = (Control)Field(f, "portrait");
            if (switcher.Text != "Show photo" || !(bool)portrait.GetType().GetProperty("IsCode")!.GetValue(portrait)!) throw new Exception("the switcher did not show the QR code");
            using var picture = new Bitmap(portrait.Width, portrait.Height);
            portrait.DrawToBitmap(picture, new Rectangle(0, 0, portrait.Width, portrait.Height));
            var read = (string)readQr.Invoke(null, [picture]);
            if (read != payload)
            {
                // About 1 code in 1,000 isn't read by ZXing from the card's drawing at exactly this scale, though it reads saved
                // and at other sizes (HANDOVER 9.33). Then the picture the card shows, at its own size, must be this athlete's code.
                using var shown = new Bitmap((Image)portrait.GetType().GetProperty("Picture")!.GetValue(portrait)!);
                var own = (string)readQr.Invoke(null, [shown]);
                if (own != payload) throw new Exception($"the QR code on the profile reads '{read}' (its picture '{own}'), expected '{payload}'");
                Console.WriteLine($"      dlg-profile-qr: the card's drawing of this code did not read at its scale; the code it shows did ({payload})");
            }
        }));
        var photoAsk = desk.GetType("NTA_CRMS.Dialogs.PhotoCaptureForm")!.GetMethod("Ask", Any)!;
        done.Add(Modal(() => photoAsk.Invoke(null, [form, "Probe Athlete", null, false]), "dlg-photo", f =>
        {
            if (((Button)Field(f, "btnUse")).Enabled) throw new Exception("Use photo is enabled with no photo and no consent");
        }));
        done.Add(Modal(() => checkInOpen.Invoke(null, [form, services, (Guid?)null]), "dlg-checkin-scan", f =>
        {
            f.GetType().GetMethod("SetScanning", Any)!.Invoke(f, [true]);
            Lab1Probe.Pump(150);
            var camera = (Control)Field(f, "camera");
            if (!camera.Visible || f.ClientSize.Width < camera.Right) throw new Exception("the scanner panel is not shown beside the form");
            // A code read by the camera selects its athlete exactly as picking the name does.
            f.GetType().GetMethod("CodeRead", Any)!.Invoke(f, [payload]);
            Lab1Probe.Pump(150);
            var picked = ((ComboBox)Field(f, "cboAthlete")).SelectedItem;
            var pickedId = picked?.GetType().GetProperty("Value")!.GetValue(picked);
            var verdict = ((Label)Field(f, "lblVerdict")).Text;
            if (!Equals(pickedId, member) || !(verdict.StartsWith("Entry will be") || verdict.StartsWith("Already checked in"))) throw new Exception($"scan did not select the athlete: {pickedId} / '{verdict}'");
        }));
        // The scanner remembers it was on; later check-ins in this probe start folded, as before.
        desk.GetType("NTA_CRMS.Dialogs.CheckInForm")!.GetField("_scanOnOpen", Any)!.SetValue(null, false);

        // ---- QA round (2026-12-16): the offer editor, each step of the campaign planner, the people chooser. All close
        // with Cancel, so nothing is saved.
        var offerOpen = desk.GetType("NTA_CRMS.Dialogs.OfferForm")!.GetMethod("Open", Any)!;
        done.Add(Modal(() => offerOpen.Invoke(null, [form, services, null]), "dlg-offer"));
        var wizardNew = desk.GetType("NTA_CRMS.Dialogs.CampaignWizardForm")!.GetMethod("New", Any)!;
        for (var step = 0; step < 5; step++)
        {
            var s = step;
            done.Add(Modal(() => wizardNew.Invoke(null, [form, services]), $"dlg-campaign-{s + 1}", f =>
            {
                f.GetType().GetMethod("ShowStep", Any)!.Invoke(f, [s]);
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 1500) Lab1Probe.Pump(100);   // the live count runs in the background
            }));
        }
        var choose = desk.GetType("NTA_CRMS.Dialogs.PeopleListForm")!.GetMethod("Choose", Any)!;
        done.Add(Modal(() => choose.Invoke(null, [form, services, new List<Guid>()]), "dlg-people-choose", f =>
        {
            var grid = (DataGridView)Field(f, "grid");
            if (grid.Rows.Count > 10) throw new Exception($"the chooser shows {grid.Rows.Count} rows at once");
        }));

        // ---- emails
        dynamic emails = Prop(services, "Emails");
        var emailFilter = ((object)emails).GetType().Assembly.GetType("NTA.APPLICATION.Models.EmailFilter")!;
        Guid draft = Guid.Empty;
        foreach (dynamic e in (System.Collections.IEnumerable)emails.List((dynamic)Activator.CreateInstance(emailFilter)!))
            if (e.StatusCode == "Draft-PendingReview") { draft = e.EmailId; break; }
        if (draft != Guid.Empty)
        {
            var reviewOpen = desk.GetType("NTA_CRMS.Dialogs.EmailReviewForm")!.GetMethod("Open", Any)!;
            void FromLine(Form f, string expected)
            {
                if (((Button)Field(f, "btnSend")).Text != "Approve and send") throw new Exception("send button: " + ((Button)Field(f, "btnSend")).Text);
                var from = ((Label)Field(f, "lblFrom")).Text;
                if (!from.StartsWith("From: ") || !from.Contains(expected)) throw new Exception("from line: " + from);
                if (TextRenderer.MeasureText(from, ((Label)Field(f, "lblFrom")).Font).Width > ((Label)Field(f, "lblFrom")).Width) throw new Exception("from line does not fit: " + from);
            }
            // This probe has no cloud: the address is not known yet.
            done.Add(Modal(() => reviewOpen.Invoke(null, [form, services, draft]), "dlg-email", f => FromLine(f, "shown once this PC reaches the cloud")));
            // As after an online sign-in.
            var licences = Prop(Prop(services, "Workstation"), "Licences");
            licences.GetType().GetMethod("RememberReplyTo", Any)!.Invoke(licences, new object[] { "info@kaizen-tkd.example.com" });
            done.Add(Modal(() => reviewOpen.Invoke(null, [form, services, draft]), "dlg-email-online", f => FromLine(f, "Replies go to: info@kaizen-tkd.example.com")));
            // A welcome email says it goes with the athlete's check-in QR code (2026-12-07), and the note fits.
            Guid welcome = Guid.Empty;
            dynamic welcomeFilter = Activator.CreateInstance(emailFilter)!;
            welcomeFilter.TemplateType = "Welcome";
            foreach (dynamic e in (System.Collections.IEnumerable)emails.List(welcomeFilter))
                if (e.StatusCode == "Draft-PendingReview") { welcome = e.EmailId; break; }
            if (welcome != Guid.Empty)
                done.Add(Modal(() => reviewOpen.Invoke(null, [form, services, welcome]), "dlg-email-welcome", f =>
                {
                    var body = (Label)Field(f, "lblBody");
                    if (!body.Text.Contains("check-in QR code")) throw new Exception("the welcome email does not say it goes with the QR code: " + body.Text);
                    if (body.Left + TextRenderer.MeasureText(body.Text, body.Font).Width > f.ClientSize.Width - body.Left) throw new Exception("the QR note does not fit: " + body.Text);
                }));
            else Console.WriteLine("      (no welcome draft in the demo data to picture)");
        }

        // ---- catalog: a belt, a weight class and an at-risk rule
        dynamic catalog = Prop(services, "Catalog");
        foreach (var kind in new[] { "BeltRanks", "WeightCategories", "RiskRules" })
        {
            System.Collections.IList rows = catalog.List(kind);
            var id = (Guid?)((dynamic)rows[0]!).Id;
            done.Add(Modal(() => desk.GetType("NTA_CRMS.Dialogs.CatalogItemForm")!.GetMethod("Open", Any)!.Invoke(null, [form, services, kind, id]), "dlg-catalog-" + kind));
        }

        // ---- enrollment wizard (Angga, 2026-11-29): Next checks step 1 and saves nothing; Cancel asks, and leaves no record
        dynamic athletes = Prop(services, "Athletes");
        int before = athletes.CountAll();
        var register = desk.GetType("NTA_CRMS.Dialogs.AthleteEditForm")!.GetMethods(Any).Single(m => m.Name == "Register");
        done.Add(Modal(() => register.Invoke(null, [form, services]), "dlg-enroll-step1", f =>
        {
            T F<T>(string name) => (T)Field(f, name);
            F<Button>("btnNext").PerformClick();   // nothing filled in yet
            Lab1Probe.Pump(100);
            if (!F<Label>("lblError").Text.Contains("First name is required")) throw new Exception("step 1 problems not listed: " + F<Label>("lblError").Text);
            if (!F<Panel>("pnlPage1").Visible || F<Panel>("pnlPage2").Visible) throw new Exception("left step 1 with problems");
            F<TextBox>("txtFirst").Text = "Wizard";
            F<TextBox>("txtLast").Text = "Probe";
            var birth = F<DateTimePicker>("dtpBirthdate");
            birth.Value = DateTime.Today.AddYears(-12);
            birth.Checked = true;
            F<ComboBox>("cboGender").SelectedIndex = 1;
            F<NumericUpDown>("numWeight").Value = 40;
            F<ComboBox>("cboSpecialization").SelectedIndex = 1;
            F<ComboBox>("cboBelt").SelectedIndex = 1;
            F<TextBox>("txtEmergency").Text = "Parent 0917 000 0000";
            F<TextBox>("txtGuardianName").Text = "Parent Probe";
            F<TextBox>("txtGuardianContact").Text = "0917 000 0000";
            Lab1Probe.Pump(900);   // the problem line is checked again half a second after the last change
            if (F<Label>("lblError").Text.Length > 0) throw new Exception("the problem line still lists fixed problems: " + F<Label>("lblError").Text);
            Shoot(f, "dlg-enroll-step1-filled");
            F<Button>("btnNext").PerformClick();
            Lab1Probe.Pump(150);
            if (!F<Panel>("pnlPage2").Visible) throw new Exception("valid details did not reach step 2: " + F<Label>("lblError").Text);
            if (!F<Label>("lblSummary").Text.Contains("Wizard Probe")) throw new Exception("step 2 does not say who is enrolled: " + F<Label>("lblSummary").Text);
            Shoot(f, "dlg-enroll-step2");
            // Cancel asks first; the probe answers No, so the wizard stays open with the details kept.
            F<Button>("btnCancel").PerformClick();
            Lab1Probe.Pump(800);
            if (!f.Visible || f.IsDisposed) throw new Exception("cancel closed the wizard without asking");
            f.GetType().GetField("_dirty", Any)!.SetValue(f, false);   // let the probe close it
        }));
        if ((int)athletes.CountAll() != before) throw new Exception("a cancelled enrollment left a record");
        done.Add("enrollment wizard: step 1 checked without saving, step 2 reached, cancel asked and saved nothing");
        done.AddRange(MoreDialogs(desk, services, form));
        return done;
    }

    /// <summary>
    /// The dialogs the Lab 1 screens open, shown the way staff open them (2026-12-07): until then the probe only built
    /// them off-screen without the skin, so the fit check and the pictures never saw them. Each is cancelled.
    /// </summary>
    static List<string> MoreDialogs(Assembly desk, object services, Form form)
    {
        var done = new List<string>();
        bool Pick(Control tab, string gridName, Func<object, bool> match)
        {
            var grid = (DataGridView)Field(tab, gridName);
            var row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.DataBoundItem is { } item && match(item));
            if (row is null) return false;
            grid.CurrentCell = row.Cells[grid.Columns.Cast<DataGridViewColumn>().First(c => c.Visible).Name];
            Lab1Probe.Pump(300);
            return true;
        }
        void Open(Control tab, string button, string shot)
        {
            var b = Btn(tab, button);
            if (!b.Visible || !b.Enabled) { Console.WriteLine($"      ({shot}: {button} not available here)"); return; }
            done.Add(Modal(b.PerformClick, shot));
        }
        object? P(object o, string name) => o.GetType().GetProperty(name, Any)?.GetValue(o);

        Show(form, "Leads");
        var leads = Tab(form, "Leads");
        Open(leads, "btnAddLead", "dlg-lead-new");
        if (Pick(leads, "grid", _ => true)) Open(leads, "btnOpen", "dlg-lead-edit");

        Show(form, "Trial Bookings");
        var trials = Tab(form, "Trial Bookings");
        if (Pick(trials, "grid", _ => true)) Open(trials, "btnReschedule", "dlg-trial-reschedule");
        else Console.WriteLine("      (no scheduled trial to reschedule in the demo data)");

        Show(form, "Registration");
        var registration = Tab(form, "Registration");
        if (Pick(registration, "grid", r => P(r, "MembershipStatus") is "Active" || P(r, "Status") is "Active")) Open(registration, "btnSuspend", "dlg-suspend");

        Show(form, "Attendance");
        var attendance = Tab(form, "Attendance");
        var dates = Field(attendance, "_dates");
        dates.GetType().GetMethod("Set", Any)!.Invoke(dates, [null, null, false]);   // any date: the override request too
        attendance.GetType().GetMethod("RefreshData")!.Invoke(attendance, null);
        WaitLoaded(attendance);
        if (Pick(attendance, "grid", r => P(r, "OverrideRequested") is true)) Open(attendance, "btnOverride", "dlg-override-review");
        else Console.WriteLine("      (no override request in the demo data)");

        Show(form, "Payments");
        var payments = Tab(form, "Payments");
        if (Pick(payments, "grid", r => P(r, "IsOpen") is true)) Open(payments, "btnVoid", "dlg-void-charge");

        Show(form, "Feedback");
        var feedback = Tab(form, "Feedback");
        Open(feedback, "btnLog", "dlg-feedback-log");
        if (Pick(feedback, "grid", r => P(r, "IsOpen") is true))
        {
            Open(feedback, "btnReview", "dlg-feedback-review");
            Open(feedback, "btnResolve", "dlg-feedback-resolve");
        }

        Show(form, "Configuration");
        var configuration = Tab(form, "Configuration");
        if (Pick(configuration, "grid", _ => true)) Open(configuration, "btnEdit", "dlg-auto-email");

        Show(form, "People");
        var people = Tab(form, "People");
        Open(people, "btnAdd", "dlg-staff-new");
        if (Pick(people, "grid", _ => true)) Open(people, "btnEdit", "dlg-staff-edit");

        // Every catalog list's "Add" (three more were opened on an existing row above).
        foreach (var kind in new[] { "Plans", "Promos", "Fees", "AgeCategories", "InquiryReasons" })
            done.Add(Modal(() => desk.GetType("NTA_CRMS.Dialogs.CatalogItemForm")!.GetMethod("Open", Any)!.Invoke(null, [form, services, kind, null]), "dlg-catalog-new-" + kind));

        // The profile's corrections (each opens its own small dialog over the profile).
        dynamic athleteService = Prop(services, "Athletes");
        var member = ((System.Collections.IEnumerable)athleteService.AthleteOptions()).Cast<object>().Select(o => (Guid)P(o, "Value")!).First();
        var profileOpen = desk.GetType("NTA_CRMS.Dialogs.AthleteProfileForm")!.GetMethod("Open", Any)!;
        done.Add(Modal(() => profileOpen.Invoke(null, [form, services, member]), "dlg-profile-corrections", f =>
        {
            foreach (var (field, shot) in new[] { ("_btnDates", "dlg-correct-dates"), ("_btnBelt", "dlg-correct-belt") })
                if (f.GetType().GetField(field, Any)?.GetValue(f) is Button { Visible: true, Enabled: true } b)
                    done.Add(Modal(b.PerformClick, shot));
        }));
        return done;
    }
}
