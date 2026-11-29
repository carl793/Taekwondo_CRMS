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

    public async Task<OperationResult<BranchLicense>> ActivateAsync(string key, string? devUserPassword, CancellationToken ct = default)
    {
        key = key?.Trim() ?? "";
        if (key.Length == 0) return OperationResult<BranchLicense>.Fail("Enter the branch key issued by the provider.");
        if (!_cloud.IsConfigured) return OperationResult<BranchLicense>.Fail("The cloud address (Sync:ApiBaseUrl) is not configured on this PC.");
        if (LoadLocal() is { } existing)
            return OperationResult<BranchLicense>.Fail($"This database is already activated for {existing.CompanyName} — {existing.BranchName}.");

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

        if (!answer.IsMainBranch)
            return OperationResult<BranchLicense>.Fail(
                $"This key belongs to {answer.CompanyName} — {answer.BranchName}, an additional branch. " +
                "An additional branch first downloads Main's staff and catalogs from the cloud; that set-up is done through Branch Management.");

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

        ClubCatalogSeeder.Seed(_databases, licence.BranchName, devUserPassword);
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
        RememberReplyTo(answer.ContactEmail);
        return new(true, "Licence confirmed with the provider.");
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
