using System.Reflection;
using Microsoft.Data.SqlClient;

// Off-screen UI probe: constructs every new form/view against THROWAWAY databases (NTA_T_Ui*),
// drives the main window's navigation for each tier, and reports exceptions. Nothing is shown.
AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
{
    var name = new AssemblyName(e.Name).Name + ".dll";
    foreach (var dir in new[] { Probe.Desk, Probe.Prov })
        if (File.Exists(Path.Combine(dir, name))) return Assembly.LoadFrom(Path.Combine(dir, name));
    return null;
};
MessageBoxWatch.Start();
// Like the app (ApplicationConfiguration.Initialize): themed controls, GDI text. Without this the pictures
// show Windows' classic 3D borders and spin buttons the app never shows.
Application.EnableVisualStyles();
// An error in a click, a timer or a paint reaches here as in the app (which shows a message box): print it whole.
Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
Application.ThreadException += (_, e) => Console.WriteLine("  UNHANDLED (the app would show 'Unexpected error'): " + e.Exception);
Application.SetCompatibleTextRenderingDefault(false);
// The app's own host finds these through its .deps.json; this process has to load the x64 ones itself.
foreach (var native in new[] { "libSkiaSharp.dll", "libHarfBuzzSharp.dll" })
    System.Runtime.InteropServices.NativeLibrary.Load(Path.Combine(Probe.Desk, "runtimes", "win-x64", "native", native));
// Under a real message loop: without one, async loads resume on the wrong thread after a modal dialog.
var t = new Thread(() =>
{
    var start = new System.Windows.Forms.Timer { Interval = 10 };
    start.Tick += (_, _) =>
    {
        start.Stop();
        try { Probe.Run(); }
        catch (Exception ex)   // a step outside the checks failed: say so (it used to end silently)
        {
            Console.WriteLine($"PROBE STOPPED: {ex.GetBaseException().GetType().Name}: {ex.GetBaseException().Message}");
            Environment.ExitCode = 1;
        }
        finally { Application.ExitThread(); }
    };
    start.Start();
    Application.Run(new ApplicationContext());
});
t.SetApartmentState(ApartmentState.STA);
t.Start();
if (!t.Join(TimeSpan.FromMinutes(20))) { Console.WriteLine("TIMEOUT: the probe is blocked (a message box?)"); Environment.Exit(2); }

static class Probe
{
    // Build the apps here first (see docs/HANDOVER.md, "Testing"):
    //   dotnet build backend\NTA_CRMS.csproj -c Release -o tools\dev\ui-probe\out\desk
    //   dotnet build NTA.PROVIDER\NTA.PROVIDER.csproj -c Release -o tools\dev\ui-probe\out\provider
    public const string Desk = @"C:\Users\63960\source\repos\tools\dev\ui-probe\out\desk";
    public const string Prov = @"C:\Users\63960\source\repos\tools\dev\ui-probe\out\provider";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    // NTA_TEST_SERVER, e.g. (localdb)\MSSQLLocalDB, overrides the default instance.
    static readonly string Server = Environment.GetEnvironmentVariable("NTA_TEST_SERVER") is { Length: > 0 } s ? s : @".\NTA_MASTER";
    static string Cs(string db) => $@"Server={Server};Database={db};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=90";
    static int pass, fail;

    static void Check(string what, Action action)
    {
        try { action(); pass++; Console.WriteLine($"  [PASS] {what}"); }
        catch (Exception ex) { fail++; Console.WriteLine($"  [FAIL] {what}: {ex.GetBaseException().GetType().Name}: {ex.GetBaseException().Message}"); }
    }

    static object New(Assembly a, string type, params object?[] args) =>
        a.GetType(type, true)!.GetConstructors(Any).First(c => c.GetParameters().Length == args.Length).Invoke(args);

    public static void Run()
    {
        var desk = Assembly.LoadFrom(Path.Combine(Desk, "NTA_CRMS.dll"));
        // Display choices from a file of the probe's own (never the user's): NTA_UI_THEME=dark runs every screen at night.
        var prefs = Path.Combine(Path.GetTempPath(), "nta-ui-probe-preferences.json");
        var theme = Environment.GetEnvironmentVariable("NTA_UI_THEME") == "dark" ? "dark" : "light";
        File.WriteAllText(prefs, $"{{\"theme\": \"{theme}\"}}");
        desk.GetType("NTA_CRMS.UI.Theme.UiPreferences", true)!.GetProperty("FilePath", Any)!.SetValue(null, prefs);
        Console.WriteLine($"Theme: {theme}");
        var prov = Assembly.LoadFrom(Path.Combine(Prov, "NTA_Provider.dll"));
        var appl = Assembly.LoadFrom(Path.Combine(Desk, "NTA.APPLICATION.dll"));
        var infra = Assembly.LoadFrom(Path.Combine(Desk, "NTA.INFRASTRUCTURE.dll"));
        var domain = Assembly.LoadFrom(Path.Combine(Desk, "NTA.DOMAIN.dll"));
        // Never the PC's real camera (the photo and scan windows show a placeholder), and photos in a folder of the probe's own.
        desk.GetType("NTA_CRMS.UI.Camera.CameraView", true)!.GetProperty("Disabled", Any)!.SetValue(null, true);
        // Dialogs close without "Close without saving?" (the message-box watcher answers No, which would keep them open);
        // DeskCheck turns it on to check it.
        desk.GetType("NTA_CRMS.UI.UnsavedChanges", true)!.GetProperty("Disabled", Any)!.SetValue(null, true);
        var photoRoot = Path.Combine(Path.GetTempPath(), "nta-ui-probe-photos");
        appl.GetType("NTA.APPLICATION.Services.PhotoStore", true)!.GetProperty("Root", Any)!.SetValue(null, photoRoot);
        // NTA_UI_BRANCHFLOW=<folder>: documentation pictures of adding a branch, start to finish (BranchFlowShots), then stop.
        if (Environment.GetEnvironmentVariable("NTA_UI_BRANCHFLOW") is { Length: > 0 } flowFolder)
        {
            Check("Adding a branch, start to finish (documentation pictures)", () =>
                Console.WriteLine("      " + BranchFlowShots.Run(desk, prov, appl, infra, Cs, flowFolder)));
            Console.WriteLine($"{pass} passed, {fail} failed");
            return;
        }
        string[] dbs = ["NTA_T_UiMain", "NTA_T_UiMaster", "NTA_T_UiLab2", "NTA_T_UiToril"];
        // NTA_UI_ONLY=lab2: a quicker run for checking screens while working on them. It skips the
        // Provider Console and the Basic/Standard/Premium passes; every Lab 2 screen, dialog and picture still runs.
        var quick = Environment.GetEnvironmentVariable("NTA_UI_ONLY") == "lab2";
        if (quick) Console.WriteLine("QUICK RUN (NTA_UI_ONLY=lab2): Provider Console and the three tier passes are skipped.");
        // NTA_UI_KEEPDB=1: the Lab 2 database is kept between runs and seeded only once (a rerun takes minutes, not a
        // quarter of an hour; for checking screens while working on them). The other throwaway databases are made afresh.
        var keepLab2 = Environment.GetEnvironmentVariable("NTA_UI_KEEPDB") == "1";
        if (keepLab2) dbs = dbs.Where(d => d != "NTA_T_UiLab2").ToArray();
        Drop(dbs);
        try
        {
          if (!quick)
          {
            Console.WriteLine("Provider Console");
            var cfg = new Dictionary<string, string> { ["MasterLocal"] = Cs("NTA_T_UiMaster"), ["CloudTenantA"] = Cs("NTA_T_UiCloudUnused") };
            Func<string, string?> lookup = k => cfg.GetValueOrDefault(k);
            var md = New(appl, "NTA.APPLICATION.Provider.MasterDatabases", lookup);
            md.GetType().GetMethod("MigrateLocal")!.Invoke(md, null);
            appl.GetType("NTA.APPLICATION.Provider.MasterSeeder")!.GetMethod("Seed")!.Invoke(null, [md]);
            var auth = New(appl, "NTA.APPLICATION.Provider.ProviderAuthService", md);
            var created = auth.GetType().GetMethod("CreateFirstAdmin")!.Invoke(auth, ["owner@nta.dev", "Gym#Key2468", "Gym#Key2468"])!;
            var session = created.GetType().GetProperty("Value")!.GetValue(created)!;
            Check("ProviderLoginForm", () => ((Form)New(prov, "NTA.PROVIDER.ProviderLoginForm", auth, Task.FromResult("ok"))).Dispose());
            Form? main = null;
            Check("ProviderMainForm", () => main = (Form)New(prov, "NTA.PROVIDER.ProviderMainForm", md, session));
            var library = New(appl, "NTA.APPLICATION.Provider.LibraryService", md, session);
            var tenants = New(appl, "NTA.APPLICATION.Provider.TenantAdminService", md, session);
            Check("LibraryView.LoadData (tiles for Basic)", () =>
            {
                var view = (UserControl)New(prov, "NTA.PROVIDER.Views.LibraryView", library);
                view.GetType().GetMethod("LoadData")!.Invoke(view, [null]);
                var flow = (FlowLayoutPanel)view.GetType().GetField("flowTiles", Any)!.GetValue(view)!;
                // One tile per feature in the code catalog (Features.All).
                var expected = ((System.Collections.ICollection)domain.GetType("NTA.DOMAIN.Licensing.Features")!.GetField("All")!.GetValue(null)!).Count;
                var tiles = flow.Controls.OfType<Panel>().Count();
                if (tiles != expected) throw new Exception($"expected {expected} tiles, got {tiles}");
                var lst = (ListBox)view.GetType().GetField("lstTiers", Any)!.GetValue(view)!;
                Console.WriteLine("      tiers: " + string.Join(" | ", lst.Items.Cast<object>()));
                lst.SelectedIndex = 2;   // Premium
                var unlocked = flow.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<CheckBox>()).Count(c => c.Checked);
                if (unlocked != expected) throw new Exception($"Premium should unlock all {expected}, got {unlocked}");
                Console.WriteLine($"      {tiles} feature tiles; Premium unlocks all {unlocked}");
                view.Dispose();
            });
            Check("TenantsView.LoadData (empty)", () =>
            {
                var view = (UserControl)New(prov, "NTA.PROVIDER.Views.TenantsView", tenants, library);
                view.GetType().GetMethod("LoadData")!.Invoke(view, [null]);
                view.Dispose();
            });
            var tiers = library.GetType().GetMethod("Tiers")!.Invoke(library, null)!;
            Check("NewTenantForm", () => ((Form)New(prov, "NTA.PROVIDER.Dialogs.NewTenantForm", tenants, tiers, new[] { "CloudTenantA" })).Dispose());
            var detail = Activator.CreateInstance(appl.GetType("NTA.APPLICATION.Provider.TenantDetail")!)!;
            Check("SubscriptionForm", () => ((Form)New(prov, "NTA.PROVIDER.Dialogs.SubscriptionForm", tenants, detail, tiers)).Dispose());
            Check("AddBranchForm", () => ((Form)New(prov, "NTA.PROVIDER.Dialogs.AddBranchForm", tenants, detail)).Dispose());
            Check("ContactEmailForm (fits; a broken address is refused in the dialog)", () =>
            {
                using var owner = new Form { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Location = new System.Drawing.Point(-6000, -6000), Size = new System.Drawing.Size(800, 600) };
                owner.Show();
                using var dialog = (Form)New(prov, "NTA.PROVIDER.Dialogs.ContactEmailForm", tenants, detail);
                Lab2Probe.Modal(() => dialog.ShowDialog(owner), "dlg-provider-contact-email", f =>
                {
                    ((TextBox)f.GetType().GetField("txtEmail", Any)!.GetValue(f)!).Text = "not an address";
                    ((Button)f.GetType().GetField("btnSave", Any)!.GetValue(f)!).PerformClick();
                    var error = ((Label)f.GetType().GetField("lblError", Any)!.GetValue(f)!).Text;
                    if (!error.Contains("valid email")) throw new Exception("no error shown: " + error);
                });
            });
            var issued = New(appl, "NTA.APPLICATION.Provider.IssuedKey", "Club", "Main Branch", "nta_testkey1234");
            Check("KeyIssuedForm", () => ((Form)New(prov, "NTA.PROVIDER.Dialogs.KeyIssuedForm", issued)).Dispose());
            main?.Dispose();
          }

            Console.WriteLine("Club desktop app");
            var profileType = desk.GetType("NTA_CRMS.Infrastructure.WorkstationProfile")!;
            var profile = Activator.CreateInstance(profileType, "Tenant A - Main", Cs("NTA_T_UiMain"))!;
            var cloud = New(appl, "NTA.APPLICATION.Cloud.CloudApi", "http://localhost:5999", null);
            var protector = New(desk, "NTA_CRMS.Infrastructure.DpapiProtector");
            var ws = New(desk, "NTA_CRMS.Infrastructure.Workstation", profile, cloud, protector);
            ((Task)ws.GetType().GetProperty("Startup")!.GetValue(ws)!).Wait();
            Check("ActivationForm", () => ((Form)New(desk, "NTA_CRMS.Dialogs.ActivationForm", ws)).Dispose());
            var listType = typeof(List<>).MakeGenericType(profileType);
            var profiles = (System.Collections.IList)Activator.CreateInstance(listType)!;
            profiles.Add(profile);
            var openFunc = Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(profileType, ws.GetType()), ws, typeof(Probe).GetMethod(nameof(Same), Any)!.MakeGenericMethod(profileType, ws.GetType()));
            Check("LoginForm (single workstation, not activated)", () => ((Form)New(desk, "NTA_CRMS.LoginForm", profiles, openFunc, null)).Dispose());

            // Activate by hand (no API in this probe): licence row + identity + Main catalogs + dev users.
            var dbsObj = ws.GetType().GetProperty("Databases")!.GetValue(ws)!;
            Guid athleteId = Guid.Empty;
            foreach (var tier in quick ? Array.Empty<string>() : new[] { "Basic", "Standard", "Premium" })
            {
                ActivateByHand(appl, infra, domain, dbsObj, protector, tier);
                var licences = ws.GetType().GetProperty("Licences")!.GetValue(ws)!;
                var licence = licences.GetType().GetMethod("LoadLocal")!.Invoke(licences, null)!;
                var authSvc = ws.GetType().GetProperty("Auth")!.GetValue(ws)!;
                var login = authSvc.GetType().GetMethod("Login")!.Invoke(authSvc, ["admin@nta.local", "Probe#1234", licence])!;
                var userSession = login.GetType().GetProperty("Value")!.GetValue(login)
                                  ?? throw new Exception("login failed: " + login.GetType().GetProperty("ErrorText")!.GetValue(login));
                var services = New(desk, "NTA_CRMS.UI.AppServices", ws, userSession);
                Check($"MainForm [{tier}] + every module", () =>
                {
                    using var form = (Form)New(desk, "NTA_CRMS.MainForm", services, null);
                    var navigate = form.GetType().GetMethod("Navigate", Any)!;
                    var buttons = form.GetType().GetFields(Any).Where(f => f.Name.StartsWith("btnNav")).Select(f => (Button)f.GetValue(form)!).ToList();
                    var open = (List<Button>)form.GetType().GetField("_open", Any)!.GetValue(form)!;
                    var states = new List<string>();
                    foreach (var b in buttons)
                    {
                        states.Add($"{b.Name.Replace("btnNav", "")}={(open.Contains(b) ? "open" : b.Enabled ? "hidden" : "locked")}");
                        if (open.Contains(b)) navigate.Invoke(form, [b]);
                    }
                    var views = (System.Collections.IDictionary)form.GetType().GetField("_views", Any)!.GetValue(form)!;
                    var tabs = views.Values.Cast<Control>().Select(v => (TabControl)v.GetType().GetField("tabModule", Any)!.GetValue(v)!)
                        .SelectMany(tc => tc.TabPages.Cast<TabPage>().Select(p => p.Text)).ToList();
                    Console.WriteLine($"      nav: {string.Join(", ", states)}");
                    Console.WriteLine($"      tabs: {string.Join(" | ", tabs)}");
                    Console.WriteLine($"      loaded: {string.Join(" | ", Lab1Probe.ActivateAllTabs(form))}");
                    Console.WriteLine($"      {Lab1Probe.Revenue(form, 8)}");
                });
                if (tier == "Basic") Check("[Basic] Admin dashboard on screen (picture)", () => Console.WriteLine("      " + Lab2Probe.ShootMain(desk, services, "basic-admin-dashboard")));
                Check($"[{tier}] Desk Staff: Business Management hidden", () =>
                {
                    var deskLogin = authSvc.GetType().GetMethod("Login")!.Invoke(authSvc, ["desk@nta.local", "Probe#1234", licence])!;
                    var deskSession = deskLogin.GetType().GetProperty("Value")!.GetValue(deskLogin)!;
                    var deskServices = New(desk, "NTA_CRMS.UI.AppServices", ws, deskSession);
                    using var form = (Form)New(desk, "NTA_CRMS.MainForm", deskServices, null);
                    var open = (List<Button>)form.GetType().GetField("_open", Any)!.GetValue(form)!;
                    var biz = (Button)form.GetType().GetField("btnNavBusiness", Any)!.GetValue(form)!;
                    if (open.Contains(biz)) throw new Exception("Business Management is open for Desk Staff");
                    Console.WriteLine("      desk can open: " + string.Join(", ", open.Select(b => b.Name.Replace("btnNav", ""))));
                });
                if (athleteId == Guid.Empty) Check("register a probe athlete (service)", () => athleteId = Lab1Probe.RegisterAthlete(services));
                Check($"[{tier}] new dialogs", () => Console.WriteLine("      " + Lab1Probe.Dialogs(desk, services, athleteId, (Guid)userSession.GetType().GetProperty("UserId")!.GetValue(userSession)!, tier)));
            }

            // ---- Lab 2: every Standard screen and dialog, with demo data
            Console.WriteLine("Lab 2 screens (Standard, demo data)");
            var lab2Profile = Activator.CreateInstance(profileType, "Tenant B - Main", Cs("NTA_T_UiLab2"))!;
            var ws2 = New(desk, "NTA_CRMS.Infrastructure.Workstation", lab2Profile, cloud, protector);
            ((Task)ws2.GetType().GetProperty("Startup")!.GetValue(ws2)!).Wait();
            var dbs2 = ws2.GetType().GetProperty("Databases")!.GetValue(ws2)!;
            // NTA_UI_LAB2_TIER=Premium: the same pass with Premium, for pictures of the Lab 3 tabs (Branch Management, Consolidation).
            // NTA_UI_REEL (the product video) runs as a Premium club with a name of its own.
            var reel = Environment.GetEnvironmentVariable("NTA_UI_REEL");
            ActivateByHand(appl, infra, domain, dbs2, protector, reel is { Length: > 0 } ? "Premium" : Environment.GetEnvironmentVariable("NTA_UI_LAB2_TIER") is { Length: > 0 } t2 ? t2 : "Standard", "NTA_T_UiLab2",
                reel is { Length: > 0 } ? "Katma Taekwondo Club" : "Probe Club");
            var licences2 = ws2.GetType().GetProperty("Licences")!.GetValue(ws2)!;
            var licence2 = licences2.GetType().GetMethod("LoadLocal")!.Invoke(licences2, null)!;
            Check("demo data seeded (Standard)", () =>
            {
                if (keepLab2 && !(bool)appl.GetType("NTA.APPLICATION.Seeding.DemoDataSeeder")!.GetMethod("IsEmpty")!.Invoke(null, [dbs2])!)
                {
                    Console.WriteLine("      (kept from the last run: NTA_UI_KEEPDB=1)");
                    return;
                }
                var seeded = appl.GetType("NTA.APPLICATION.Seeding.DemoDataSeeder")!.GetMethod("Seed")!.Invoke(null, [dbs2, licence2, 200])!;
                if (!(bool)seeded.GetType().GetProperty("Succeeded")!.GetValue(seeded)!) throw new Exception((string)seeded.GetType().GetProperty("ErrorText")!.GetValue(seeded)!);
            });
            object SignIn(string who)
            {
                var auth2 = ws2.GetType().GetProperty("Auth")!.GetValue(ws2)!;
                var login2 = auth2.GetType().GetMethod("Login")!.Invoke(auth2, [who, "Probe#1234", licence2])!;
                return New(desk, "NTA_CRMS.UI.AppServices", ws2, login2.GetType().GetProperty("Value")!.GetValue(login2)!);
            }
            var admin2 = SignIn("admin@nta.local");
            if (reel is { Length: > 0 })
            {
                Check("product video footage (pictures)", () => Console.WriteLine("      " + ReelCheck.Run(desk, admin2, reel)));
                return;
            }
            if (Environment.GetEnvironmentVariable("NTA_UI_MOTION") is { Length: > 0 } motionFolder)
            {
                Check("animations on screen (pictures)", () => MotionCheck.Run(desk, admin2, motionFolder));
                return;
            }
            if (Environment.GetEnvironmentVariable("NTA_UI_SCROLL") is { Length: > 0 } scrollFolder)
            {
                Check("Reports page scrolled on screen (pictures)", () => ScrollCheck.Run(desk, admin2, scrollFolder));
                return;
            }
            if (Environment.GetEnvironmentVariable("NTA_UI_BENCH") is { Length: > 0 })
            {
                Check("benchmark (Standard Admin, demo data)", () => Bench.Run(desk, admin2));
                return;
            }
            Check("Standard Admin: every tab, then every Lab 2 dialog", () =>
                Console.WriteLine("      " + Lab2Probe.Screens(desk, admin2, form => Console.WriteLine("      dialogs: " + string.Join(" | ", Lab2Probe.Dialogs(desk, admin2, form))))));
            Check("Dark mode switched from the settings menu and back (every screen recoloured, choice saved)", () =>
                Console.WriteLine("      " + ThemeCheck.Run(desk, admin2)));
            Check("Desk safety and speed: unsaved changes, background reads for dialogs, keys, backup reminder on closing", () =>
                Console.WriteLine("      " + DeskCheck.Run(desk, admin2)));
            Check("Sign-in window with two workstations (fits; picker shown)", () =>
            {
                var two = (System.Collections.IList)Activator.CreateInstance(listType)!;
                two.Add(lab2Profile);
                two.Add(profile);
                // A fresh start-up reads the licence this probe wrote by hand (ws2 started before it existed).
                var signedOut = New(desk, "NTA_CRMS.Infrastructure.Workstation", lab2Profile, cloud, protector);
                ((Task)signedOut.GetType().GetProperty("Startup")!.GetValue(signedOut)!).Wait();
                var openTwo = Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(profileType, signedOut.GetType()), signedOut,
                    typeof(Probe).GetMethod(nameof(Same), Any)!.MakeGenericMethod(profileType, signedOut.GetType()));
                using var owner = new Form { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Location = new System.Drawing.Point(-6000, -6000), Size = new System.Drawing.Size(800, 600) };
                owner.Show();
                using var login = (Form)New(desk, "NTA_CRMS.LoginForm", two, openTwo, null);
                login.StartPosition = FormStartPosition.Manual;
                login.Location = new System.Drawing.Point(-6000, -6000);
                Lab2Probe.Modal(() => login.ShowDialog(owner), "login", f =>
                {
                    var club = (Label)f.GetType().GetField("lblClub", Any)!.GetValue(f)!;
                    var waited = System.Diagnostics.Stopwatch.StartNew();
                    while (club.Text.StartsWith("Opening") && waited.ElapsedMilliseconds < 20000) Lab1Probe.Pump(200);
                    var picker = (ComboBox)f.GetType().GetField("cboWorkstation", Any)!.GetValue(f)!;
                    if (!picker.Visible || picker.Items.Count != 2) throw new Exception("workstation picker not shown for two workstations");
                    if (!club.Text.Contains("Standard plan")) throw new Exception("club line: " + club.Text);
                });
            });
            Check("New branch (9.37): picked, its database waits for the key; Set up; the set-up window's two pages fit", () =>
                Console.WriteLine("      " + BranchSetupCheck.Run(desk, appl, profileType, Cs("NTA_T_UiToril"), cloud, protector)));
            Check("Sign-in: slow start says why; a failed database offers Try again, which opens it afresh", () =>
            {
                // 2026-11-30: SQL Server short of memory left the screen on "Opening the branch database..." with no way
                // forward but restarting the app. First open: an instance that doesn't exist; Try again: the real database.
                var slowStart = desk.GetType("NTA_CRMS.LoginForm")!.GetField("SlowStart", Any)!;
                var normal = slowStart.GetValue(null);
                slowStart.SetValue(null, TimeSpan.FromMilliseconds(1));   // the "still opening" line at once
                try
                {
                    var missing = Activator.CreateInstance(profileType, "Tenant B - Main",
                        @"Server=(localdb)\NTA_NoSuchInstance;Database=NTA_T_None;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=5")!;
                    var opened = 0;
                    var openFresh = Typed(profileType, ws2.GetType(), p =>
                        New(desk, "NTA_CRMS.Infrastructure.Workstation", ++opened == 1 ? missing : lab2Profile, cloud, protector));
                    var one = (System.Collections.IList)Activator.CreateInstance(listType)!;
                    one.Add(missing);
                    using var owner = new Form { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Location = new System.Drawing.Point(-6000, -6000), Size = new System.Drawing.Size(800, 600) };
                    owner.Show();
                    using var login = (Form)New(desk, "NTA_CRMS.LoginForm", one, openFresh, null);
                    login.StartPosition = FormStartPosition.Manual;
                    login.Location = new System.Drawing.Point(-6000, -6000);
                    Label L(string name) => (Label)login.GetType().GetField(name, Any)!.GetValue(login)!;
                    var (club, hint, error) = (L("lblClub"), L("lblHint"), L("lblError"));
                    var hints = new List<string>();
                    hint.TextChanged += (_, _) => hints.Add(hint.Text);
                    var sign = (Button)login.GetType().GetField("btnSignIn", Any)!.GetValue(login)!;
                    string failed = "";
                    // Each hint must show in full in its label (338 × 46 on the card).
                    void Fits(Label l, string text)
                    {
                        var need = TextRenderer.MeasureText(text, l.Font, new System.Drawing.Size(l.Width - l.Padding.Horizontal, int.MaxValue),
                            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
                        if (need > l.Height - l.Padding.Vertical) throw new Exception($"{l.Name} needs {need} px, has {l.Height}: {text}");
                        Console.WriteLine($"      fits: {need} of {l.Height} px: {text}");
                    }
                    Lab2Probe.Modal(() => login.ShowDialog(owner), "login-retry", _ =>
                    {
                        var waited = System.Diagnostics.Stopwatch.StartNew();
                        var shotSlow = false;
                        while (club.Text.StartsWith("Opening") && waited.ElapsedMilliseconds < 60000)
                        {
                            if (!shotSlow && hint.Text.StartsWith("Still opening")) { Lab2Probe.Shoot(login, "login-still-opening"); shotSlow = true; }
                            Lab1Probe.Pump(50);
                        }
                        var slowLine = hints.FirstOrDefault(h => h.StartsWith("Still opening"))
                            ?? throw new Exception("no 'Still opening' line while opening; hints: " + string.Join(" / ", hints));
                        Fits(hint, slowLine);
                        if (!shotSlow) Console.WriteLine("      (the open failed before the 'Still opening' line could be pictured)");
                        if (!club.Text.Contains("could not be opened")) throw new Exception("club line after the failed open: " + club.Text);
                        if (sign.Text != "Try again" || !sign.Enabled) throw new Exception($"after the failed open the button reads '{sign.Text}', enabled {sign.Enabled}");
                        if (!hint.Text.Contains("Try again")) throw new Exception("hint after the failed open: " + hint.Text);
                        Fits(hint, hint.Text);
                        Lab2Probe.Shoot(login, "login-try-again");
                        failed = error.Text;
                        sign.PerformClick();
                        if (opened != 2) throw new Exception($"Try again did not open the workstation afresh (opened {opened} times)");
                        waited.Restart();
                        while (club.Text.StartsWith("Opening") && waited.ElapsedMilliseconds < 60000) Lab1Probe.Pump(50);
                        if (!club.Text.Contains("Standard plan")) throw new Exception("club line after Try again: " + club.Text);
                        if (sign.Text != "Sign in" || !sign.Enabled) throw new Exception($"after Try again the button reads '{sign.Text}', enabled {sign.Enabled}");
                        if (hint.Text.StartsWith("Still opening") || hint.Text.Contains("Try again")) throw new Exception("stale hint after Try again: " + hint.Text);
                    });
                    Console.WriteLine($"      first open failed with: {failed.Replace("\r", " ").Replace("\n", " ")}");
                    Console.WriteLine("      Try again opened Tenant B; the button reads Sign in again");
                }
                finally { slowStart.SetValue(null, normal); }
            });
            Check("Standard Desk Staff dashboard on screen (picture)", () => Console.WriteLine("      " + Lab2Probe.ShootMain(desk, SignIn("desk@nta.local"), "standard-desk-dashboard")));
            Check("Standard Manager: Development tabs, no Reports or Business", () =>
            {
                using var form = (Form)New(desk, "NTA_CRMS.MainForm", SignIn("manager@nta.local"), null);
                var open = ((List<Button>)form.GetType().GetField("_open", Any)!.GetValue(form)!).Select(b => b.Name.Replace("btnNav", "")).ToList();
                if (!open.Contains("Development") || open.Contains("Reports") || open.Contains("Business")) throw new Exception(string.Join(", ", open));
                Console.WriteLine("      manager can open: " + string.Join(", ", open));
            });
            Check("Standard Desk Staff: Athlete Records only", () =>
            {
                using var form = (Form)New(desk, "NTA_CRMS.MainForm", SignIn("desk@nta.local"), null);
                var open = (List<Button>)form.GetType().GetField("_open", Any)!.GetValue(form)!;
                form.GetType().GetMethod("Navigate", Any)!.Invoke(form, [open.Single(b => b.Name == "btnNavDevelopment")]);
                var views = (System.Collections.IDictionary)form.GetType().GetField("_views", Any)!.GetValue(form)!;
                var dev = views[open.Single(b => b.Name == "btnNavDevelopment")]!;
                var tabs = ((TabControl)dev.GetType().GetField("tabModule", Any)!.GetValue(dev)!).TabPages.Cast<TabPage>().Select(p => p.Text).ToList();
                if (tabs.Count != 1 || open.Any(b => b.Name == "btnNavReports")) throw new Exception(string.Join(", ", tabs));
            });
        }
        finally
        {
            SqlConnection.ClearAllPools();
            Drop([.. dbs]);
            Console.WriteLine($"\nRESULT: {pass} passed, {fail} failed (throwaway databases dropped)");
        }
    }

    static TResult Same<T, TResult>(TResult target, T _) => target;

    /// <summary>A Func&lt;TProfile, TWorkstation&gt; of the app's own types (known only at run time) around a plain function.</summary>
    internal static Delegate Typed(Type argType, Type resultType, Func<object, object> f)
    {
        var p = System.Linq.Expressions.Expression.Parameter(argType);
        var call = System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(f), System.Linq.Expressions.Expression.Convert(p, typeof(object)));
        return System.Linq.Expressions.Expression.Lambda(typeof(Func<,>).MakeGenericType(argType, resultType),
            System.Linq.Expressions.Expression.Convert(call, resultType), p).Compile();
    }

    static void ActivateByHand(Assembly appl, Assembly infra, Assembly domain, object databases, object protector, string tier, string dbName = "NTA_T_UiMain", string club = "Probe Club")
    {
        var features = domain.GetType("NTA.DOMAIN.Licensing.Features")!;
        var codesFor = features.GetMethod("DefaultCodesFor")!;
        var join = domain.GetType("NTA.DOMAIN.Entities.Branch.BranchLicense")!.GetMethod("Join")!;
        string Codes(string t) => (string)join.Invoke(null, [codesFor.Invoke(null, [t])])!;
        using var conn = new SqlConnection(Cs(dbName));
        conn.Open();
        new SqlCommand("DELETE FROM BranchLicenses", conn).ExecuteNonQuery();
        var branchId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var key = (string)protector.GetType().GetMethod("Protect")!.Invoke(protector, ["nta_probe"])!;
        var cmd = new SqlCommand(@"INSERT INTO BranchLicenses (BranchLicenseId, CompanyId, CompanyCode, CompanyName, BranchId, BranchName, IsMainBranch, Tier,
            SubscriptionEndDate, IsSuspended, GrantedFeatures, BasicFeatures, MaxBranches, ProtectedSyncKey, ActivatedAt, RefreshedAt, CreatedAt, UpdatedAt)
            VALUES (NEWID(), NEWID(), 'TENANT-A', @club, @b, 'Main Branch', 1, @tier, NULL, 0, @g, @basic, NULL, @k, SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME())", conn);
        cmd.Parameters.AddWithValue("@b", branchId);
        cmd.Parameters.AddWithValue("@tier", tier);
        cmd.Parameters.AddWithValue("@club", club);
        cmd.Parameters.AddWithValue("@g", Codes(tier));
        cmd.Parameters.AddWithValue("@basic", Codes("Basic"));
        cmd.Parameters.AddWithValue("@k", key);
        cmd.ExecuteNonQuery();
        var identity = Activator.CreateInstance(infra.GetType("NTA.INFRASTRUCTURE.data.BranchIdentity")!, branchId, true)!;
        databases.GetType().GetMethod("UseIdentity")!.Invoke(databases, [identity]);
        appl.GetType("NTA.APPLICATION.Seeding.ClubCatalogSeeder")!.GetMethod("Seed")!.Invoke(null, [databases, "Main Branch", "Probe#1234"]);
    }

    static void Drop(string[] dbs)
    {
        using var c = new SqlConnection(Cs("master"));
        c.Open();
        foreach (var d in dbs)
            new SqlCommand($"IF DB_ID('{d}') IS NOT NULL BEGIN ALTER DATABASE [{d}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{d}]; END", c).ExecuteNonQuery();
    }
}
