using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Licensing;
using NTA.INFRASTRUCTURE.data;
using NTA_CRMS.Infrastructure;
using NTA_CRMS.UI;

// Every Windows function this app calls (user32, gdi32, dwmapi, uxtheme) is loaded from System32 only,
// never from the app's folder or the current directory (DLL planting).
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]

namespace NTA_CRMS;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            // Text longer than its field holds: the person fixes it in the same window (nothing was saved, nothing to log).
            if (e.Exception.GetBaseException() is FieldTooLongException tooLong)
            {
                MessageBox.Show(tooLong.Message, "NTA Athlete CRMS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var saved = ErrorLog.Write(e.Exception);
            MessageBox.Show(Describe(e.Exception) + (saved is null ? "" : $"\n\nThe details were saved in {saved}."),
                "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) ErrorLog.Write(ex); };
        // Background work nobody waited for (warm-up, counts): its errors are written down instead of being lost.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            ErrorLog.Write(e.Exception);
            e.SetObserved();
        };

        var configured = AppConfig.Workstations;
        if (configured.Count == 0)
        {
            MessageBox.Show(
                "No workstation is configured on this PC.\n\nAdd at least one branch database under " +
                "Workstations:0:Name and Workstations:0:ConnectionString (appsettings.Local.json, or " +
                "User Secrets id nta-crms-dev on the development PC), then start the app again.",
                "NTA Athlete CRMS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var cloud = new CloudApi(AppConfig.ApiBaseUrl);
        var protector = new DpapiProtector();
        // One Workstation per profile, created on first selection and kept for the whole run,
        // so switching back and forth on the demo laptop doesn't redo start-up. One whose start-up failed
        // (SQL Server stopped, or too slow to answer) starts afresh when picked again or on Try again,
        // so it never needs an app restart. Keyed by the whole profile: a branch removed and approved again
        // under the same name is a different workstation.
        var workstations = new Dictionary<WorkstationProfile, Workstation>();
        Workstation Open(WorkstationProfile p) =>
            workstations.TryGetValue(p, out var w) && !w.Startup.IsFaulted ? w : workstations[p] = new Workstation(p, cloud, protector);

        // Lab 3, demo laptop: every branch the provider approves gets a workstation in the list (BranchWorkstations).
        var asConfigured = configured.Select(p => new ConfiguredWorkstation(p.Name, p.ConnectionString)).ToList();
        var branchList = AppConfig.AddApprovedBranches(configured.Count)
            ? new BranchWorkstations(BranchWorkstations.DefaultFilePath, cloud, protector)
            : null;
        List<WorkstationProfile> With(IEnumerable<AddedWorkstation> added) =>
            configured.Concat(added.Select(a => new WorkstationProfile(a.Name, a.ConnectionString) { BranchId = a.BranchId, BranchName = a.BranchName })).ToList();
        Func<CancellationToken, Task<BranchListUpdate>>? findBranches = branchList is null
            ? null
            : async ct =>
            {
                var scan = await branchList.FindAsync(asConfigured, ct);
                return new BranchListUpdate(With(scan.All), scan.Added);
            };

        string? lastProfile = null;
        while (true)
        {
            var profiles = With(branchList?.Saved(asConfigured) ?? []);
            using var login = new LoginForm(profiles, Open, lastProfile, findBranches);
            if (login.ShowDialog() != DialogResult.OK || login.Session is null || login.Workstation is null) return;
            lastProfile = login.Workstation.Profile.Name;

            using var main = new MainForm(new AppServices(login.Workstation, login.Session), login.LicenceNotice);
            Application.Run(main);
            if (!main.LogoutRequested) return;
        }
    }

    /// <summary>
    /// The message for an unexpected error. WinForms hands over only the innermost error of background work,
    /// so a SQL timeout arrives as "The wait operation timed out" (Win32 error 258); that one gets a plain
    /// explanation. On the 8 GB development PC it meant SQL Server was short of memory (2026-11-30).
    /// </summary>
    internal static string Describe(Exception ex) =>
        ex.GetBaseException() is System.ComponentModel.Win32Exception { NativeErrorCode: 258 }
            ? "The database did not answer in time (the wait operation timed out).\n\n" +
              "SQL Server is slow when this PC is short of memory. Close programs you don't need, then try again."
            : ex.GetBaseException().Message;

    internal static void ShowStartupError(Exception ex) =>
        MessageBox.Show(
            "Could not open this workstation's branch database.\n\n" + ex.GetBaseException().Message +
            "\n\nCheck that the SQL Server instance is running and the workstation's connection string " +
            "(Workstations section, User Secrets id nta-crms-dev) is correct.",
            "NTA Athlete CRMS", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
