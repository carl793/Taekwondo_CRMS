using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Text.Json;
using System.Windows.Forms;

/// <summary>
/// NTA_UI_REEL=folder (2026-12-06): footage for the product video. Drives the real app (Premium, a year of demo data)
/// through its main flows off-screen and saves every state as a picture of the window's client area, with the place
/// of the controls a pointer would go to (reel.json). Dialogs are saved on their own with the window behind them, so
/// the video can lay them over it. Nothing here checks behaviour; the probe's other passes do that.
/// </summary>
static class ReelCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;
    static object Prop(object o, string name) => o.GetType().GetProperty(name, Any)!.GetValue(o)!;

    static string _dir = "";
    static Form _main = null!;
    static Assembly _desk = null!;
    static string _lastMain = "";
    static readonly List<Dictionary<string, object?>> Shots = new();
    static readonly List<string> Problems = new();

    public static string Run(Assembly desk, object services, string dir)
    {
        _dir = dir;
        _desk = desk;
        Directory.CreateDirectory(dir);
        using var form = (Form)Activator.CreateInstance(desk.GetType("NTA_CRMS.MainForm", true)!, Any, null, [services, null], null)!;
        _main = form;
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.Location = new Point(-6000, -6000);
        form.Size = new Size(1366, 768);   // Windows keeps a window within the screen (1366 x 768 here)
        form.Show();
        Wait(2500);
        Loaded(Tab("Dashboard"));
        Wait(3000);   // the cards, recent check-ins and the cloud badge fill in after the first paint
        Tab("Dashboard").GetType().GetMethod("RefreshData")!.Invoke(Tab("Dashboard"), null);
        Loaded(Tab("Dashboard"));

        Step("dashboard", () =>
        {
            Snap("dash", Poi(Tab("Dashboard"), "btnCheckIn", "btnEnroll", "btnAddLead", "btnTakePayment", "tblToday", "tblFollowUp", "pnlRecent", "pnlAttention"));
            var check = (Button)Field(Tab("Dashboard"), "btnCheckIn");
            Hover(check, true);
            Snap("dash-hover-checkin");
            Hover(check, false);
        });
        Step("check in", () => Dialog(() => _desk.GetType("NTA_CRMS.Dialogs.CheckInForm")!.GetMethod("Open", Any)!.Invoke(null, [_main, services, null]), "checkin", f =>
        {
            var combo = (ComboBox)Field(f, "cboAthlete");
            var target = combo.Items.Cast<object>().Select(i => i.ToString()!).FirstOrDefault(t => t.StartsWith("Miguel")) ?? combo.Items[1]!.ToString()!;
            SnapDialog(f, "checkin-0", Poi(f, "cboAthlete", "btnCheckIn"));
            var typed = "";
            foreach (var ch in target.Split(' ')[0])
            {
                typed += ch;
                combo.Text = typed;
                combo.SelectionStart = typed.Length;
                Wait(60);
                SnapDialog(f, $"checkin-type-{typed.Length}");
            }
            combo.SelectedIndex = combo.Items.Cast<object>().ToList().FindIndex(i => i.ToString() == target);
            Wait(900);
            SnapDialog(f, "checkin-verdict", Poi(f, "pnlOutcome", "btnCheckIn"));
            var save = (Button)Field(f, "btnCheckIn");
            Hover(save, true);
            SnapDialog(f, "checkin-hover");
            if (save.Enabled) save.PerformClick();
            Wait(900);
        }));
        Step("dashboard after", () =>
        {
            Tab("Dashboard").GetType().GetMethod("RefreshData")!.Invoke(Tab("Dashboard"), null);
            Loaded(Tab("Dashboard"));
            Snap("dash-after");
        });

        Step("enroll", () => Dialog(() => _desk.GetType("NTA_CRMS.Dialogs.AthleteEditForm")!.GetMethods(Any).Single(m => m.Name == "Register").Invoke(null, [_main, services]), "enroll", f =>
        {
            T F<T>(string name) => (T)Field(f, name);
            SnapDialog(f, "enroll-0", Poi(f, "txtFirst", "btnNext"));
            var first = F<TextBox>("txtFirst");
            foreach (var (box, text) in new[] { (first, "Bea"), (F<TextBox>("txtLast"), "Dimaculangan") })
                for (var i = 1; i <= text.Length; i++)
                {
                    box.Text = text[..i];
                    Wait(30);
                    if (i % 2 == 0 || i == text.Length) SnapDialog(f, $"enroll-type-{box.Name}-{i:00}");
                }
            var birth = F<DateTimePicker>("dtpBirthdate");
            birth.Value = DateTime.Today.AddYears(-11).AddDays(-40);
            birth.Checked = true;
            F<ComboBox>("cboGender").SelectedIndex = 2;
            F<NumericUpDown>("numWeight").Value = 34;
            F<ComboBox>("cboSpecialization").SelectedIndex = 1;
            F<ComboBox>("cboBelt").SelectedIndex = 1;
            F<TextBox>("txtContact").Text = "0917 555 0142";
            F<TextBox>("txtEmergency").Text = "Rhea Dimaculangan 0917 555 0142";
            F<TextBox>("txtEmail").Text = "rhea.dimaculangan@example.com";
            F<TextBox>("txtGuardianName").Text = "Rhea Dimaculangan";
            F<TextBox>("txtGuardianContact").Text = "0917 555 0142";
            Wait(1000);
            SnapDialog(f, "enroll-filled", Poi(f, "btnNext", "txtAgeCategory", "txtWeightCategory"));
            F<Button>("btnNext").PerformClick();
            Wait(400);
            SnapDialog(f, "enroll-step2", Poi(f, "cboPlan", "btnSave"));
            var plan = F<ComboBox>("cboPlan");
            plan.SelectedIndex = Math.Min(1, plan.Items.Count - 1);
            Wait(500);
            SnapDialog(f, "enroll-plan", Poi(f, "txtAmountDue", "numTendered", "txtChange", "btnSave"));
            var due = decimal.TryParse(new string(F<TextBox>("txtAmountDue").Text.Where(c => char.IsDigit(c) || c == '.').ToArray()), out var d) ? d : 1000m;
            var tendered = F<NumericUpDown>("numTendered");
            tendered.Value = Math.Ceiling((due + 1) / 500m) * 500m;
            tendered.Text = tendered.Value.ToString("#,##0.00");
            f.GetType().GetMethod("RefreshDerived", Any)?.Invoke(f, null);   // as typing the amount does (KeyUp)
            Wait(500);
            SnapDialog(f, "enroll-paid", Poi(f, "txtChange", "btnSave"));
            Hover(F<Button>("btnSave"), true);
            SnapDialog(f, "enroll-hover");
            F<Button>("btnSave").PerformClick();
            Wait(1200);
        }));

        foreach (var (caption, shot) in new[] { ("Leads", "leads"), ("Trial Bookings", "trials"), ("Emails", "emails"), ("Registration", "registration"),
                     ("Attendance", "attendance"), ("Payments", "payments"), ("Feedback", "feedback"), ("Athlete Records", "records"),
                     ("At-Risk", "atrisk"), ("Inventory", "inventory"), ("Operations", "operations"), ("Revenue", "revenue"),
                     ("Catalog", "catalog"), ("Configuration", "configuration"), ("People", "people"), ("Audit Logs", "audit"),
                     ("Branch Management", "branches"), ("Branch Consolidation", "consolidation") })
            Step(shot, () =>
            {
                Show(caption);
                Snap(shot);
            });

        Step("payments counter", () =>
        {
            Show("Payments");
            var tab = Tab("Payments");
            var grid = (DataGridView)Field(tab, "grid");
            if (grid.Rows.Count > 2)
            {
                grid.CurrentCell = grid.Rows[1].Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                Wait(900);
                Snap("payments-row", Poi(tab, "grid"));
            }
        });

        Step("email review", () =>
        {
            Show("Emails");
            dynamic emails = Prop(services, "Emails");
            var filter = ((object)emails).GetType().Assembly.GetType("NTA.APPLICATION.Models.EmailFilter")!;
            Guid draft = Guid.Empty;
            foreach (dynamic e in (System.Collections.IEnumerable)emails.List((dynamic)Activator.CreateInstance(filter)!))
                if (e.StatusCode == "Draft-PendingReview") { draft = e.EmailId; break; }
            if (draft == Guid.Empty) return;
            var licences = Prop(Prop(services, "Workstation"), "Licences");
            licences.GetType().GetMethod("RememberReplyTo", Any)!.Invoke(licences, new object[] { "hello@katma-tkd.example.com" });
            Dialog(() => _desk.GetType("NTA_CRMS.Dialogs.EmailReviewForm")!.GetMethod("Open", Any)!.Invoke(null, [_main, services, draft]), "email", f =>
            {
                SnapDialog(f, "email-0", Poi(f, "btnSend"));
                Hover((Button)Field(f, "btnSend"), true);
                SnapDialog(f, "email-hover", Poi(f, "btnSend"));
            });
        });

        Step("promotion", () =>
        {
            Show("Promotion Tests");
            var tests = Tab("Promotion Tests");
            PickEvent(tests, r => (Prop(r, "Status") as string) == "Upcoming");
            Snap("tests-open", Poi(tests, "btnAdd", "btnCollect", "gridEvents", "grid"));
            dynamic detail = Field(tests, "_detail");
            using var results = (Form)Activator.CreateInstance(_desk.GetType("NTA_CRMS.Dialogs.RecordResultsForm", true)!, Any, null, [services, (Guid)detail.Form.PromotionTestId, (object)detail], null)!;
            Dialog(() => results.ShowDialog(_main), "results", f =>
            {
                SnapDialog(f, "results-0", Poi(f, "btnAllPassed"));
                ((Button)Field(f, "btnAllPassed")).PerformClick();
                Wait(400);
                SnapDialog(f, "results-passed", Poi(f, "btnAllPassed"));
            });
            PickEvent(tests, r => (Prop(r, "Status") as string) == "Completed");
            Snap("tests-completed");
        });

        Step("tournament", () =>
        {
            Show("Tournament Rosters");
            var tours = Tab("Tournament Rosters");
            PickEvent(tours, r => (Prop(r, "Status") as string) == "Upcoming");
            Snap("tour-open", Poi(tours, "btnAdd", "grid"));
            Dialog(((Button)Field(tours, "btnAdd")).PerformClick, "entries", f =>
            {
                SnapDialog(f, "entries-0");
                var picker = (Control)Field(f, "picker");
                ((Button)Field(picker, "btnAll")).PerformClick();
                Wait(400);
                SnapDialog(f, "entries-all");
            });
            PickEvent(tours, r => (Prop(r, "StatusCode") as string) == "Submitted");
            Snap("tour-submitted");
        });

        Step("insights", () =>
        {
            Show("Retention Insights");
            var insights = Tab("Retention Insights");
            Loaded(insights);
            Snap("insights-evidence");
            var select = _desk.GetType("NTA_CRMS.UI.Pills")!.GetMethod("Select", Any)!;
            var views = (FlowLayoutPanel)Field(insights, "flpView");
            foreach (var view in new[] { "opportunities", "campaigns", "works" })
            {
                select.Invoke(null, [views, view, true]);
                Loaded(insights);
                Snap("insights-" + view);
            }
        });

        Step("catalog belts", () =>
        {
            Show("Catalog");
            var tab = Tab("Catalog");
            var kinds = (ListBox)Field(tab, "lstKinds");
            foreach (var (code, shot) in new[] { ("BeltRanks", "catalog-belts"), ("WeightCategories", "catalog-weights"), ("Plans", "catalog-plans") })
            {
                var index = kinds.Items.Cast<object>().ToList().FindIndex(o => Equals(Prop(o, "Value"), code));
                if (index < 0) continue;
                kinds.SelectedIndex = index;
                Loaded(tab);
                Snap(shot, Poi(tab, "lstKinds", "grid"));
            }
            dynamic catalog = Prop(services, "Catalog");
            System.Collections.IList rows = catalog.List("BeltRanks");
            var id = (Guid?)((dynamic)rows[Math.Min(3, rows.Count - 1)]!).Id;
            Dialog(() => _desk.GetType("NTA_CRMS.Dialogs.CatalogItemForm")!.GetMethod("Open", Any)!.Invoke(null, [_main, services, "BeltRanks", id]), "belt", f => SnapDialog(f, "catalog-belt-item"));
        });

        Step("reports", () =>
        {
            Show("Reports");
            var reports = Tab("Reports");
            Loaded(reports);
            Wait(1500);
            var scroll = (ScrollableControl)Field(reports, "pnlScroll");
            var end = Math.Max(0, scroll.DisplayRectangle.Height - scroll.ClientSize.Height);
            for (var i = 0; i <= 24; i++)
            {
                var y = (int)Math.Round(end * (1 - Math.Cos(Math.PI * i / 24)) / 2);
                scroll.AutoScrollPosition = new Point(0, y);
                Wait(60);
                Snap($"reports-scroll-{i:00}");
            }
            scroll.AutoScrollPosition = Point.Empty;
            Wait(300);
        });

        Step("settings menu", () =>
        {
            Show("Dashboard");
            Snap("dark-before", Poi(_main, "btnSettings"));
            var button = (Button)Field(_main, "btnSettings");
            var menu = (ContextMenuStrip)Field(_main, "mnuSettings");
            button.PerformClick();
            Wait(400);
            ((ToolStripMenuItem)Field(_main, "mnuDarkMode")).Select();   // the pointer is on it
            Wait(150);
            SnapMenu(menu, "settings-menu", "mnuDarkMode");
            menu.Close();
            Wait(200);
            ((ToolStripMenuItem)Field(_main, "mnuDarkMode")).Checked = true;
            var waited = Stopwatch.StartNew();
            do Wait(150); while (!IsDark() && waited.Elapsed.TotalSeconds < 10);
            Wait(1500);
            Snap("dark-dash");
            button.PerformClick();
            Wait(400);
            SnapMenu(menu, "settings-menu-dark", "mnuDarkMode");
            menu.Close();
        });
        foreach (var (caption, shot) in new[] { ("Reports", "dark-reports"), ("Payments", "dark-payments"), ("Attendance", "dark-attendance"),
                     ("Promotion Tests", "dark-tests"), ("Retention Insights", "dark-insights"), ("Catalog", "dark-catalog"), ("Branch Consolidation", "dark-consolidation"), ("Emails", "dark-emails") })
            Step(shot, () =>
            {
                Show(caption);
                if (caption == "Reports") Wait(2500);
                Snap(shot);
            });
        Step("dark check-in", () => Dialog(() => _desk.GetType("NTA_CRMS.Dialogs.CheckInForm")!.GetMethod("Open", Any)!.Invoke(null, [_main, services, null]), "checkin-dark", f =>
        {
            var combo = (ComboBox)Field(f, "cboAthlete");
            combo.SelectedIndex = Math.Min(3, combo.Items.Count - 1);
            Wait(900);
            SnapDialog(f, "dark-checkin");
        }));
        // Back to light for whoever runs the app next with this preferences file.
        Step("back to light", () =>
        {
            ((ToolStripMenuItem)Field(_main, "mnuDarkMode")).Checked = false;
            Wait(1500);
        });
        form.Close();

        File.WriteAllText(Path.Combine(dir, "reel.json"), JsonSerializer.Serialize(Shots, new JsonSerializerOptions { WriteIndented = true }));
        if (Problems.Count > 0) Console.WriteLine("      reel problems: " + string.Join(" | ", Problems));
        return $"{Shots.Count} pictures in {dir}";
    }

    static bool IsDark()
    {
        var look = _desk.GetType("NTA_CRMS.UI.Theme.Look", true)!;
        return (bool)look.GetProperty("Dark", Any)!.GetValue(look.GetProperty("Current", Any)!.GetValue(null))!;
    }

    static void Step(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Problems.Add($"{what}: {ex.GetBaseException().Message}");
        }
    }

    static void Wait(int ms) => Lab1Probe.Pump(ms);

    static void Hover(Control c, bool on) =>
        _desk.GetType("NTA_CRMS.UI.Theme.Skin")!.GetMethod("Hover", Any)!.Invoke(null, [c, on]);

    static Control Tab(string caption)
    {
        var views = (System.Collections.IDictionary)Field(_main, "_views");
        return views.Values.Cast<Control>().SelectMany(v => ((TabControl)Field(v, "tabModule")).TabPages.Cast<TabPage>()).First(p => p.Text.StartsWith(caption)).Controls[0];
    }

    /// <summary>Opens the module holding the tab (creating it on first visit), then the tab, and waits for its data.</summary>
    static void Show(string caption)
    {
        var routes = (System.Collections.IDictionary)Field(_main, "_routes");
        foreach (System.Collections.DictionaryEntry e in routes)
        {
            var tabs = (System.Collections.IEnumerable)Prop(e.Value!, "Tabs");
            if (!tabs.Cast<object>().Any(t => ((string)Prop(t, "Caption")).StartsWith(caption))) continue;
            _main.GetType().GetMethod("Navigate", Any)!.Invoke(_main, [e.Key]);
            var views = (System.Collections.IDictionary)Field(_main, "_views");
            var tc = (TabControl)Field(views[e.Key]!, "tabModule");
            var page = tc.TabPages.Cast<TabPage>().First(p => p.Text.StartsWith(caption));
            tc.SelectedTab = page;
            Wait(600);
            Loaded(page.Controls[0]);
            return;
        }
        throw new Exception("no tab " + caption);
    }

    static void Loaded(Control tab)
    {
        var waited = Stopwatch.StartNew();
        do Wait(200); while (Busy(tab) && waited.Elapsed.TotalSeconds < 40);
        Wait(500);
    }

    static bool Busy(Control c) => c.UseWaitCursor || c.Controls.Cast<Control>().Any(Busy);

    static void PickEvent(Control tab, Func<object, bool> match)
    {
        var grid = (DataGridView)Field(tab, "gridEvents");
        var row = grid.Rows.Cast<DataGridViewRow>().First(r => match(r.DataBoundItem!));
        grid.CurrentCell = row.Cells[grid.Columns.Cast<DataGridViewColumn>().First(c => c.Visible).Name];
        Wait(1500);
    }

    /// <summary>Named controls of <paramref name="root"/> (fields of that name), for the pointer.</summary>
    static Dictionary<string, Control> Poi(object root, params string[] names)
    {
        var found = new Dictionary<string, Control>();
        foreach (var n in names)
            if (root.GetType().GetField(n, Any)?.GetValue(root) is Control c) found[n] = c;
        return found;
    }

    static Bitmap Client(Form f)
    {
        using var whole = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(whole, new Rectangle(0, 0, f.Width, f.Height));
        var origin = f.PointToScreen(Point.Empty);
        var area = new Rectangle(origin.X - f.Left, origin.Y - f.Top, f.ClientSize.Width, f.ClientSize.Height);
        return whole.Clone(area, PixelFormat.Format32bppArgb);
    }

    static Dictionary<string, int[]> Places(Form f, Dictionary<string, Control>? poi)
    {
        var origin = f.PointToScreen(Point.Empty);
        var places = new Dictionary<string, int[]>();
        if (poi is null) return places;
        foreach (var (name, c) in poi)
        {
            if (!c.Visible) continue;
            var r = c.RectangleToScreen(c.ClientRectangle);
            places[name] = [r.X - origin.X, r.Y - origin.Y, r.Width, r.Height];
        }
        return places;
    }

    static void Save(Bitmap bmp, string name, Dictionary<string, object?> entry)
    {
        bmp.Save(Path.Combine(_dir, name + ".png"), ImageFormat.Png);
        entry["name"] = name;
        entry["file"] = name + ".png";
        entry["w"] = bmp.Width;
        entry["h"] = bmp.Height;
        entry["dark"] = IsDark();
        Shots.Add(entry);
    }

    static void Snap(string name, Dictionary<string, Control>? poi = null)
    {
        Wait(150);
        using var bmp = Client(_main);
        // The sidebar's module buttons are always places the pointer can go to.
        var places = Places(_main, poi);
        foreach (var nav in new[] { "btnNavDashboard", "btnNavLeads", "btnNavAthletes", "btnNavPayments", "btnNavDevelopment", "btnNavBusiness", "btnNavReports", "btnSettings", "btnSync" })
            if (_main.GetType().GetField(nav, Any)?.GetValue(_main) is Control c && c.Visible)
                places.TryAdd(nav, Places(_main, new() { [nav] = c })[nav]);
        Save(bmp, name, new() { ["kind"] = "main", ["poi"] = places });
        _lastMain = name;
    }

    static void SnapDialog(Form f, string name, Dictionary<string, Control>? poi = null)
    {
        Wait(120);
        using var bmp = Client(f);
        var mainOrigin = _main.PointToScreen(Point.Empty);
        var origin = f.PointToScreen(Point.Empty);
        Save(bmp, name, new()
        {
            ["kind"] = "dialog", ["over"] = _lastMain, ["title"] = f.Text,
            ["x"] = origin.X - mainOrigin.X, ["y"] = origin.Y - mainOrigin.Y, ["poi"] = Places(f, poi)
        });
    }

    static void SnapMenu(ToolStripDropDown menu, string name, string item)
    {
        using var bmp = new Bitmap(menu.Width, menu.Height);
        menu.DrawToBitmap(bmp, new Rectangle(0, 0, menu.Width, menu.Height));
        var mainOrigin = _main.PointToScreen(Point.Empty);
        var places = new Dictionary<string, int[]>();
        foreach (ToolStripItem i in menu.Items)
            if (i.Name == item) places[item] = [i.Bounds.X, i.Bounds.Y, i.Bounds.Width, i.Bounds.Height];
        Save(bmp, name, new() { ["kind"] = "menu", ["over"] = _lastMain, ["x"] = menu.Left - mainOrigin.X, ["y"] = menu.Top - mainOrigin.Y, ["poi"] = places });
    }

    /// <summary>Opens a modal dialog, lets <paramref name="script"/> work in it, and makes sure it is closed afterwards.</summary>
    static void Dialog(Action open, string what, Action<Form> script)
    {
        string? problem = null;
        var started = Stopwatch.StartNew();
        var done = false;
        using var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) =>
        {
            if (done) return;
            var form = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f != _main && f.Name != "OpeningForm");
            if (form is null)
            {
                if (started.Elapsed.TotalSeconds > 30) { problem = "never opened"; done = true; timer.Stop(); }
                return;
            }
            done = true;
            timer.Stop();
            try
            {
                Wait(700);
                script(form);
            }
            catch (Exception ex) { problem = ex.GetBaseException().Message; }
            finally
            {
                foreach (var left in Application.OpenForms.Cast<Form>().Where(f => f.Modal && f != _main && f.Name != "OpeningForm").Reverse().ToList())
                {
                    left.GetType().GetField("_dirty", Any)?.SetValue(left, false);
                    left.DialogResult = DialogResult.Cancel;
                    left.Close();
                }
            }
        };
        timer.Start();
        open();
        if (problem is not null) Problems.Add($"{what}: {problem}");
    }
}
