using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Entities.Master;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API;

/// <summary>Who is calling: resolved from the branch key alone (never from the request body).</summary>
public sealed record BranchCaller(CompanySyncCredential Credential, Company Company, BranchDirectory Branch);

/// <summary>
/// Reads the X-Sync-Key header and finds the matching per-branch credential in (cloud) Master.
/// Only the SHA-256 of the key is stored there, so the comparison is hash-to-hash.
/// </summary>
public sealed class BranchKeyAuthenticator(MasterCrmDbContext master)
{
    public async Task<BranchCaller?> AuthenticateAsync(HttpRequest request)
    {
        if (!request.Headers.TryGetValue(SyncKeys.Header, out var key) || string.IsNullOrWhiteSpace(key)) return null;
        var hash = SyncKeys.Hash(key.ToString());

        var credential = await master.CompanySyncCredentials.AsNoTracking()
            .Include(c => c.Company)
            .Include(c => c.Branch).ThenInclude(b => b!.CompanyDatabase)
            .FirstOrDefaultAsync(c => c.ApiKeyHash == hash && c.IsActive && c.RevokedAt == null);

        return credential is { Company: { } company, Branch: { } branch } && branch.CompanyId == company.CompanyId
            ? new BranchCaller(credential, company, branch)
            : null;
    }
}
