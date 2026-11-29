using Microsoft.Extensions.Configuration;
using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER;

/// <summary>
/// Provider Console — the software owner's control plane (Master): tenants, plans, branches,
/// branch keys, and which features each tier unlocks. It works on the LOCAL Master and pushes to
/// the cloud Master (read by NTA.API) with "Sync Master to cloud". It never opens a club's records.
/// </summary>
internal static class Program
{
    /// <summary>Developer configuration (User Secrets id nta-crms-dev): MasterLocal, MasterCloud, Cloud* tenant databases.</summary>
    internal static IConfiguration Configuration { get; } = new ConfigurationBuilder()
        .AddUserSecrets("nta-crms-dev")
        .AddEnvironmentVariables()
        .Build();

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.GetBaseException().Message, "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);

        var databases = new MasterDatabases(name => Configuration.GetConnectionString(name));
        // The login window opens immediately; the local Master is created / migrated and the
        // Library seeded behind it.
        var startup = Task.Run(() =>
        {
            databases.MigrateLocal();
            return MasterSeeder.Seed(databases);
        });

        var auth = new ProviderAuthService(databases);
        while (true)
        {
            using var login = new ProviderLoginForm(auth, startup);
            if (login.ShowDialog() != DialogResult.OK || login.Session is null) return;
            using var main = new ProviderMainForm(databases, login.Session);
            Application.Run(main);
            if (!main.LogoutRequested) return;
        }
    }

    /// <summary>Names of the tenant cloud-database connection strings configured on this PC (Cloud*).</summary>
    internal static IEnumerable<string> CloudConnectionNames() =>
        Configuration.GetSection("ConnectionStrings").GetChildren()
            .Select(c => c.Key)
            .Where(k => k.StartsWith("Cloud", StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k);
}
