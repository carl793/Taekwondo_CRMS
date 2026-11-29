using Microsoft.EntityFrameworkCore;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Provider;

/// <summary>
/// The provider's databases, as seen from the Provider Console on the developer's PC:
///   Local Master — where the console works (offline-capable);
///   Cloud Master — the copy NTA.API reads; updated by "Sync Master to cloud";
///   tenant cloud databases — only to apply their schema, looked up by credential key.
/// Connection strings come from the developer's own configuration (User Secrets).
/// </summary>
public sealed class MasterDatabases
{
    private readonly Func<string, string?> _connectionString;

    /// <param name="connectionString">Looks up a connection string by name (configuration).</param>
    public MasterDatabases(Func<string, string?> connectionString)
    {
        _connectionString = connectionString;
    }

    public const string LocalKey = "MasterLocal";
    public const string CloudKey = "MasterCloud";

    public string LocalConnectionString => _connectionString(LocalKey) is { Length: > 0 } cs
        ? cs
        : throw new InvalidOperationException($"Connection string '{LocalKey}' is not configured.");

    public bool HasCloud => _connectionString(CloudKey) is { Length: > 0 };

    public MasterCrmDbContext Local() => CrmsDbContextFactory.CreateMaster(LocalConnectionString);

    /// <summary>Cloud Master without the audit interceptor: rows keep the local timestamps exactly.</summary>
    public MasterCrmDbContext CloudForSync() => CrmsDbContextFactory.CreateMasterForSync(
        _connectionString(CloudKey) ?? throw new InvalidOperationException($"Connection string '{CloudKey}' is not configured."));

    public string? TenantCloudConnectionString(string credentialKey) =>
        string.IsNullOrWhiteSpace(credentialKey) ? null : _connectionString(credentialKey);

    public void MigrateLocal()
    {
        using var db = Local();
        db.Database.Migrate();
    }
}
