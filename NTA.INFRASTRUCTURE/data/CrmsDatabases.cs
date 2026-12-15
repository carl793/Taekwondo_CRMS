using Microsoft.Data.SqlClient;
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

    /// <summary>
    /// Lab 3, a branch added on the demo laptop: whether its database exists yet. It is created only once the branch key
    /// has been accepted (see LicenceService.ActivateAsync). Throws when the SQL Server can't be reached, so a stopped
    /// instance is reported as such and never mistaken for "not created yet".
    /// </summary>
    public bool Exists()
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString);
        var name = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(name)) return true;   // no database named: the server's default, which exists
        builder.InitialCatalog = "master";
        using var connection = new SqlConnection(builder.ConnectionString);
        connection.Open();
        using var command = new SqlCommand("SELECT DB_ID(@name)", connection);
        command.Parameters.Add(new SqlParameter("@name", System.Data.SqlDbType.NVarChar, 128) { Value = name });
        return command.ExecuteScalar() is not (null or DBNull);
    }
}
