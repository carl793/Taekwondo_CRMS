using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NTA.INFRASTRUCTURE.data;

/// <summary>
/// Builds the two kinds of DbContext from a connection string:
///   Master — the provider's database (local copy edited by the Provider Console, cloud copy read by NTA.API);
///   Branch — one branch's database (the same schema is used for the tenant's cloud database).
/// "ForSync" contexts have NO audit interceptor: rows arriving through sync must keep the
/// sender's own CreatedAt / UpdatedAt / IsDeleted / BranchId values exactly.
/// </summary>
public static class CrmsDbContextFactory
{
    private static readonly AuditSaveChangesInterceptor Interceptor = new();

    public static MasterCrmDbContext CreateMaster(string connectionString) =>
        new(Options<MasterCrmDbContext>(connectionString));

    public static MasterCrmDbContext CreateMasterForSync(string connectionString) =>
        new(Options<MasterCrmDbContext>(connectionString, stampAudit: false));

    /// <param name="identity">The branch this context writes for; null only before activation.</param>
    /// <param name="scope">Lab 3: the branches whose day-to-day rows it can see; default = its own branch only.</param>
    public static BranchDbContext CreateBranch(string connectionString, BranchIdentity? identity, IReadOnlyCollection<Guid>? scope = null) =>
        new(Options<BranchDbContext>(connectionString))
        {
            Identity = identity,
            BranchScope = identity is null ? null : scope is { Count: > 0 } ? [.. scope] : [identity.BranchId]
        };

    public static BranchDbContext CreateBranchForSync(string connectionString) =>
        new(Options<BranchDbContext>(connectionString, stampAudit: false));

    private static DbContextOptions<T> Options<T>(string connectionString, bool stampAudit = true) where T : DbContext
    {
        var builder = new DbContextOptionsBuilder<T>()
            // Short retries: a desktop user should wait ~2 s at most for a transient SQL hiccup, not 30 s.
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(2), null));
        if (stampAudit) builder.AddInterceptors(Interceptor);
        return builder.Options;
    }
}

/// <summary>
/// Used ONLY by `dotnet ef migrations add`, which reads the model and never connects. Databases
/// are created and migrated by the apps themselves (desktop → its branch DB, Provider Console →
/// Master and the cloud tenant DBs), so there is deliberately no real connection string here.
/// </summary>
internal static class DesignTime
{
    public const string ConnectionString = "Server=design-time-only;Database=none;Integrated Security=true;TrustServerCertificate=true";
}

public class MasterCrmDesignTimeFactory : IDesignTimeDbContextFactory<MasterCrmDbContext>
{
    public MasterCrmDbContext CreateDbContext(string[] args) => CrmsDbContextFactory.CreateMaster(DesignTime.ConnectionString);
}

public class BranchDesignTimeFactory : IDesignTimeDbContextFactory<BranchDbContext>
{
    public BranchDbContext CreateDbContext(string[] args) => CrmsDbContextFactory.CreateBranch(DesignTime.ConnectionString, null);
}
