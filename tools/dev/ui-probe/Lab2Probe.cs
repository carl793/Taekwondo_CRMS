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

    static void Shoot(Control c, string name)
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
            var form = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal);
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
                // Every control must fit inside the dialog.
                foreach (Control c in form.Controls)
                    if (c.Visible && (c.Right > form.ClientSize.Width + 1 || c.Bottom > form.ClientSize.Height + 1)) problem ??= $"{c.Name} is cut off ({c.Bounds} in {form.ClientSize})";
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
        foreach (var nav in open)
        {
            navigate.Invoke(form, [nav]);
            var tc = (TabControl)Field(views[nav]!, "tabModule");
            for (var i = 0; i < tc.TabPages.Count; i++)
            {
                tc.SelectedIndex = i;
                var content = tc.TabPages[i].Controls[0];
                var waited = Stopwatch.StartNew();
                do Lab1Probe.Pump(400); while (content.UseWaitCursor && waited.Elapsed.TotalSeconds < 30);
                Lab1Probe.Pump(500);   // second-stage loads (selected event, movements)
                if (content.GetType().Name == "ComingSoonTab") { names.Add(tc.TabPages[i].Text + "=coming soon"); continue; }
                foreach (var cut in CutOff(content)) names.Add($"{tc.TabPages[i].Text}: {cut}");
                Shoot(form, "tab-" + Safe(tc.TabPages[i].Text));
                names.Add(tc.TabPages[i].Text);
            }
        }
        onForm?.Invoke(form);
        form.Close();
        var cutOff = names.Where(n => n.Contains("CUT OFF") && new[] { "Promotion", "Tournament", "At-Risk", "Inventory", "Reports" }.Any(n.StartsWith)).ToList();
        if (cutOff.Count > 0) throw new Exception(string.Join(" | ", cutOff));
        return string.Join(" | ", names);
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
        PickEvent(tests, r => P(r, "Status") == "Open");
        Shoot(form, "tab-test-open");
        Click(tests, "btnAdd", "dlg-add-athletes");
        Click(tests, "btnEdit", "dlg-edit-test");
        Click(tests, "btnCollect", "dlg-collect-fees", f =>
        {
            ((NumericUpDown)Field(f, "numTendered")).Value = 100000;
            if (!((Button)Field(f, "btnSave")).Enabled) throw new Exception("save not enabled with enough money");
        });
        PickRow(tests, r => (bool)Prop(r, "IsOwed"));
        Click(tests, "btnAllowUnpaid", "dlg-allow-unpaid");
        Click(tests, "btnWaive", "dlg-waive");
        Click(tests, "btnPay", "dlg-pay", f => { if (!((ComboBox)Field(f, "cboCharge")).Text.StartsWith("Open charge: Promotion test:")) throw new Exception("Pay does not preselect the event fee: " + ((ComboBox)Field(f, "cboCharge")).Text); });
        PickRow(tests, r => P(r, "Payment") == "Paid");
        Click(tests, "btnWithdraw", "dlg-withdraw-refund", f => { if (!((CheckBox)Field(f, "chkRefund")).Visible) throw new Exception("an Admin is not offered the refund"); });
        Click(tests, "btnCancelEvent", "dlg-cancel-test");
        PickEvent(tests, r => P(r, "Status") == "Completed");
        Shoot(form, "tab-test-completed");
        PickRow(tests, r => P(r, "ResultCode") == "Passed");
        Click(tests, "btnCorrect", "dlg-correct-result");
        // Results form: built directly on the open test (its button needs the test date).
        PickEvent(tests, r => P(r, "Status") == "Open");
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
        PickEvent(tours, r => P(r, "Status") == "Open");
        Shoot(form, "tab-tournament-open");
        Click(tours, "btnAdd", "dlg-add-entries");
        PickRow(tours, r => (bool)Prop(r, "IsActive"));
        Click(tours, "btnDiscipline", "dlg-discipline");
        Click(tours, "btnEdit", "dlg-edit-tournament");
        PickEvent(tours, r => P(r, "StatusCode") == "Submitted");
        Shoot(form, "tab-tournament-submitted");

        // ---- retention, inventory
        Show(form, "At-Risk");
        var retention = Tab(form, "At-Risk");
        Click(retention, "btnAction", "dlg-log-action");
        Click(retention, "btnDismiss", "dlg-dismiss");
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
        }

        // ---- catalog: a belt, a weight class and an at-risk rule
        dynamic catalog = Prop(services, "Catalog");
        foreach (var kind in new[] { "BeltRanks", "WeightCategories", "RiskRules" })
        {
            System.Collections.IList rows = catalog.List(kind);
            var id = (Guid?)((dynamic)rows[0]!).Id;
            done.Add(Modal(() => desk.GetType("NTA_CRMS.Dialogs.CatalogItemForm")!.GetMethod("Open", Any)!.Invoke(null, [form, services, kind, id]), "dlg-catalog-" + kind));
        }
        return done;
    }
}
