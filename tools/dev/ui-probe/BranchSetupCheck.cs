using System.Reflection;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

/// <summary>
/// HANDOVER 9.37, on screen: a workstation added for a newly approved branch (demo laptop). Its database is NOT created
/// when it is picked; the sign-in screen offers "Set up" (Sign in off); the activation window speaks of that branch;
/// the set-up window shows what arrived from Main, then the Admin account, and both pages fit (pictures
/// login-new-branch, dlg-activate-new-branch, dlg-onboarding-1, dlg-onboarding-2).
/// </summary>
static class BranchSetupCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static object New(Assembly a, string type, params object?[] args) =>
        a.GetType(type, true)!.GetConstructors(Any).First(c => c.GetParameters().Length == args.Length).Invoke(args);
    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Any)!.GetValue(o)!;

    public static string Run(Assembly desk, Assembly appl, Type profileType, string connectionString, object cloud, object protector)
    {
        Drop(connectionString);
        var profile = Activator.CreateInstance(profileType, "Tenant C - Toril", connectionString)!;
        profileType.GetProperty("BranchId")!.SetValue(profile, Guid.NewGuid());
        profileType.GetProperty("BranchName")!.SetValue(profile, "Toril");
        var ws = New(desk, "NTA_CRMS.Infrastructure.Workstation", profile, cloud, protector);
        ((Task)ws.GetType().GetProperty("Startup")!.GetValue(ws)!).Wait();
        if (!(bool)ws.GetType().GetProperty("Pending")!.GetValue(ws)!) throw new Exception("an added branch whose database doesn't exist isn't Pending");
        if (Exists(connectionString)) throw new Exception("picking the new branch created its database before the key");
        var report = new List<string> { "picked: database not created (Pending)" };

        var listType = typeof(List<>).MakeGenericType(profileType);
        var one = (System.Collections.IList)Activator.CreateInstance(listType)!;
        one.Add(profile);
        var open = Probe.Typed(profileType, ws.GetType(), _ => ws);
        using var owner = new Form { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Location = new System.Drawing.Point(-6000, -6000), Size = new System.Drawing.Size(800, 600) };
        owner.Show();
        using (var login = (Form)New(desk, "NTA_CRMS.LoginForm", one, open, null))
        {
            login.StartPosition = FormStartPosition.Manual;
            login.Location = new System.Drawing.Point(-6000, -6000);
            Lab2Probe.Modal(() => login.ShowDialog(owner), "login-new-branch", f =>
            {
                var club = Field<Label>(f, "lblClub");
                var waited = System.Diagnostics.Stopwatch.StartNew();
                while (club.Text.StartsWith("Opening") && waited.ElapsedMilliseconds < 20000) Lab1Probe.Pump(200);
                var setUp = Field<Button>(f, "btnActivate");
                if (!setUp.Visible || setUp.Text != "Set up") throw new Exception($"no Set up button ({setUp.Visible}, \"{setUp.Text}\")");
                if (Field<Button>(f, "btnSignIn").Enabled) throw new Exception("Sign in is on before the branch is set up");
                if (!club.Text.Contains("Toril is a new branch")) throw new Exception("club line: " + club.Text);
                report.Add("sign-in: \"" + club.Text + "\" + Set up");
            });
        }

        using (var activation = (Form)New(desk, "NTA_CRMS.Dialogs.ActivationForm", ws))
        {
            var title = Lab2Probe.Modal(() => activation.ShowDialog(owner), "dlg-activate-new-branch", f =>
            {
                if (!Field<Label>(f, "lblIntro").Text.Contains("issued for Toril")) throw new Exception("the activation text doesn't name the branch");
            });
            report.Add("activation: " + title);
        }

        var itemType = appl.GetType("NTA.APPLICATION.Licensing.ReceivedItem", true)!;
        var items = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;
        foreach (var (what, n) in new[] { ("Membership plans", 4), ("Fees", 3), ("Promos and discounts", 5), ("Belt ranks", 10), ("Age categories", 5),
                                          ("Weight categories", 8), ("Inquiry reasons", 5), ("Email templates", 15), ("Risk rules", 20), ("Branches of the club", 3) })
            items.Add(Activator.CreateInstance(itemType, what, n));
        var builtIn = new List<string> { "Payment methods: Cash, Other", "Disciplines: Sparring, Poomsae (or both)" };
        var summary = New(appl, "NTA.APPLICATION.Licensing.OnboardingSummary", "Katma Taekwondo Club", "Toril", items, builtIn, 0);
        using (var setup = (Form)New(desk, "NTA_CRMS.Dialogs.OnboardingForm", ws, summary))
        {
            Lab2Probe.Modal(() => setup.ShowDialog(owner), "dlg-onboarding-2", f =>
            {
                if (!Field<Panel>(f, "pnlReceived").Visible) throw new Exception("the set-up doesn't open on what arrived from Main");
                FitCheck.Report(f, "dlg-onboarding-1");
                Lab2Probe.Shoot(f, "dlg-onboarding-1");
                Field<TextBox>(f, "txtName").Text = "";   // Next on page 1 needs nothing typed
                Field<Button>(f, "btnNext").PerformClick();
                Lab1Probe.Pump(150);
                if (!Field<Panel>(f, "pnlAdmin").Visible || Field<Button>(f, "btnNext").Text != "Create account") throw new Exception("Next didn't go to the Admin account");
                Field<Button>(f, "btnNext").PerformClick();   // nothing typed: refused in the window, nothing sent
                Lab1Probe.Pump(150);
                var status = Field<Label>(f, "lblStatus").Text;
                if (!status.Contains("Full name is required")) throw new Exception("empty account not refused in the window: " + status);
                report.Add("set-up: step 1 lists Main's catalogs, step 2 refuses an empty account (\"" + status.Split('\n')[0].Trim() + "\")");
            });
        }
        if (Exists(connectionString)) throw new Exception("the database was created without a key");
        return string.Join("; ", report);
    }

    static bool Exists(string cs)
    {
        var b = new SqlConnectionStringBuilder(cs);
        var name = b.InitialCatalog;
        b.InitialCatalog = "master";
        using var c = new SqlConnection(b.ConnectionString);
        c.Open();
        using var cmd = new SqlCommand("SELECT DB_ID(@n)", c);
        cmd.Parameters.AddWithValue("@n", name);
        return cmd.ExecuteScalar() is not (null or DBNull);
    }

    static void Drop(string cs)
    {
        if (!Exists(cs)) return;
        var b = new SqlConnectionStringBuilder(cs);
        var name = b.InitialCatalog;
        b.InitialCatalog = "master";
        using var c = new SqlConnection(b.ConnectionString);
        c.Open();
        new SqlCommand($"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]", c).ExecuteNonQuery();
    }
}
