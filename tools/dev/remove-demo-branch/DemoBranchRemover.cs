using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Provider;
using NTA.DOMAIN.Common;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.Tools.RemoveDemoBranch;

/// <summary>What removing one rehearsal branch would touch (or why it is refused).</summary>
public sealed class RemovalPlan
{
    public string? Refused { get; init; }
    public Guid CompanyId { get; init; }
    public string CompanyName { get; init; } = "";
    public Guid BranchId { get; init; }
    public string BranchName { get; init; } = "";
    public string? TenantCloud { get; init; }
    public string? MainLocal { get; init; }
    public string? MainWorkstation { get; init; }
    public string? BranchDatabase { get; init; }
    public string? BranchDatabaseConnection { get; init; }
    /// <summary>The club's other branch databases on this PC: their copies of the branch's staff and Branch row go too.</summary>
    public List<(string Name, string ConnectionString)> OtherCopies { get; } = new();
    public List<string> Lines { get; } = new();
}

/// <summary>
/// Development only (HANDOVER 9.37): removes a branch made while rehearsing "add a branch" completely, so the same
/// name can be requested, approved and set up again. Hard deletes, in this order:
///   1. cloud Master and local Master: the branch's keys, its BranchDirectory row and the approved request that made it;
///   2. the club's cloud database and Main's local database: the branch's records, the staff homed at it, its Branch row;
///   3. the club's other branch databases on this PC: their downloaded copies of its staff and Branch row (else the same
///      email, used again when the branch is added again, would clash there on their next download);
///   4. the branch's own local database (dropped) and its entry in the demo laptop's workstation list.
/// Refused for a Main branch and for any branch that has a configured workstation on this PC (e.g. Tenant C's Branch 2),
/// so only branches added through the rehearsal can go. Every step is safe to run again.
/// </summary>
public sealed class DemoBranchRemover
{
    private readonly MasterDatabases _master;
    private readonly IReadOnlyList<ConfiguredWorkstation> _configured;
    private readonly BranchWorkstations? _list;

    public DemoBranchRemover(MasterDatabases master, IReadOnlyList<ConfiguredWorkstation> configured, BranchWorkstations? list)
    {
        _master = master;
        _configured = configured;
        _list = list;
    }

    public RemovalPlan Plan(string companyCode, string branchName)
    {
        using var local = _master.Local();
        var company = local.Companies.AsNoTracking().FirstOrDefault(c => c.CompanyCode.ToLower() == companyCode.Trim().ToLower());
        if (company is null) return new RemovalPlan { Refused = $"No club with the code {companyCode} in the local Master." };
        var branch = local.BranchDirectories.AsNoTracking()
            .FirstOrDefault(b => b.CompanyId == company.CompanyId && b.BranchName.ToLower() == branchName.Trim().ToLower());
        if (branch is null)
            return new RemovalPlan { Refused = $"{company.CompanyName} has no branch named {branchName} in the local Master. Its branches: " +
                                                string.Join(", ", local.BranchDirectories.AsNoTracking().Where(b => b.CompanyId == company.CompanyId).Select(b => b.BranchName)) };
        if (branch.IsMainBranch) return new RemovalPlan { Refused = $"{branch.BranchName} is {company.CompanyName}'s Main branch: never removed." };

        string? mainCs = null, mainName = null;
        var others = new List<(string Name, string ConnectionString)>();
        var entry = _list?.Entries().FirstOrDefault(e => e.BranchId == branch.BranchId);
        var unreadable = new List<string>();
        foreach (var profile in _configured)
        {
            var licence = ReadLicence(profile.ConnectionString);
            if (licence is null)
            {
                unreadable.Add(profile.Name);
                continue;
            }
            if (licence.Value.BranchId == branch.BranchId)
                return new RemovalPlan { Refused = $"{branch.BranchName} has a configured workstation on this PC ({profile.Name}): it is not a rehearsal branch." };
            if (licence.Value.IsMain && licence.Value.CompanyId == company.CompanyId) (mainCs, mainName) = (profile.ConnectionString, profile.Name);
            else if (licence.Value.CompanyId == company.CompanyId) others.Add((profile.Name, profile.ConnectionString));
        }

        // A branch that isn't in the rehearsal list could be one of the configured ones whose database can't be read now:
        // never guessed, the tool stops.
        if (entry is null && unreadable.Count > 0)
            return new RemovalPlan { Refused = $"{branch.BranchName} isn't in this PC's list of added branch workstations, and these workstations " +
                                                $"can't be read now to rule them out: {string.Join(", ", unreadable)}. Start their SQL Server and run again." };

        var credentialKey = local.CompanyDatabases.AsNoTracking().Where(d => d.CompanyDatabaseId == branch.CompanyDatabaseId).Select(d => d.CredentialKey).FirstOrDefault();
        var tenantCloud = credentialKey is null ? null : _master.TenantCloudConnectionString(credentialKey);
        var branchCs = entry is null ? null : _configured.FirstOrDefault(c => c.Name == entry.MainWorkstation) is { } main
            ? BranchWorkstations.ConnectionFor(main.ConnectionString, entry.Database) : null;

        var plan = new RemovalPlan
        {
            CompanyId = company.CompanyId, CompanyName = company.CompanyName, BranchId = branch.BranchId, BranchName = branch.BranchName,
            TenantCloud = tenantCloud, MainLocal = mainCs, MainWorkstation = mainName, BranchDatabase = entry?.Database, BranchDatabaseConnection = branchCs
        };
        plan.Lines.Add($"Master (local{(_master.HasCloud ? " and cloud" : "")}): {branch.BranchName}'s keys, its branch entry and the approved request that made it");
        plan.Lines.Add(tenantCloud is null
            ? "Club's cloud database: NOT CONFIGURED on this PC (connection string " + (credentialKey ?? "?") + "), skipped"
            : "Club's cloud database: " + Describe(tenantCloud, branch.BranchId));
        foreach (var other in _list?.Entries().Where(e => e.CompanyId == company.CompanyId && e.BranchId != branch.BranchId) ?? [])
            if (_configured.FirstOrDefault(c => c.Name == other.MainWorkstation) is { } m)
            {
                var cs = BranchWorkstations.ConnectionFor(m.ConnectionString, other.Database);
                if (ReadLicence(cs) is not null) others.Add((other.Name, cs));
            }
        plan.OtherCopies.AddRange(others);
        plan.Lines.Add(mainCs is null ? "Main's local database: no activated Main workstation on this PC, skipped" : $"Main's local database ({mainName}): " + Describe(mainCs, branch.BranchId));
        plan.Lines.Add(entry is null
            ? "Branch's own database: none in the workstation list"
            : $"Branch's own database {entry.Database} (workstation {entry.Name}): dropped, and the workstation leaves the list");
        plan.Lines.Add(others.Count == 0
            ? "Other branch databases of the club on this PC: none"
            : "Other branch databases of the club on this PC: their copies of its staff and branch row (" + string.Join(", ", others.Select(o => o.Name)) + ")");
        return plan;
    }

    /// <summary>Carries out a plan; returns what was done. Stops at the first failure (run again to finish).</summary>
    public List<string> Execute(RemovalPlan plan)
    {
        if (plan.Refused is not null) throw new InvalidOperationException(plan.Refused);
        var done = new List<string>();
        var id = plan.BranchId;

        if (_master.HasCloud)
            using (var cloud = _master.CloudForSync())
                done.Add("cloud Master: " + RemoveFromMaster(cloud, id));
        using (var local = _master.Local())
            done.Add("local Master: " + RemoveFromMaster(local, id));

        if (plan.TenantCloud is not null) done.Add("club's cloud database: " + RemoveFromClubDatabase(plan.TenantCloud, id));
        if (plan.MainLocal is not null) done.Add($"Main's local database ({plan.MainWorkstation}): " + RemoveFromClubDatabase(plan.MainLocal, id));
        foreach (var (name, cs) in plan.OtherCopies) done.Add($"{name}'s local database: " + RemoveFromClubDatabase(cs, id));

        if (plan.BranchDatabaseConnection is not null)
        {
            SqlConnection.ClearAllPools();
            done.Add(DropDatabase(plan.BranchDatabaseConnection) ? $"branch database {plan.BranchDatabase} dropped" : $"branch database {plan.BranchDatabase} was not there");
        }
        if (_list?.Remove(id) == true) done.Add("workstation list: entry removed");
        return done;
    }

    private static string RemoveFromMaster(MasterCrmDbContext db, Guid branchId)
    {
        // All or nothing; a cloud connection retries on its own, so the transaction runs inside its execution strategy.
        return db.Database.CreateExecutionStrategy().Execute(() =>
        {
            using var tx = db.Database.BeginTransaction();
            var requests = db.BranchRequests.Where(r => r.CreatedBranchId == branchId).ExecuteDelete();
            var keys = db.CompanySyncCredentials.Where(c => c.BranchId == branchId).ExecuteDelete();
            var branches = db.BranchDirectories.Where(b => b.BranchId == branchId && !b.IsMainBranch).ExecuteDelete();
            tx.Commit();
            return $"{branches} branch entry, {keys} key(s), {requests} request(s) removed";
        });
    }

    /// <summary>The branch's rows in one club database (the cloud's, or Main's copy): its records, its staff, its Branch row.</summary>
    private static string RemoveFromClubDatabase(string connectionString, Guid branchId)
    {
        using var db = CrmsDbContextFactory.CreateBranchForSync(connectionString);
        db.Database.SetCommandTimeout(300);
        return db.Database.CreateExecutionStrategy().Execute(() =>
        {
            using var tx = db.Database.BeginTransaction();
            var records = 0;
            foreach (var type in Enumerable.Reverse(SyncEngine.TablesInDependencyOrder(db)).Where(t => typeof(IBranchOwned).IsAssignableFrom(t.ClrType)))
                records += db.Database.ExecuteSqlRaw($"DELETE FROM {Table(type)} WHERE [BranchId] = {{0}}", branchId);
            var staff = db.Users.IgnoreQueryFilters().Where(u => u.BranchId == branchId).ExecuteDelete();
            var branch = db.Branches.IgnoreQueryFilters().Where(b => b.BranchId == branchId && !b.IsMainBranch).ExecuteDelete();
            tx.Commit();
            return $"{records} record(s), {staff} staff account(s), {branch} branch row removed";
        });
    }

    private static string Describe(string connectionString, Guid branchId)
    {
        try
        {
            using var db = CrmsDbContextFactory.CreateBranchForSync(connectionString);
            var records = 0;
            foreach (var type in SyncEngine.TablesInDependencyOrder(db).Where(t => typeof(IBranchOwned).IsAssignableFrom(t.ClrType)))
                records += db.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS [Value] FROM {Table(type)} WHERE [BranchId] = {{0}}", branchId).Single();
            var staff = db.Users.IgnoreQueryFilters().Count(u => u.BranchId == branchId);
            var branch = db.Branches.IgnoreQueryFilters().Count(b => b.BranchId == branchId);
            return $"{records} record(s), {staff} staff account(s) homed there, {branch} branch row";
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            return "can't be read now (" + ex.GetBaseException().Message + ")";
        }
    }

    private static string Table(Microsoft.EntityFrameworkCore.Metadata.IEntityType type) =>
        $"[{type.GetSchema() ?? "dbo"}].[{type.GetTableName()}]";

    private static bool DropDatabase(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        var name = builder.InitialCatalog;
        builder.InitialCatalog = "master";
        using var c = new SqlConnection(builder.ConnectionString);
        c.Open();
        using var cmd = new SqlCommand(
            "IF DB_ID(@n) IS NULL SELECT 0 ELSE BEGIN " +
            "DECLARE @q nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@n) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@n); " +
            "EXEC (@q); SELECT 1 END", c);
        cmd.Parameters.AddWithValue("@n", name);
        cmd.CommandTimeout = 120;
        return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
    }

    private static (Guid BranchId, Guid CompanyId, bool IsMain)? ReadLicence(string connectionString)
    {
        try
        {
            var quick = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 5 }.ConnectionString;
            if (!new CrmsDatabases(quick).Exists()) return null;
            using var db = CrmsDbContextFactory.CreateBranchForSync(quick);
            var row = db.BranchLicenses.AsNoTracking().Select(l => new { l.BranchId, l.CompanyId, l.IsMainBranch }).SingleOrDefault();
            return row is null ? null : (row.BranchId, row.CompanyId, row.IsMainBranch);
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            return null;
        }
    }
}
