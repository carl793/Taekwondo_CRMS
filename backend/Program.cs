using NTA.APPLICATION.Cloud;
using NTA_CRMS.Infrastructure;
using NTA_CRMS.UI;

namespace NTA_CRMS;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.GetBaseException().Message, "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);

        var profiles = AppConfig.Workstations;
        if (profiles.Count == 0)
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
        // so switching back and forth on the demo laptop doesn't redo start-up.
        var workstations = new Dictionary<string, Workstation>();
        Workstation Open(WorkstationProfile p) =>
            workstations.TryGetValue(p.Name, out var w) ? w : workstations[p.Name] = new Workstation(p, cloud, protector);

        string? lastProfile = null;
        while (true)
        {
            using var login = new LoginForm(profiles, Open, lastProfile);
            if (login.ShowDialog() != DialogResult.OK || login.Session is null || login.Workstation is null) return;
            lastProfile = login.Workstation.Profile.Name;

            using var main = new MainForm(new AppServices(login.Workstation, login.Session), login.LicenceNotice);
            Application.Run(main);
            if (!main.LogoutRequested) return;
        }
    }

    internal static void ShowStartupError(Exception ex) =>
        MessageBox.Show(
            "Could not open this workstation's branch database.\n\n" + ex.GetBaseException().Message +
            "\n\nCheck that the SQL Server instance is running and the workstation's connection string " +
            "(Workstations section, User Secrets id nta-crms-dev) is correct.",
            "NTA Athlete CRMS", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
