using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using Microsoft.Data.SqlClient;

/// <summary>
/// NTA_UI_BRANCHFLOW=&lt;folder&gt;: documentation pictures of adding a branch, start to finish, with the real windows
/// clicked in order on THROWAWAY databases (NTA_T_BF_*) and the real NTA.API (Debug build, port 5098):
/// Main asks for a branch → the Provider Console approves it and shows the key → the sign-in screen finds the new
/// branch → its key is pasted (the database is created then) → the branch's set-up (its own Admin) → back to the
/// sign-in → signed in at the new branch: no records, only the club's set-up from Main → Main takes the new Admin in
/// and its reports list the branch. Every database and the API are removed at the end.
/// </summary>
static class BranchFlowShots
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const string Api = "http://localhost:5098";
    const string Pw = "Probe#1234";
    const string AdminEmail = "toril.admin@example.com";
    const string AdminPw = "Toril#2026";

    static string _folder = "";
    static int _n;
    static readonly List<string> Saved = new();

    // ---------------------------------------------------------------- reflection plumbing

    static object New(Assembly a, string type, params object[] args) =>
        a.GetType(type, true)!.GetConstructors(Any).First(c => c.GetParameters().Length == args.Length).Invoke(args);

    static object Call(object o, string name, params object[] args) => Invoke(o.GetType(), o, name, args);
    static object Static(Assembly a, string type, string name, params object[] args) => Invoke(a.GetType(type, true)!, null, name, args);

    static object Invoke(Type t, object target, string name, object[] args)
    {
        foreach (var m in t.GetMethods(Any).Where(m => m.Name == name))
        {
            var ps = m.GetParameters();
            if (ps.Length < args.Length || ps.Skip(args.Length).Any(p => !p.IsOptional)) continue;
            if (args.Where((a, i) => a is not null && !ps[i].ParameterType.IsInstanceOfType(a)).Any()) continue;
            var all = args.Concat(ps.Skip(args.Length).Select(p => p.DefaultValue is DBNull ? null : p.DefaultValue)).ToArray();
            return m.Invoke(target, all);
        }
        throw new MissingMethodException(t.Name, name);
    }

    static object Get(object o, string name)
    {
        for (var t = o.GetType(); t is not null; t = t.BaseType)
        {
            if (t.GetProperty(name, Any | BindingFlags.DeclaredOnly) is { } p) return p.GetValue(o);
            if (t.GetField(name, Any | BindingFlags.DeclaredOnly) is { } f) return f.GetValue(o);
        }
        throw new MissingMemberException(o.GetType().Name, name);
    }

    static T Get<T>(object o, string name) => (T)Get(o, name);
    static void Set(object o, string name, object value) => o.GetType().GetProperty(name, Any)!.SetValue(o, value);

    /// <summary>Waits for a task with the window messages flowing, then returns its result (null for a plain Task).</summary>
    static object Await(object task)
    {
        var t = (Task)task;
        var waited = Stopwatch.StartNew();
        while (!t.IsCompleted)
        {
            if (waited.Elapsed.TotalMinutes > 5) throw new TimeoutException("a task took over 5 minutes");
            Lab1Probe.Pump(50);
        }
        if (t.IsFaulted) throw t.Exception!.GetBaseException();
        var result = t.GetType().GetProperty("Result");
        return result is null || t.GetType().GetGenericArguments() is [{ Name: "VoidTaskResult" }] ? null : result.GetValue(t);
    }

    /// <summary>The value of a succeeded OperationResult, or an error with its text.</summary>
    static object Ok(object result, string what)
    {
        if (!(bool)Get(result, "Succeeded")) throw new Exception($"{what}: {Get(result, "ErrorText")}");
        return result.GetType().GetProperty("Value") is { } v ? v.GetValue(result) : null;
    }

    static void WaitFor(Func<bool> done, string what, int seconds = 60)
    {
        var waited = Stopwatch.StartNew();
        while (!done())
        {
            if (_failure is not null) throw new Exception("in a dialog: " + _failure.Message, _failure);
            if (waited.Elapsed.TotalSeconds > seconds) throw new TimeoutException("waited too long for " + what);
            Lab1Probe.Pump(100);
        }
    }

    // ---------------------------------------------------------------- pictures

    static string NextName(string name) => Path.Combine(_folder, $"{++_n:00}-{name}.png");

    static void Shoot(Control c, string name)
    {
        Lab1Probe.Pump(300);
        var path = NextName(name);
        using var bmp = new Bitmap(c.Width, c.Height);
        c.DrawToBitmap(bmp, new Rectangle(0, 0, c.Width, c.Height));
        bmp.Save(path, ImageFormat.Png);
        Saved.Add(Path.GetFileName(path));
        Console.WriteLine("      picture " + Path.GetFileName(path));
    }

    /// <summary>The next message box this process shows is pictured (then closed by the watcher).</summary>
    static void PictureNextMessage(string name)
    {
        var path = NextName(name);
        Saved.Add(Path.GetFileName(path));
        MessageBoxWatch.NextShot = path;
    }

    // Dialogs: each expected window is answered by its own step when it opens (inside its modal loop).
    static readonly Queue<(string Type, Action<Form> Act)> Expected = new();
    static readonly HashSet<Form> Handled = new();
    static Exception _failure;

    static void Expect(string type, Action<Form> act) => Expected.Enqueue((type, act));

    static System.Windows.Forms.Timer Watch()
    {
        var timer = new System.Windows.Forms.Timer { Interval = 250 };
        timer.Tick += (_, _) =>
        {
            if (Expected.Count == 0) return;
            var (type, act) = Expected.Peek();
            var form = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Visible && f.GetType().Name == type && !Handled.Contains(f));
            if (form is null) return;
            Handled.Add(form);
            Expected.Dequeue();
            try { act(form); }
            catch (Exception ex)
            {
                _failure ??= ex;
                Console.WriteLine($"      FAILED in {type}: {ex.GetBaseException().Message}");
                try { form.Close(); } catch { }
            }
        };
        timer.Start();
        return timer;
    }

    static Form OffScreen(Form f, int width, int height)
    {
        f.StartPosition = FormStartPosition.Manual;
        f.ShowInTaskbar = false;
        f.WindowState = FormWindowState.Normal;
        f.Location = new Point(-6000, -6000);
        if (width > 0) f.Size = new Size(width, height);
        return f;
    }

    /// <summary>Opens a tab of the main window (by its caption) and waits for its data.</summary>
    static Control ShowTab(Form main, string caption)
    {
        var views = (System.Collections.IDictionary)Get(main, "_views");
        var navigate = main.GetType().GetMethod("Navigate", Any)!;
        // A module's view is made on its first visit: open the modules one by one until the tab is there.
        bool Has() => views.Values.Cast<object>().Any(v => ((TabControl)Get(v, "tabModule")).TabPages.Cast<TabPage>().Any(p => p.Text.StartsWith(caption)));
        foreach (var button in ((List<Button>)Get(main, "_open")).ToList())
        {
            if (Has()) break;
            navigate.Invoke(main, [button]);
            Lab1Probe.Pump(300);
        }
        foreach (System.Collections.DictionaryEntry e in views)
        {
            var tabs = (TabControl)Get(e.Value!, "tabModule");
            var page = tabs.TabPages.Cast<TabPage>().FirstOrDefault(p => p.Text.StartsWith(caption));
            if (page is null) continue;
            navigate.Invoke(main, [e.Key]);
            tabs.SelectedTab = page;
            Lab1Probe.Pump(500);
            var content = page.Controls[0];
            Lab2Probe.WaitLoaded(content);
            Lab1Probe.Pump(800);
            return content;
        }
        throw new Exception("no tab " + caption);
    }

    static Form OpenMain(Assembly desk, object services)
    {
        var form = OffScreen((Form)New(desk, "NTA_CRMS.MainForm", services, null), 1366, 768);
        form.Show();
        var views = (System.Collections.IDictionary)Get(form, "_views");
        Lab2Probe.WaitLoaded(((TabControl)Get(views.Values.Cast<Control>().First(), "tabModule")).TabPages[0].Controls[0]);
        Lab1Probe.Pump(800);
        return form;
    }

    static void Click(object o, string button) => ((Button)Get(o, button)).PerformClick();
    static void Type(object o, string box, string text) => ((TextBox)Get(o, box)).Text = text;

    // ---------------------------------------------------------------- the run

    public static string Run(Assembly desk, Assembly prov, Assembly appl, Assembly infra, Func<string, string> cs, string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
        var listFile = Path.Combine(Path.GetTempPath(), "nta-branchflow-workstations.json");
        if (File.Exists(listFile)) File.Delete(listFile);
        Drop(cs);
        Process api = null;
        using var watcher = Watch();
        try
        {
            Console.WriteLine("  set-up: provider, Premium club, Main + Branch 2 (as on the demo laptop)");
            var cfg = new Dictionary<string, string>
            {
                ["MasterLocal"] = cs("NTA_T_BF_MasterLocal"), ["MasterCloud"] = cs("NTA_T_BF_MasterCloud"), ["CloudBF"] = cs("NTA_T_BF_Cloud"),
            };
            Func<string, string> lookup = k => cfg.GetValueOrDefault(k);
            var md = New(appl, "NTA.APPLICATION.Provider.MasterDatabases", lookup);
            Call(md, "MigrateLocal");
            Static(appl, "NTA.APPLICATION.Provider.MasterSeeder", "Seed", md);
            var pauth = New(appl, "NTA.APPLICATION.Provider.ProviderAuthService", md);
            Ok(Call(pauth, "CreateFirstAdmin", "owner@nta.dev", "Gym#Key2468", "Gym#Key2468"), "provider admin");
            var psession = Ok(Call(pauth, "Login", "owner@nta.dev", "Gym#Key2468"), "provider sign-in");
            var tenants = New(appl, "NTA.APPLICATION.Provider.TenantAdminService", md, psession);
            var model = New(appl, "NTA.APPLICATION.Provider.NewTenantModel");
            Set(model, "Code", "tenant-c");
            Set(model, "Name", "Katma Taekwondo Club");
            Set(model, "ContactEmail", "club@example.com");
            Set(model, "Tier", "Premium");
            Set(model, "PaidUntil", (DateOnly?)DateOnly.FromDateTime(DateTime.Today).AddMonths(6));
            Set(model, "MainBranchName", "Main Branch");
            Set(model, "CloudCredentialKey", "CloudBF");
            var companyId = (Guid)Ok(Call(tenants, "Create", model), "club");
            var detail = Ok(Call(tenants, "Get", companyId), "club detail");
            var mainId = (Guid)Get(((System.Collections.IEnumerable)Get(detail, "Branches")).Cast<object>().Single(b => (bool)Get(b, "IsMain")), "BranchId");
            var mainKey = (string)Get(Ok(Call(tenants, "IssueKey", mainId), "Main key"), "Key");
            Ok(Call(tenants, "ApplyCloudSchema", companyId), "cloud schema");
            var b2Id = (Guid)Ok(Call(tenants, "AddBranch", companyId, "Branch 2", "Calinan, Davao City"), "Branch 2");
            var b2Key = (string)Get(Ok(Call(tenants, "IssueKey", b2Id), "Branch 2 key"), "Key");
            var masterSync = New(appl, "NTA.APPLICATION.Provider.MasterSyncService", md);
            Ok(Call(masterSync, "PushToCloud"), "Master to cloud");

            var psi = new ProcessStartInfo("dotnet", $@"bin\Debug\net10.0\NTA.API.dll --urls {Api}")
            { WorkingDirectory = @"C:\Users\63960\source\repos\NTA.API", UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            psi.Environment["ConnectionStrings__MasterCloud"] = cfg["MasterCloud"];
            psi.Environment["ConnectionStrings__CloudBF"] = cfg["CloudBF"];
            psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
            api = Process.Start(psi)!;
            api.OutputDataReceived += (_, e) => { if (e.Data?.Contains("fail", StringComparison.OrdinalIgnoreCase) == true) Console.WriteLine("      API: " + e.Data); };
            api.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Console.WriteLine("      API ERR: " + e.Data); };
            api.BeginOutputReadLine();
            api.BeginErrorReadLine();
            using (var http = new HttpClient())
                WaitFor(() => { try { return http.GetAsync(Api).GetAwaiter().GetResult().IsSuccessStatusCode; } catch { return false; } }, "the API", 60);

            var cloud = New(appl, "NTA.APPLICATION.Cloud.CloudApi", Api, null);
            var protector = New(desk, "NTA_CRMS.Infrastructure.DpapiProtector");

            // Main: activated, prices set, a few months of demo records, first sync.
            var mainDb = New(infra, "NTA.INFRASTRUCTURE.data.CrmsDatabases", cs("NTA_T_BF_Main"));
            Call(mainDb, "Migrate");
            var mainLic = New(appl, "NTA.APPLICATION.Licensing.LicenceService", mainDb, cloud, protector);
            var mainLicence = Ok(Await(Call(mainLic, "ActivateAsync", mainKey, Pw, CancellationToken.None)), "Main activation");
            var mainAuth = New(appl, "NTA.APPLICATION.Services.AuthService", mainDb);
            var mainAdmin = Ok(Call(mainAuth, "Login", "admin@nta.local", Pw, mainLicence), "Main admin");
            var catalog = New(appl, "NTA.APPLICATION.Services.CatalogService", mainDb, mainAdmin);
            foreach (var row in ((System.Collections.IEnumerable)Call(catalog, "List", "Plans")).Cast<object>().ToList())
            {
                var item = Ok(Call(catalog, "Get", "Plans", (Guid)Get(row, "Id")), "plan");
                if (Get(item, "Amount") is null) Set(item, "Amount", (decimal?)1500m);
                Ok(Call(catalog, "Save", item), "plan price");
            }
            Ok(Static(appl, "NTA.APPLICATION.Seeding.DemoDataSeeder", "Seed", mainDb, mainLicence, 150), "Main demo data");
            var mainSync = New(appl, "NTA.APPLICATION.Sync.CloudSyncService", mainDb, cloud, mainLic);
            Console.WriteLine("      Main sync: " + Get(Await(Call(mainSync, "SyncAsync", CancellationToken.None)), "Message"));

            // Branch 2: activated and set up earlier (the workstation configured on the demo laptop).
            var b2Db = New(infra, "NTA.INFRASTRUCTURE.data.CrmsDatabases", cs("NTA_T_BF_B2"));
            Call(b2Db, "Migrate");
            var b2Lic = New(appl, "NTA.APPLICATION.Licensing.LicenceService", b2Db, cloud, protector);
            Ok(Await(Call(b2Lic, "ActivateAsync", b2Key, Pw, CancellationToken.None)), "Branch 2 activation");
            var b2Admin = New(appl, "NTA.APPLICATION.Licensing.BranchAdminModel");
            Set(b2Admin, "FullName", "Bea Santos");
            Set(b2Admin, "Email", "branch2.admin@example.com");
            Set(b2Admin, "Password", Pw);
            Set(b2Admin, "ConfirmPassword", Pw);
            Ok(Await(Call(New(appl, "NTA.APPLICATION.Licensing.BranchOnboardingService", b2Db, cloud, b2Lic), "CreateAdminAsync", b2Admin, CancellationToken.None)), "Branch 2 set-up");
            Await(Call(New(appl, "NTA.APPLICATION.Sync.CloudSyncService", b2Db, cloud, b2Lic), "SyncAsync", CancellationToken.None));
            Console.WriteLine("      Main sync: " + Get(Await(Call(mainSync, "SyncAsync", CancellationToken.None)), "Message"));

            // The desktop app's own objects, as Program.cs builds them.
            var profileType = desk.GetType("NTA_CRMS.Infrastructure.WorkstationProfile", true)!;
            var wsType = desk.GetType("NTA_CRMS.Infrastructure.Workstation", true)!;
            var mainProfile = Activator.CreateInstance(profileType, "Tenant C - Main", cs("NTA_T_BF_Main"))!;
            var b2Profile = Activator.CreateInstance(profileType, "Tenant C - Branch 2", cs("NTA_T_BF_B2"))!;
            var opened = new Dictionary<object, object>();
            object Open(object p) => opened.TryGetValue(p, out var w) && !((Task)Get(w, "Startup")).IsFaulted ? w : opened[p] = New(desk, wsType.FullName!, p, cloud, protector);
            object SignIn(object ws, string email, string password)
            {
                Await(Get(ws, "Startup"));
                var session = Ok(Call(Get(ws, "Auth"), "Login", email, password, Get(ws, "Licence")), "sign-in " + email);
                return New(desk, "NTA_CRMS.UI.AppServices", ws, session);
            }

            // ------------------------------------------------ 1. Main asks for a branch
            Console.WriteLine("  1. Main asks the provider for a branch");
            var mainWs = Open(mainProfile);
            using (var main = OpenMain(desk, SignIn(mainWs, "admin@nta.local", Pw)))
            {
                var tab = ShowTab(main, "Branch Management");
                Shoot(main, "main-branch-management");
                Expect("BranchRequestForm", f =>
                {
                    Type(f, "txtName", "Toril");
                    Type(f, "txtContact", "0917 555 0142");
                    Type(f, "txtAddress", "2F Agton Building, McArthur Highway, Toril, Davao City");
                    Type(f, "txtReason", "About 30 students in Toril are waiting to enrol; the second-floor gym is leased from January.");
                    Shoot(f, "request-form-filled");
                    PictureNextMessage("request-sent-message");
                    Click(f, "btnSend");
                });
                Click(tab, "btnMain");
                WaitFor(() => Expected.Count == 0, "the request window");
                Lab2Probe.WaitLoaded(tab);
                Shoot(main, "main-request-pending");
            }

            // ------------------------------------------------ 2. The provider approves it
            Console.WriteLine("  2. Provider Console: the request is approved and the key issued");
            string key = null;
            using (var console = OffScreen((Form)New(prov, "NTA.PROVIDER.ProviderMainForm", md, psession), 1280, 760))
            {
                console.Show();
                Lab1Probe.Pump(1500);
                var tabs = (TabControl)Get(console, "tabMain");
                tabs.SelectedTab = (TabPage)Get(console, "pageRequests");
                var view = ((TabPage)Get(console, "pageRequests")).Controls[0];
                var grid = (DataGridView)Get(view, "grid");
                WaitFor(() => grid.Rows.Count > 0, "the requests list");
                Lab1Probe.Pump(500);
                grid.CurrentCell = grid.Rows.Cast<DataGridViewRow>().First(r => Get<string>(r.DataBoundItem, "BranchName") == "Toril").Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                Shoot(console, "provider-request-received");
                Expect("NoteForm", f =>
                {
                    Type(f, "txtNote", "Welcome, Toril! The branch key follows by Messenger.");
                    Shoot(f, "provider-approve-confirm");
                    Click(f, "btnOk");
                });
                Expect("KeyIssuedForm", f =>
                {
                    key = ((TextBox)Get(f, "txtKey")).Text;
                    Shoot(f, "provider-key-issued");
                    f.Close();
                });
                Click(view, "btnApprove");
                WaitFor(() => key is not null, "the key", 120);
                Lab1Probe.Pump(1500);
                ((CheckBox)Get(view, "chkPendingOnly")).Checked = false;   // decided requests too
                WaitFor(() => grid.Rows.Count > 0 && grid.Rows.Cast<DataGridViewRow>().Any(r => Get<string>(r.DataBoundItem, "StatusCode") == "Approved"), "Approved in the list");
                Lab1Probe.Pump(500);
                Shoot(console, "provider-request-approved");
            }

            using (var main = OpenMain(desk, SignIn(mainWs, "admin@nta.local", Pw)))
            {
                var tab = ShowTab(main, "Branch Management");
                Click(tab, "btnThird");
                Lab2Probe.WaitLoaded(tab);
                Shoot(main, "main-branches-toril-listed");
                Static(desk, "NTA_CRMS.UI.Pills", "Select", Get(tab, "flpView"), "requests", true);
                Lab2Probe.WaitLoaded(tab);
                Shoot(main, "main-request-approved");
            }

            // ------------------------------------------------ 3. The sign-in screen finds the new branch; its key is pasted
            Console.WriteLine("  3. Sign-in: the new branch appears; key pasted; set-up");
            var configuredType = appl.GetType("NTA.APPLICATION.Licensing.ConfiguredWorkstation", true)!;
            var configured = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(configuredType))!;
            configured.Add(Activator.CreateInstance(configuredType, "Tenant C - Main", cs("NTA_T_BF_Main")));
            configured.Add(Activator.CreateInstance(configuredType, "Tenant C - Branch 2", cs("NTA_T_BF_B2")));
            var branchList = New(appl, "NTA.APPLICATION.Licensing.BranchWorkstations", listFile, cloud, protector);
            var listType = typeof(List<>).MakeGenericType(profileType);
            object Profiles(System.Collections.IEnumerable added)
            {
                var list = (System.Collections.IList)Activator.CreateInstance(listType)!;
                list.Add(mainProfile);
                list.Add(b2Profile);
                foreach (var a in added)
                {
                    var p = Activator.CreateInstance(profileType, Get(a, "Name"), Get(a, "ConnectionString"))!;
                    Set(p, "BranchId", (Guid?)Get(a, "BranchId"));
                    Set(p, "BranchName", Get(a, "BranchName"));
                    list.Add(p);
                }
                return list;
            }
            var updateType = desk.GetType("NTA_CRMS.BranchListUpdate", true)!;
            Func<CancellationToken, Task<object>> find = async ct =>
            {
                var task = (Task)Call(branchList, "FindAsync", configured, ct);
                await task;
                var scan = task.GetType().GetProperty("Result")!.GetValue(task)!;
                return Activator.CreateInstance(updateType, Profiles((System.Collections.IEnumerable)Get(scan, "All")), Get(scan, "Added"))!;
            };
            var findBranches = typeof(BranchFlowShots).GetMethod(nameof(Typed), Any)!.MakeGenericMethod(updateType).Invoke(null, [find]);
            var openDelegate = Probe.Typed(profileType, wsType, Open);

            object toril = null;
            object torilSession = null;
            using (var login = OffScreen((Form)New(desk, "NTA_CRMS.LoginForm", Profiles(Array.Empty<object>()), openDelegate, "Tenant C - Main", findBranches), 0, 0))
            {
                login.Show();
                var hint = (Label)Get(login, "lblHint");
                var combo = (ComboBox)Get(login, "cboWorkstation");
                WaitFor(() => hint.Text.StartsWith("New branch"), "the sign-in screen to find the new branch", 60);
                Shoot(login, "login-new-branch-found");

                var torilProfile = combo.Items.Cast<object>().Single(p => Get<string>(p, "Name") == "Tenant C - Toril");
                combo.SelectedItem = torilProfile;
                var club = (Label)Get(login, "lblClub");
                WaitFor(() => club.Text.Contains("new branch"), "the Set up state", 60);
                Shoot(login, "login-toril-set-up");
                toril = Open(torilProfile);
                var torilDb = new SqlConnectionStringBuilder(Get<string>(torilProfile, "ConnectionString")).InitialCatalog;
                Console.WriteLine($"      Toril's database before the key: {(Exists(cs, torilDb) ? "EXISTS (wrong)" : "not created yet")}");

                Expect("ActivationForm", f =>
                {
                    Shoot(f, "activate-empty");
                    Type(f, "txtKey", key!);
                    Shoot(f, "activate-key-pasted");
                    var status = (Label)Get(f, "lblStatus");
                    var shot = new HashSet<string>();
                    var steps = new System.Windows.Forms.Timer { Interval = 100 };
                    steps.Tick += (_, _) =>
                    {
                        if (f.IsDisposed) { steps.Stop(); return; }
                        if (status.Text.StartsWith("Creating the branch database") && shot.Add(status.Text)) Shoot(f, "activate-creating-database");
                    };
                    steps.Start();
                    PictureNextMessage("activated-message");
                    Click(f, "btnActivate");
                });
                Expect("OnboardingForm", f =>
                {
                    Shoot(f, "onboarding-1-from-main");
                    Click(f, "btnNext");
                    Lab1Probe.Pump(300);
                    Type(f, "txtName", "Rina Dela Cruz");
                    Type(f, "txtEmail", AdminEmail);
                    Type(f, "txtPassword", AdminPw);
                    Type(f, "txtConfirm", AdminPw);
                    Shoot(f, "onboarding-2-admin-account");
                    PictureNextMessage("branch-set-up-message");
                    Click(f, "btnNext");
                });
                Click(login, "btnActivate");
                var email = (TextBox)Get(login, "txtEmail");
                var signIn = (Button)Get(login, "btnSignIn");
                WaitFor(() => Expected.Count == 0 && email.Text == AdminEmail && signIn.Enabled, "back to the sign-in with the new Admin", 240);
                Console.WriteLine($"      Toril's database after the key: {(Exists(cs, torilDb) ? torilDb : "MISSING (wrong)")}");
                Lab1Probe.Pump(500);
                Shoot(login, "login-after-set-up");
                Type(login, "txtPassword", AdminPw);
                Shoot(login, "login-signing-in-toril");
                signIn.PerformClick();
                WaitFor(() => Get(login, "Session") is not null, "the sign-in", 60);
                torilSession = Get(login, "Session");
            }

            // ------------------------------------------------ 4. Signed in at the new branch
            Console.WriteLine("  4. The new branch: no records, the club's set-up from Main");
            using (var main = OpenMain(desk, New(desk, "NTA_CRMS.UI.AppServices", toril!, torilSession!)))
            {
                Shoot(main, "toril-dashboard");
                ShowTab(main, "Athlete Records");
                Shoot(main, "toril-athlete-records-empty");
                ShowTab(main, "Payments");
                Shoot(main, "toril-payments-empty");
                // The club's catalogs are Main's (no Catalog tab at a branch); they show where they are used: enrolling.
                var registration = ShowTab(main, "Registration");
                Shoot(main, "toril-registration-empty");
                Expect("AthleteEditForm", f =>
                {
                    f.GetType().GetMethod("ShowStep", Any)!.Invoke(f, [2]);   // the membership page (step 1 is the athlete)
                    Lab1Probe.Pump(300);
                    var plans = (ComboBox)Get(f, "cboPlan");
                    Console.WriteLine("      plans offered at Toril: " + string.Join(" | ", plans.Items.Cast<object>().Select(plans.GetItemText)));
                    if (plans.Items.Count > 1) plans.SelectedIndex = 1;
                    Lab1Probe.Pump(500);
                    Shoot(f, "toril-enroll-plans-from-main");
                    f.GetType().GetField("_dirty", Any)!.SetValue(f, false);   // nothing typed by a person: close without "Cancel enrollment?"
                    f.Close();
                });
                Click(registration, "btnRegister");
                WaitFor(() => Expected.Count == 0, "the enrolment window");
                var businessTabs = ((System.Collections.IDictionary)Get(main, "_views")).Values.Cast<object>()
                    .SelectMany(v => ((TabControl)Get(v, "tabModule")).TabPages.Cast<TabPage>().Select(p => p.Text));
                Console.WriteLine("      tabs at Toril: " + string.Join(" | ", businessTabs));
            }
            using (var db = Call(Get(toril!, "Databases"), "Branch") as IDisposable)
            {
                int Count(string set) => ((IQueryable<object>)Get(db!, set)).Count();
                Console.WriteLine($"      Toril has: {Count("Athletes")} athletes, {Count("Payments")} payments, {Count("Leads")} leads; " +
                                  $"{Count("MembershipPlans")} plans, {Count("BeltRanks")} belts, {Count("ChargeFees")} fees from Main");
            }

            // ------------------------------------------------ 5. Main takes the new Admin in; its reports list Toril
            Console.WriteLine("  5. Main after Sync: People and Reports");
            Console.WriteLine("      Toril sync: " + Get(Await(Call(Get(toril!, "Sync"), "SyncAsync", CancellationToken.None)), "Message"));
            Console.WriteLine("      Main sync: " + Get(Await(Call(Get(mainWs, "Sync"), "SyncAsync", CancellationToken.None)), "Message"));
            using (var main = OpenMain(desk, SignIn(mainWs, "admin@nta.local", Pw)))
            {
                ShowTab(main, "People");
                Shoot(main, "main-people-new-admin");
                var management = ShowTab(main, "Branch Management");
                Lab2Probe.WaitLoaded(management);
                Shoot(main, "main-branch-management-after");
                var reports = ShowTab(main, "Reports");
                var branches = (ComboBox)Get(reports, "cboBranches");
                Console.WriteLine("      Reports branch filter: " + string.Join(" | ", branches.Items.Cast<object>().Select(i => branches.GetItemText(i))));
                Shoot(main, "main-reports-all-branches");
                var torilItem = branches.Items.Cast<object>().FirstOrDefault(i => branches.GetItemText(i).Contains("Toril"));
                if (torilItem is not null)
                {
                    branches.SelectedItem = torilItem;
                    Lab2Probe.WaitLoaded(reports);
                    Shoot(main, "main-reports-toril");
                }
                ShowTab(main, "Branch Consolidation");
                Shoot(main, "main-branch-consolidation");
            }
            // Message boxes are pictured by another thread: number everything again in the order it was taken.
            var taken = Directory.GetFiles(folder, "*.png").OrderBy(File.GetLastWriteTimeUtc).ToList();
            for (var i = 0; i < taken.Count; i++)
                File.Move(taken[i], Path.Combine(folder, "tmp-" + Path.GetFileName(taken[i])));
            for (var i = 0; i < taken.Count; i++)
                File.Move(Path.Combine(folder, "tmp-" + Path.GetFileName(taken[i])), Path.Combine(folder, $"{i + 1:00}-{Path.GetFileName(taken[i])[3..]}"));
            return $"{taken.Count} pictures in {folder}";
        }
        finally
        {
            Expected.Clear();
            if (api is { HasExited: false }) { api.Kill(true); api.WaitForExit(10000); }
            SqlConnection.ClearAllPools();
            try { Drop(cs); } catch (Exception ex) { Console.WriteLine("      (clean-up: " + ex.GetBaseException().Message + ")"); }
            if (File.Exists(listFile)) File.Delete(listFile);
        }
    }

    /// <summary>A Func&lt;CancellationToken, Task&lt;T&gt;&gt; of the app's own result type around a plain one.</summary>
    static Func<CancellationToken, Task<T>> Typed<T>(Func<CancellationToken, Task<object>> f) => async ct => (T)await f(ct);

    static bool Exists(Func<string, string> cs, string db)
    {
        using var c = new SqlConnection(cs("master"));
        c.Open();
        using var cmd = new SqlCommand("SELECT DB_ID(@n)", c);
        cmd.Parameters.AddWithValue("@n", db);
        return cmd.ExecuteScalar() is not (null or DBNull);
    }

    static void Drop(Func<string, string> cs)
    {
        using var c = new SqlConnection(cs("master"));
        c.Open();
        var all = new List<string>();
        using (var r = new SqlCommand("SELECT name FROM sys.databases WHERE name LIKE 'NTA[_]T[_]BF[_]%'", c).ExecuteReader())
            while (r.Read()) all.Add(r.GetString(0));
        foreach (var d in all)
            new SqlCommand($"ALTER DATABASE [{d}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{d}]", c).ExecuteNonQuery();
    }
}
