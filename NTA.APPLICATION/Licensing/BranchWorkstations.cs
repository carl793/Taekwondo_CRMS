using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Licensing;

/// <summary>A workstation from the PC's configuration (Workstations:N in appsettings / User Secrets).</summary>
public sealed record ConfiguredWorkstation(string Name, string ConnectionString);

/// <summary>A workstation added for a branch the provider approved; it can be picked on the sign-in screen.</summary>
public sealed record AddedWorkstation(string Name, string ConnectionString, Guid BranchId, string BranchName, string MainWorkstation);

/// <summary>What one look for new branches found.</summary>
public sealed record BranchWorkstationScan(IReadOnlyList<AddedWorkstation> All, IReadOnlyList<string> Added, IReadOnlyList<string> Problems);

/// <summary>
/// Lab 3, the demo laptop: one PC plays every branch's PC, so the sign-in screen's workstation list follows the
/// club's branches instead of a fixed configuration. For each configured Main workstation that is activated, the
/// cloud is asked (with Main's own key, api/branches) which branches the club has; every active branch that no
/// configured workstation already is gets a workstation of its own, named after Main's ("Tenant C - Main" →
/// "Tenant C - Toril"), on Main's SQL Server instance, with a database of its own ("NTA_TenantC_Main" →
/// "NTA_TenantC_Toril"). The database itself is created only when the branch key is pasted (ActivationOptions).
/// The list is kept in %LOCALAPPDATA%\NTA_CRMS\branch-workstations.json without any connection string: the string is
/// made from Main's at run time, so no credential is ever written to that file. A branch the provider removed from
/// Master disappears from the list on the next look. A real club PC has one workstation and never runs this.
/// </summary>
public sealed class BranchWorkstations
{
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly CloudApi _cloud;
    private readonly ISecretProtector _protector;

    public BranchWorkstations(string filePath, CloudApi cloud, ISecretProtector protector)
    {
        _filePath = filePath;
        _cloud = cloud;
        _protector = protector;
    }

    public static string DefaultFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NTA_CRMS", "branch-workstations.json");

    /// <summary>One saved entry (no connection string on purpose).</summary>
    public sealed class Entry
    {
        public string Name { get; set; } = "";
        public string MainWorkstation { get; set; } = "";
        public string Database { get; set; } = "";
        public Guid CompanyId { get; set; }
        public Guid BranchId { get; set; }
        public string BranchName { get; set; } = "";
        public DateTime AddedUtc { get; set; }
    }

    /// <summary>The workstations added so far, without asking the cloud (for the list at start-up).</summary>
    public IReadOnlyList<AddedWorkstation> Saved(IReadOnlyList<ConfiguredWorkstation> configured) => Resolve(Read(), configured);

    /// <summary>
    /// Asks the cloud for each activated Main's branches and adds a workstation for every new one. Never throws: an
    /// unreachable database or cloud only leaves that club's list as it was (reported in Problems).
    /// </summary>
    public async Task<BranchWorkstationScan> FindAsync(IReadOnlyList<ConfiguredWorkstation> configured, CancellationToken ct = default)
    {
        await OneAtATime.WaitAsync(ct);
        try
        {
            var entries = Read();
            var changed = false;
            var added = new List<string>();
            var problems = new List<string>();

            // Which branch each configured workstation is (its saved licence), read with a short timeout.
            var configuredBranches = new HashSet<Guid>();
            var mains = new List<(ConfiguredWorkstation Profile, Guid CompanyId, string Key)>();
            foreach (var profile in configured)
            {
                try
                {
                    var licence = await Task.Run(() => ReadLicence(profile.ConnectionString), ct);
                    if (licence is null) continue;
                    configuredBranches.Add(licence.Value.BranchId);
                    if (licence.Value.IsMain && !string.IsNullOrEmpty(licence.Value.ProtectedKey))
                        mains.Add((profile, licence.Value.CompanyId, _protector.Unprotect(licence.Value.ProtectedKey)));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Not created yet, its SQL Server stopped, or a key from another Windows user: nothing to learn from it now.
                }
            }
            // A branch given its own configured workstation later is no longer listed twice.
            changed |= entries.RemoveAll(e => configuredBranches.Contains(e.BranchId)) > 0;

            foreach (var (main, companyId, key) in mains)
            {
                NTA.INFRASTRUCTURE.sync.BranchOverview overview;
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeout.CancelAfter(TimeSpan.FromSeconds(10));
                    overview = await _cloud.GetBranchesAsync(key, timeout.Token);
                }
                catch (Exception ex) when (ex is CloudApiException or HttpRequestException or TaskCanceledException or InvalidOperationException)
                {
                    if (ex is CloudApiException { Status: System.Net.HttpStatusCode.Forbidden }) continue;   // no Branch Management on its plan
                    problems.Add($"{main.Name}: the club's branches couldn't be checked ({ex.Message})");
                    continue;
                }

                // A branch removed from Master (the rehearsal reset) leaves the list.
                var listed = overview.Branches.Select(b => b.BranchId).ToHashSet();
                changed |= entries.RemoveAll(e => e.CompanyId == companyId && !listed.Contains(e.BranchId)) > 0;

                foreach (var branch in overview.Branches.Where(b => !b.IsMainBranch && b.IsActive))
                {
                    if (configuredBranches.Contains(branch.BranchId) || entries.Any(e => e.BranchId == branch.BranchId)) continue;
                    var mainDatabase = new SqlConnectionStringBuilder(main.ConnectionString).InitialCatalog;
                    var taken = TakenDatabases(main.ConnectionString, configured, entries);
                    var takenNames = configured.Select(c => c.Name).Concat(entries.Select(e => e.Name));
                    var entry = new Entry
                    {
                        Name = UniqueName(ProfileName(main.Name, branch.BranchName), takenNames),
                        MainWorkstation = main.Name,
                        Database = DatabaseName(mainDatabase, branch.BranchName, branch.BranchId, taken),
                        CompanyId = companyId,
                        BranchId = branch.BranchId,
                        BranchName = branch.BranchName,
                        AddedUtc = DateTime.UtcNow
                    };
                    entries.Add(entry);
                    added.Add(entry.Name);
                    changed = true;
                }
            }
            if (changed) Write(entries);
            return new BranchWorkstationScan(Resolve(entries, configured), added, problems);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    /// <summary>Takes a branch's workstation off the list (the rehearsal reset). True if it was there.</summary>
    public bool Remove(Guid branchId)
    {
        var entries = Read();
        if (entries.RemoveAll(e => e.BranchId == branchId) == 0) return false;
        Write(entries);
        return true;
    }

    /// <summary>The saved entries as they are in the file (the reset tool shows them).</summary>
    public IReadOnlyList<Entry> Entries() => Read();

    // ------------------------------------------------------------------ naming

    /// <summary>"Tenant C - Main" + "Toril" → "Tenant C - Toril" (the Main workstation's name without its "Main").</summary>
    public static string ProfileName(string mainWorkstation, string branchName)
    {
        var club = Regex.Replace(mainWorkstation.Trim(), @"\s*[-–—:]?\s*Main(\s+Branch)?\s*$", "", RegexOptions.IgnoreCase).Trim();
        if (club.Length == 0) club = mainWorkstation.Trim();
        return $"{club} - {branchName.Trim()}";
    }

    /// <summary>
    /// "NTA_TenantC_Main" + "Toril" → "NTA_TenantC_Toril". Letters and digits only from the branch name; a name already
    /// used on that SQL Server or by another workstation gets the branch id's first characters added.
    /// </summary>
    public static string DatabaseName(string mainDatabase, string branchName, Guid branchId, ISet<string> taken)
    {
        var club = mainDatabase.EndsWith("_Main", StringComparison.OrdinalIgnoreCase) ? mainDatabase[..^5] : mainDatabase;
        var words = Regex.Split(branchName, "[^A-Za-z0-9]+").Where(w => w.Length > 0)
            .Select(w => char.ToUpperInvariant(w[0]) + w[1..]);
        var part = string.Concat(words);
        if (part.Length == 0) part = "Branch";
        var name = Cut($"{club}_{part}", 100);
        if (taken.Contains(name)) name = Cut($"{club}_{part}", 92) + "_" + branchId.ToString("N")[..7];
        return name;
    }

    private static string UniqueName(string name, IEnumerable<string> taken)
    {
        var used = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!used.Contains(name)) return name;
        for (var n = 2; ; n++)
            if (!used.Contains($"{name} ({n})")) return $"{name} ({n})";
    }

    private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;

    // ------------------------------------------------------------------ plumbing

    private static IReadOnlyList<AddedWorkstation> Resolve(List<Entry> entries, IReadOnlyList<ConfiguredWorkstation> configured)
    {
        var list = new List<AddedWorkstation>();
        foreach (var e in entries.OrderBy(e => e.AddedUtc))
        {
            if (configured.FirstOrDefault(c => c.Name == e.MainWorkstation) is not { } main) continue;   // its Main isn't on this PC any more
            if (configured.Any(c => c.Name.Equals(e.Name, StringComparison.OrdinalIgnoreCase))) continue;
            list.Add(new AddedWorkstation(e.Name, ConnectionFor(main.ConnectionString, e.Database), e.BranchId, e.BranchName, e.MainWorkstation));
        }
        return list;
    }

    /// <summary>Main's connection string with the branch's database in it (same server, same sign-in).</summary>
    public static string ConnectionFor(string mainConnectionString, string database) =>
        new SqlConnectionStringBuilder(mainConnectionString) { InitialCatalog = database }.ConnectionString;

    private static (Guid BranchId, Guid CompanyId, bool IsMain, string ProtectedKey)? ReadLicence(string connectionString)
    {
        var quick = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 5 }.ConnectionString;
        if (!new CrmsDatabases(quick).Exists()) return null;
        using var db = CrmsDbContextFactory.CreateBranchForSync(quick);
        db.Database.SetCommandTimeout(10);
        // Only these columns: they exist in every version of the schema, so an older database can still be read.
        var row = db.BranchLicenses.AsNoTracking()
            .Select(l => new { l.BranchId, l.CompanyId, l.IsMainBranch, l.ProtectedSyncKey }).SingleOrDefault();
        return row is null ? null : (row.BranchId, row.CompanyId, row.IsMainBranch, row.ProtectedSyncKey);
    }

    /// <summary>Database names that can't be used: on Main's SQL Server already, or given to another workstation.</summary>
    private static HashSet<string> TakenDatabases(string mainConnectionString, IReadOnlyList<ConfiguredWorkstation> configured, List<Entry> entries)
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in configured)
            try { taken.Add(new SqlConnectionStringBuilder(c.ConnectionString).InitialCatalog); } catch (ArgumentException) { }
        foreach (var e in entries) taken.Add(e.Database);
        try
        {
            var builder = new SqlConnectionStringBuilder(mainConnectionString) { InitialCatalog = "master", ConnectTimeout = 5 };
            using var connection = new SqlConnection(builder.ConnectionString);
            connection.Open();
            using var command = new SqlCommand("SELECT name FROM sys.databases", connection);
            using var reader = command.ExecuteReader();
            while (reader.Read()) taken.Add(reader.GetString(0));
        }
        catch (SqlException)
        {
            // Can't list them now: the workstation's own check at activation still refuses a database of another branch.
        }
        return taken;
    }

    private List<Entry> Read()
    {
        try
        {
            return File.Exists(_filePath)
                ? JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(_filePath, Encoding.UTF8)) ?? new List<Entry>()
                : new List<Entry>();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new List<Entry>();
        }
    }

    private void Write(List<Entry> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        var temp = _filePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(entries, Json), Encoding.UTF8);
        File.Move(temp, _filePath, overwrite: true);   // whole file or nothing, even if the PC stops mid-write
    }
}
