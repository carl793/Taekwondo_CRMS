using Microsoft.Extensions.Configuration;

namespace NTA_CRMS.Infrastructure;

/// <summary>One branch database this PC can open (normally exactly one; several on the demo laptop).</summary>
public sealed record WorkstationProfile(string Name, string ConnectionString)
{
    /// <summary>
    /// Lab 3, demo laptop: the branch this workstation was added for, after the provider approved it (BranchWorkstations).
    /// Null for a configured workstation. Its database is created only when the branch's key is pasted.
    /// </summary>
    public Guid? BranchId { get; init; }
    public string? BranchName { get; init; }
    public bool IsAdded => BranchId is not null;

    public override string ToString() => Name;
}

/// <summary>
/// Desktop configuration. Load order (later wins):
///   appsettings.json        — committed, no secrets
///   appsettings.Local.json  — git-ignored, per-installation
///   User Secrets            — developer machine only (id nta-crms-dev)
/// </summary>
public static class AppConfig
{
    public static IConfiguration Configuration { get; } = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true)
        .AddJsonFile("appsettings.Local.json", optional: true)
        .AddUserSecrets("nta-crms-dev")
        .Build();

    /// <summary>NTA.API address (Sync:ApiBaseUrl). Used for activation, licence checks and sync.</summary>
    public static string? ApiBaseUrl => Configuration["Sync:ApiBaseUrl"];

    /// <summary>Development only: password for the demo staff logins created at activation (Seed:DevUserPassword).</summary>
    public static string? DevUserPassword => Configuration["Seed:DevUserPassword"];

    /// <summary>Development / presentation only: fill an EMPTY Main branch with 200 demo transactions (Seed:DemoData = true).</summary>
    public static bool DemoData => string.Equals(Configuration["Seed:DemoData"], "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Workstations:N:Name / Workstations:N:ConnectionString. A club PC has one (its branch's
    /// database); the demo laptop has several, one per simulated branch PC. The sync key is NOT
    /// configured here — it is entered once at activation and stored protected in the database.
    /// </summary>
    /// <summary>
    /// Lab 3, demo laptop: add a workstation to the sign-in list for every branch the provider approves
    /// (Demo:AddApprovedBranches). On by default only where several workstations are configured, i.e. the demo laptop;
    /// a club PC has one and never looks.
    /// </summary>
    public static bool AddApprovedBranches(int configuredWorkstations) =>
        Configuration["Demo:AddApprovedBranches"] is { Length: > 0 } setting
            ? string.Equals(setting, "true", StringComparison.OrdinalIgnoreCase)
            : configuredWorkstations > 1;

    public static IReadOnlyList<WorkstationProfile> Workstations =>
        Configuration.GetSection("Workstations").GetChildren()
            .Select(c => new WorkstationProfile(c["Name"] ?? c.Key, c["ConnectionString"] ?? ""))
            .Where(p => !string.IsNullOrWhiteSpace(p.ConnectionString))
            .ToList();
}
