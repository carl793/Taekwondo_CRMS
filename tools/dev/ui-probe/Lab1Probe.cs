using System.Diagnostics;
using System.Reflection;

// Lab 1 additions to the off-screen UI probe: every tab loads its data, the role lock hides
// Business Management from Desk Staff, and every new dialog is constructed (and filled).
static class Lab1Probe
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    public static void Pump(int ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }

    static object Prop(object o, string name) => o.GetType().GetProperty(name, Any)!.GetValue(o)!;

    static object New(Assembly a, string type, params object[] args) =>
        a.GetType(type, true)!.GetConstructors(Any).First(c => c.GetParameters().Length == args.Length).Invoke(args);

    /// <summary>Selects every tab of every opened module, lets the loads finish, and checks each grid got data bound.</summary>
    public static List<string> ActivateAllTabs(Form form)
    {
        var views = (System.Collections.IDictionary)form.GetType().GetField("_views", Any)!.GetValue(form)!;
        var report = new List<string>();
        foreach (Control view in views.Values)
        {
            var tc = (TabControl)view.GetType().GetField("tabModule", Any)!.GetValue(view)!;
            for (var i = 0; i < tc.TabPages.Count; i++)
            {
                tc.SelectedIndex = i;
                view.GetType().GetMethod("ActivateCurrentTab")!.Invoke(view, null);
            }
        }
        // Wait until every activated tab's grids are bound (slow machine: up to 30 s), then check.
        var waited = Stopwatch.StartNew();
        while (waited.ElapsedMilliseconds < 30000)
        {
            Pump(500);
            var pending = views.Values.Cast<Control>()
                .SelectMany(v => ((TabControl)v.GetType().GetField("tabModule", Any)!.GetValue(v)!).TabPages.Cast<TabPage>())
                .Where(p => p.Controls[0].GetType().Name != "ComingSoonTab")
                .SelectMany(p => All(p.Controls[0]).OfType<DataGridView>())
                .Any(g => g.DataSource is null && g.Columns.Count == 0);   // the Reports tables are filled by hand
            if (!pending) break;
        }
        report.Add($"(loaded in {waited.Elapsed.TotalSeconds:0.0}s)");
        foreach (Control view in views.Values)
        {
            var tc = (TabControl)view.GetType().GetField("tabModule", Any)!.GetValue(view)!;
            foreach (TabPage page in tc.TabPages)
            {
                var content = page.Controls[0];
                if (content.GetType().Name == "ComingSoonTab") { report.Add($"{page.Text}=coming-soon"); continue; }
                var grids = All(content).OfType<DataGridView>().ToList();
                var unbound = grids.Where(g => g.DataSource is null && g.Columns.Count == 0).ToList();
                if (unbound.Count > 0) throw new Exception($"{page.Text}: grid(s) not bound after loading: {string.Join(",", unbound.Select(g => g.Name))}");
                report.Add($"{page.Text}={string.Join("+", grids.Select(g => g.DataSource is System.Collections.IList l ? l.Count : g.Rows.Count))}");
            }
        }
        return report;
    }

    /// <summary>Revenue tab: 6 tiles, breakdown + transactions views bind. Dashboard: Admin sees the money cards (and, from Standard, the Manager cards).</summary>
    public static string Revenue(Form form, int expectedCards)
    {
        var views = (System.Collections.IDictionary)form.GetType().GetField("_views", Any)!.GetValue(form)!;
        var pages = views.Values.Cast<Control>()
            .SelectMany(v => ((TabControl)v.GetType().GetField("tabModule", Any)!.GetValue(v)!).TabPages.Cast<TabPage>()).ToList();
        var revenue = pages.Single(p => p.Text == "Revenue").Controls[0];
        if (revenue.GetType().Name != "RevenueTab") throw new Exception("Revenue tab is " + revenue.GetType().Name);
        var tiles = (FlowLayoutPanel)revenue.GetType().GetField("flpTiles", Any)!.GetValue(revenue)!;
        if (tiles.Controls.Count != 6) throw new Exception($"Revenue shows {tiles.Controls.Count} tiles, expected 6");
        var grid = (DataGridView)revenue.GetType().GetField("grid", Any)!.GetValue(revenue)!;
        var groupHeader = grid.Columns["Group"]?.HeaderText;
        var view = (ComboBox)revenue.GetType().GetField("cboView", Any)!.GetValue(revenue)!;
        view.SelectedIndex = view.Items.Count - 1;   // Transactions
        var waited = Stopwatch.StartNew();
        while (grid.Columns["Notes"] is null && waited.ElapsedMilliseconds < 20000) Pump(250);
        if (grid.Columns["Notes"] is null) throw new Exception("Transactions view did not bind");
        var dash = pages.Single(p => p.Text == "Dashboard").Controls[0];
        var cards = (System.Collections.IList)dash.GetType().GetField("_cards", Any)!.GetValue(dash)!;
        if (cards.Count != expectedCards) throw new Exception($"Admin dashboard shows {cards.Count} cards, expected {expectedCards}");
        // Version 3 (2026-11-29): two groups, "Today at the club" and "Follow up", of up to four cards each.
        var today = (TableLayoutPanel)dash.GetType().GetField("tblToday", Any)!.GetValue(dash)!;
        var follow = (TableLayoutPanel)dash.GetType().GetField("tblFollowUp", Any)!.GetValue(dash)!;
        if (today.Controls.Count is 0 or > 4 || follow.Controls.Count is 0 or > 4 || today.Controls.Count + follow.Controls.Count != cards.Count)
            throw new Exception($"dashboard cards not in two groups of up to 4 ({today.Controls.Count} + {follow.Controls.Count})");
        var cardTitles = cards.Cast<Control>().Select(c => c.Text);
        var tileTitles = tiles.Controls.Cast<Control>().Select(t => t.Controls[0].Text);
        return $"revenue tiles: {string.Join(", ", tileTitles)}; breakdown column '{groupHeader}'; transactions view bound; " +
               $"dashboard {cards.Count} cards ({today.Controls.Count} today, {follow.Controls.Count} follow-up): {string.Join(", ", cardTitles)}";
    }

    static IEnumerable<Control> All(Control root)
    {
        foreach (Control c in root.Controls)
        {
            yield return c;
            foreach (var d in All(c)) yield return d;
        }
    }

    /// <summary>Registers one athlete through the real service (as the signed-in Admin) and returns its id.</summary>
    public static Guid RegisterAthlete(object services)
    {
        dynamic athletes = Prop(services, "Athletes");
        dynamic lk = athletes.LoadLookups();
        dynamic m = athletes.NewAthlete(lk);
        m.FirstName = "Ana"; m.LastName = "Probe";
        m.Birthdate = new DateOnly(2013, 3, 4);
        m.Gender = "Female"; m.WeightKg = 35m; m.Specialization = "Poomsae";
        m.EmergencyContact = "Mom 09170000000"; m.GuardianName = "Mom Probe"; m.GuardianContactNumber = "09170000000";
        System.Collections.IList plans = lk.MembershipPlanOptions();
        m.MembershipPlanId = (Guid)((dynamic)plans[0]!).Value;
        var derive = ((object)athletes).GetType().GetMethod("Derive")!;
        m.AmountTendered = ((dynamic)derive.Invoke(null, [(object)m, (object)lk])!).AmountDue;
        dynamic result = athletes.Register(m);
        if (!result.Succeeded) throw new Exception("register failed: " + result.ErrorText);
        return result.Value;
    }

    /// <summary>Constructs (and fills) every new dialog. Returns a one-line summary.</summary>
    public static string Dialogs(Assembly desk, object services, Guid athleteId, Guid adminId, string tier)
    {
        var notes = new List<string>();

        using (var profile = (Form)New(desk, "NTA_CRMS.Dialogs.AthleteProfileForm", services, athleteId))
        {
            if (!(bool)profile.GetType().GetMethod("Reload", Any)!.Invoke(profile, null)!) throw new Exception("profile did not load");
            var dev = (Panel)profile.GetType().GetField("pnlDevelopment", Any)!.GetValue(profile)!;
            var texts = All(dev).OfType<Label>().Select(l => l.Text).ToList();
            var notInPlan = texts.Count(t => t.Contains("not available in the Basic plan"));
            if (tier == "Basic" && notInPlan != 2) throw new Exception($"Basic profile should show 2 'not available' messages, got {notInPlan}");
            if (tier != "Basic" && notInPlan != 0) throw new Exception($"{tier} profile shows 'not available' messages");
            var overview = (Panel)profile.GetType().GetField("pnlOverview", Any)!.GetValue(profile)!;
            notes.Add($"profile: {overview.Controls.Count} overview labels, {notInPlan} not-in-plan notes");
        }

        // Check-in opened from an athlete card (preselected): the button must be usable.
        using (var checkIn = (Form)New(desk, "NTA_CRMS.Dialogs.CheckInForm", services, (Guid?)athleteId))
        {
            var btn = (Button)checkIn.GetType().GetField("btnCheckIn", Any)!.GetValue(checkIn)!;
            if (!btn.Enabled || btn.Text != "Check in") throw new Exception($"preselected check-in: button '{btn.Text}' enabled={btn.Enabled}");
        }
        dynamic athletesSvc = Prop(services, "Athletes");
        athletesSvc.SetSuspended(athleteId, true, "probe");
        using (var checkIn = (Form)New(desk, "NTA_CRMS.Dialogs.CheckInForm", services, (Guid?)athleteId))
        {
            var btn = (Button)checkIn.GetType().GetField("btnCheckIn", Any)!.GetValue(checkIn)!;
            var ovr = (Button)checkIn.GetType().GetField("btnOverride", Any)!.GetValue(checkIn)!;
            if (!btn.Enabled || btn.Text != "Record denied entry" || !ovr.Text.EndsWith("...")) throw new Exception($"denied check-in: '{btn.Text}' / '{ovr.Text}'");
            notes.Add($"check-in from card: enabled; denied shows '{btn.Text}' + '{ovr.Text}'");
        }
        // Override review dialog for a real request on the (suspended -> denied) athlete
        dynamic attendance = Prop(services, "Attendance");
        dynamic outcome = attendance.CheckIn(athleteId);
        attendance.RequestOverride(outcome.Value.AttendanceId, "probe request");
        var filterType = ((object)attendance).GetType().Assembly.GetType("NTA.APPLICATION.Models.AttendanceFilter")!;
        object? requested = null;
        foreach (dynamic r in (System.Collections.IEnumerable)attendance.List((dynamic)Activator.CreateInstance(filterType)!))
            if (r.OverrideRequested) { requested = r; break; }
        if (requested is null) throw new Exception("no requested row listed");
        using (var review = (Form)New(desk, "NTA_CRMS.Dialogs.OverrideReviewForm", services, requested))
        {
            var info = (Label)review.GetType().GetField("lblInfo", Any)!.GetValue(review)!;
            if (!info.Text.Contains("probe request")) throw new Exception("review dialog doesn't show the request");
        }
        notes.Add("override review dialog");
        athletesSvc.SetSuspended(athleteId, false, "probe");
        if (tier == "Premium")
        {
            // Once a day: after the athlete is let in, the check-in form is blocked.
            dynamic letIn = attendance.CheckIn(athleteId);
            if (!letIn.Succeeded || !letIn.Value.IsAllowed) throw new Exception("probe athlete could not check in: " + letIn.ErrorText);
            using var blocked = (Form)New(desk, "NTA_CRMS.Dialogs.CheckInForm", services, (Guid?)athleteId);
            var btn = (Button)blocked.GetType().GetField("btnCheckIn", Any)!.GetValue(blocked)!;
            var verdict = (Label)blocked.GetType().GetField("lblVerdict", Any)!.GetValue(blocked)!;
            if (btn.Enabled || !verdict.Text.StartsWith("Already checked in today")) throw new Exception($"second check-in not blocked: '{verdict.Text}', enabled={btn.Enabled}");
            notes.Add("once a day: check-in form blocked after the athlete was let in");
        }
        // Payment form: every plan is offered for a renewal; choosing another plan explains the switch.
        // (Round 3: the dialog holds the same payment counter as the Payments tab.)
        using (var pay = (Form)New(desk, "NTA_CRMS.Dialogs.RecordPaymentForm", services, (Guid?)athleteId, (string)null, (Guid?)null))
        {
            var counter = pay.GetType().GetField("counter", Any)!.GetValue(pay)!;
            var types = (ComboBox)counter.GetType().GetField("cboChargeType", Any)!.GetValue(counter)!;
            var auto = (Label)counter.GetType().GetField("lblAutoFill", Any)!.GetValue(counter)!;
            var labels = types.Items.Cast<object>().Select(o => (string)o.GetType().GetProperty("Label")!.GetValue(o)!).ToList();
            var plansOffered = labels.Count(l => l.StartsWith("Membership"));
            if (plansOffered < 4 || !labels[types.SelectedIndex].Contains("(current plan)")) throw new Exception("payment form plans: " + string.Join(" | ", labels));
            types.SelectedIndex = labels.FindIndex(l => l.Contains("Annual") && !l.Contains("Semi"));
            if (!auto.Text.Contains("switches from")) throw new Exception("payment form, Annual chosen: " + auto.Text);
            notes.Add($"payment form: {plansOffered} plans offered, current preselected; Annual explains the switch");
        }
        dynamic catalog = Prop(services, "Catalog");
        var heights = new List<string>();
        foreach (var kind in new[] { "Plans", "Promos", "Fees", "BeltRanks", "AgeCategories", "WeightCategories", "InquiryReasons" })
        {
            System.Collections.IList rows = catalog.List(kind);
            if (rows.Count == 0) throw new Exception($"catalog {kind} is empty");
            dynamic existing = catalog.Get(kind, ((dynamic)rows[0]!).Id);
            if (!existing.Succeeded) throw new Exception($"catalog get {kind}: {existing.ErrorText}");
            foreach (var model in kind == "Fees" ? new object[] { existing.Value } : new object[] { catalog.New(kind), existing.Value })
            {
                using var form = (Form)New(desk, "NTA_CRMS.Dialogs.CatalogItemForm", services, model);
                var save = (Button)form.GetType().GetField("btnSave", Any)!.GetValue(form)!;
                var error = (Label)form.GetType().GetField("lblError", Any)!.GetValue(form)!;
                if (save.Top <= error.Top || form.ClientSize.Height < save.Bottom) throw new Exception($"{kind}: buttons misplaced");
            }
            heights.Add($"{kind}");
        }
        notes.Add($"catalog editor: {heights.Count} lists x new/edit");

        dynamic people = Prop(services, "People");
        using (var f = (Form)New(desk, "NTA_CRMS.Dialogs.StaffEditForm", services, (object)people.New())) { }
        using (var f = (Form)New(desk, "NTA_CRMS.Dialogs.StaffEditForm", services, (object)people.Get(adminId).Value)) { }
        using (var f = (Form)New(desk, "NTA_CRMS.Dialogs.PasswordResetForm", services, adminId, "Admin")) { }
        notes.Add("staff editor (new + self) + password reset");

        dynamic config = Prop(services, "Configuration");
        dynamic existingEmail = config.Get("MembershipRenewal");
        if (!existingEmail.Succeeded) throw new Exception("automatic email: " + existingEmail.ErrorText);
        foreach (var model in new object[] { config.New(), existingEmail.Value })
        {
            using var f = (Form)New(desk, "NTA_CRMS.Dialogs.AutomaticEmailForm", services, model);
            var preview = (TextBox)f.GetType().GetField("txtPreview", Any)!.GetValue(f)!;
            var trigger = (Label)f.GetType().GetField("lblTriggerText", Any)!.GetValue(f)!;
            var expected = ReferenceEquals(model, existingEmail.Value) || tier != "Basic" ? "before a membership expires" : "before a booked free trial";   // Basic adds lead emails only
            if (!preview.Text.Contains("Maria") || !trigger.Text.Contains(expected)) throw new Exception($"automatic email editor: '{trigger.Text}'");
        }
        notes.Add("automatic email editor, new + built-in (trigger + preview filled)");
        return string.Join("; ", notes);
    }
}
