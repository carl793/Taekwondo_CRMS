using Microsoft.EntityFrameworkCore;

namespace NTA.INFRASTRUCTURE.data;

/// <summary>
/// The one database a desktop session works against: this branch's local database. Every call
/// returns a fresh, short-lived context (one unit of work per operation) that knows which branch
/// it writes for, so BranchId stamping and the single-writer rule apply automatically.
/// </summary>
public sealed class CrmsDatabases
{
    public CrmsDatabases(string connectionString)
    {
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    /// <summary>Which branch this database is. Null until the workstation is activated.</summary>
    public BranchIdentity? Identity { get; private set; }

    public bool IsActivated => Identity is not null;

    /// <summary>Called once the branch's BranchLicense row is known (start-up or activation).</summary>
    public void UseIdentity(BranchIdentity identity) => Identity = identity;

    public BranchDbContext Branch() => CrmsDbContextFactory.CreateBranch(ConnectionString, Identity);

    /// <summary>
    /// Lab 3 consolidation: a context that also sees the given branches' read-only copies (Main only, for
    /// consolidated reports). Null or empty = this branch only, like <see cref="Branch()"/>.
    /// </summary>
    public BranchDbContext Branch(IReadOnlyCollection<Guid>? branches) => CrmsDbContextFactory.CreateBranch(ConnectionString, Identity, branches);

    /// <summary>No interceptor: for applying rows received from the cloud exactly as sent.</summary>
    public BranchDbContext BranchForSync() => CrmsDbContextFactory.CreateBranchForSync(ConnectionString);

    /// <summary>Creates the database if needed and applies every pending migration.</summary>
    public void Migrate()
    {
        using var db = CrmsDbContextFactory.CreateBranch(ConnectionString, null);
        db.Database.Migrate();
    }
}
