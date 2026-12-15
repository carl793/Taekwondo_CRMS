using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Seeding;
using NTA.DOMAIN.Entities.Branch;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Licensing;

public sealed record LicenceRefresh(bool Refreshed, string Message);

/// <summary>
/// Lab 3, how a workstation added for a new branch is activated (demo laptop, see BranchWorkstations).
/// </summary>
public sealed record ActivationOptions
{
    /// <summary>The branch this workstation was added for: a key for any other branch is refused before anything is created.</summary>
    public Guid? ExpectedBranchId { get; init; }
    public string? ExpectedBranchName { get; init; }
    /// <summary>The branch database doesn't exist yet: it is created, with every table, only once the provider accepts the key.</summary>
    public bool CreateDatabase { get; init; }
    /// <summary>Each step as it starts, for the activation window.</summary>
    public IProgress<string>? Progress { get; init; }
}

/// <summary>
/// This workstation's identity and licence (lock #1). Every club installs the SAME app:
///   Activation (once): the branch key issued in the Provider Console is checked with Master
///     through NTA.API, the answer is saved locally (BranchLicense) with the key protected for
///     this machine, and the Main branch gets its default catalogs.
///   Each sign-in: the licence is refreshed online when possible, otherwise the cached copy is
///     used, so the same rules apply offline (including lapsing on schedule).
/// </summary>
public sealed class LicenceService
{
    private readonly CrmsDatabases _databases;
    private readonly CloudApi _cloud;
    private readonly ISecretProtector _protector;

    public LicenceService(CrmsDatabases databases, CloudApi cloud, ISecretProtector protector)
    {
        _databases = databases;
        _cloud = cloud;
        _protector = protector;
    }

    /// <summary>
    /// The club's contact email, which its emails say "reply to" (the app only sends; members answer
    /// in the club's own mailbox). As Master gave it at this app's last online licence check
    /// (activation or sign-in) or with the last email sent; null until then (offline since start-up).
    /// Kept in memory only: it belongs to Master, and sending needs the cloud anyway.
    /// </summary>
    public string? ReplyToAddress { get; private set; }

    internal void RememberReplyTo(string? address)
    {
        if (!string.IsNullOrWhiteSpace(address)) ReplyToAddress = address.Trim();
    }

    /// <summary>The cached licence, or null if this database was never activated. Also sets the database's identity.</summary>
    public BranchLicense? LoadLocal()
    {
        using var db = _databases.Branch();
        var licence = db.BranchLicenses.AsNoTracking().SingleOrDefault();
        if (licence is not null) _databases.UseIdentity(new BranchIdentity(licence.BranchId, licence.IsMainBranch));
        return licence;
    }

    /// <summary>This branch's sync key, decrypted for use (null if not activated).</summary>
    public string? SyncKey()
    {
        using var db = _databases.Branch();
        var protectedKey = db.BranchLicenses.AsNoTracking().Select(l => l.ProtectedSyncKey).SingleOrDefault();
        return string.IsNullOrEmpty(protectedKey) ? null : _protector.Unprotect(protectedKey);
    }

    public Task<OperationResult<BranchLicense>> ActivateAsync(string key, string? devUserPassword, CancellationToken ct = default) =>
        ActivateAsync(key, devUserPassword, null, ct);

    public async Task<OperationResult<BranchLicense>> ActivateAsync(string key, string? devUserPassword, ActivationOptions? options, CancellationToken ct = default)
    {
        options ??= new ActivationOptions();
        void Step(string text) => options.Progress?.Report(text);
        key = key?.Trim() ?? "";
        if (key.Length == 0) return OperationResult<BranchLicense>.Fail("Enter the branch key issued by the provider.");
        if (!_cloud.IsConfigured) return OperationResult<BranchLicense>.Fail("The cloud address (Sync:ApiBaseUrl) is not configured on this PC.");
        if (!options.CreateDatabase && LoadLocal() is { } existing)
            return OperationResult<BranchLicense>.Fail($"This database is already activated for {existing.CompanyName} — {existing.BranchName}.");

        Step("Checking the key with the provider...");
        LicenceResponse answer;
        try
        {
            answer = await _cloud.GetLicenceAsync(key, ct);
        }
        catch (CloudApiException ex)
        {
            return OperationResult<BranchLicense>.Fail(ex.Message);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return OperationResult<BranchLicense>.Fail("Activation needs an internet connection to reach the provider. " + ex.Message);
        }

        if (options.ExpectedBranchId is { } expected && answer.BranchId != expected)
            return OperationResult<BranchLicense>.Fail(
                $"This key is for {answer.CompanyName} — {answer.BranchName}, not {options.ExpectedBranchName ?? "this workstation's branch"}. " +
                $"Paste the key the provider issued for {options.ExpectedBranchName ?? "this branch"}. Nothing was created.");

        // Lab 3, a workstation added for a new branch: its database is created only now that the key is accepted,
        // with exactly the schema every branch has (the same migrations as Main).
        if (options.CreateDatabase)
        {
            Step("Creating the branch database and its tables...");
            try
            {
                await Task.Run(_databases.Migrate, ct);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
            {
                return OperationResult<BranchLicense>.Fail("The branch database couldn't be created: " + ex.GetBaseException().Message);
            }
            if (LoadLocal() is { } already)
                return OperationResult<BranchLicense>.Fail($"This database is already activated for {already.CompanyName} — {already.BranchName}.");
        }

        // Lab 3: an additional branch first downloads the club's set-up that Main backed up: its catalogs and settings
        // (the look-up lists every screen needs), the branch list and the staff accounts. Nothing is activated if that fails.
        if (!answer.IsMainBranch)
        {
            Step("Downloading the club's set-up from Main (catalogs, settings, branches, staff)...");
            try
            {
                await new Sync.BranchDownload(_databases, _cloud).PullAsync(key, isMain: false, consolidation: false, ct);
            }
            catch (CloudApiException ex)
            {
                return OperationResult<BranchLicense>.Fail("The club's data couldn't be downloaded: " + ex.Message + " Nothing was activated; try again.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return OperationResult<BranchLicense>.Fail("The club's data couldn't be downloaded (connection lost). Nothing was activated; try again.");
            }
            // The branch's own Admin account is created afterwards, at its set-up (BranchOnboardingService), so staff
            // accounts aren't required here; the club's set-up is: without it no screen could be used.
            using var check = _databases.BranchForSync();
            if (!check.Branches.Any(b => b.IsMainBranch) || !check.MembershipPlans.Any() || !check.BeltRanks.Any())
                return OperationResult<BranchLicense>.Fail(
                    $"This key belongs to {answer.CompanyName} — {answer.BranchName}. The Main branch hasn't backed up the club's set-up yet " +
                    "(its catalogs and settings), so this branch would have nothing to work with. Ask Main to click Sync to cloud, then activate again.");
        }

        Step("Saving the licence...");

        var now = AppClock.UtcNow;
        var licence = new BranchLicense
        {
            ProtectedSyncKey = _protector.Protect(key),
            ActivatedAt = now,
        };
        Apply(licence, answer, now);

        using (var db = _databases.Branch())
        {
            db.BranchLicenses.Add(licence);
            db.SaveChanges();
        }
        _databases.UseIdentity(new BranchIdentity(licence.BranchId, licence.IsMainBranch));

        if (licence.IsMainBranch)
        {
            ClubCatalogSeeder.Seed(_databases, licence.BranchName, devUserPassword);
            KeepBranchList(answer.Branches);
        }
        RememberReplyTo(answer.ContactEmail);
        return OperationResult<BranchLicense>.Ok(licence);
    }

    /// <summary>Asks Master for the current licence. Offline or refused → the cached licence stays in force.</summary>
    public async Task<LicenceRefresh> RefreshAsync(CancellationToken ct = default)
    {
        if (!_cloud.IsConfigured) return new(false, "Cloud address not configured — using the saved licence.");
        var key = SyncKey();
        if (key is null) return new(false, "This workstation is not activated.");

        LicenceResponse answer;
        try
        {
            answer = await _cloud.GetLicenceAsync(key, ct);
        }
        catch (CloudApiException ex)
        {
            return new(false, ex.Message + " Using the saved licence.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new(false, "Offline — using the saved licence.");
        }

        using var db = _databases.Branch();
        var licence = db.BranchLicenses.Single();
        if (answer.BranchId != licence.BranchId)
            return new(false, "The cloud answered for a different branch; the saved licence was kept.");
        Apply(licence, answer, AppClock.UtcNow);
        db.SaveChanges();
        if (licence.IsMainBranch) KeepBranchList(answer.Branches);
        RememberReplyTo(answer.ContactEmail);
        return new(true, "Licence confirmed with the provider.");
    }

    /// <summary>
    /// Lab 3, at Main only: the club's Branch table follows Master's branch list (the provider creates branches).
    /// Main stays the single writer of this club-wide table; the other branches receive it when they sync.
    /// Branches are never deleted here, only added, renamed, or switched off.
    /// </summary>
    private void KeepBranchList(IReadOnlyList<BranchInfo> branches)
    {
        if (branches.Count == 0) return;   // an older API sends none
        using var db = _databases.Branch();
        var local = db.Branches.IgnoreQueryFilters().ToList();
        foreach (var b in branches)
        {
            var row = local.FirstOrDefault(x => x.BranchId == b.BranchId);
            if (row is null)
            {
                db.Branches.Add(new NTA.DOMAIN.Entities.Club.Branch
                {
                    BranchId = b.BranchId, BranchName = b.BranchName, Address = b.Address, IsMainBranch = b.IsMainBranch, IsActive = b.IsActive
                });
                continue;
            }
            if (row.BranchName != b.BranchName) row.BranchName = b.BranchName;
            if (row.Address != b.Address) row.Address = b.Address;
            if (row.IsActive != b.IsActive) row.IsActive = b.IsActive;
            if (row.IsDeleted) row.IsDeleted = false;
        }
        if (db.ChangeTracker.HasChanges()) db.SaveChanges();
    }

    private static void Apply(BranchLicense licence, LicenceResponse answer, DateTime now)
    {
        licence.CompanyId = answer.CompanyId;
        licence.CompanyCode = answer.CompanyCode;
        licence.CompanyName = answer.CompanyName;
        licence.BranchId = answer.BranchId;
        licence.BranchName = answer.BranchName;
        licence.IsMainBranch = answer.IsMainBranch;
        licence.Tier = answer.Tier;
        licence.SubscriptionEndDate = answer.SubscriptionEndDate;
        licence.IsSuspended = answer.IsSuspended;
        licence.GrantedFeatures = BranchLicense.Join(answer.GrantedFeatures);
        licence.BasicFeatures = BranchLicense.Join(answer.BasicFeatures);
        licence.MaxBranches = answer.MaxBranches;
        licence.RefreshedAt = now;
    }
}
