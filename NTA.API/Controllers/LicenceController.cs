using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Common;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API.Controllers;

/// <summary>
/// GET api/licence — the LOGIN → MASTER step of the architecture. A branch presents its key and
/// Master answers: which club and branch this is, the current tier and subscription end date,
/// and which features that tier unlocks (plus the Basic set, applied if the subscription lapses).
/// The desktop app caches the answer so the same rules hold offline.
/// </summary>
[ApiController]
[Route("api/licence")]
public sealed class LicenceController(MasterCrmDbContext master, BranchKeyAuthenticator auth) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<LicenceResponse>> Get()
    {
        // A suspended club or a deactivated branch still gets an answer (IsSuspended), so its app
        // turns read-only instead of silently keeping an outdated, fully-usable licence.
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });

        var subscription = await master.CompanySubscriptions.AsNoTracking()
            .Where(s => s.CompanyId == caller.Company.CompanyId && s.IsActive)
            .OrderByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();
        var tier = subscription?.Tier ?? SubscriptionTiers.Basic;

        var enabled = await master.TierFeatures.AsNoTracking()
            .Where(tf => tf.IsEnabled)
            .Select(tf => new { tf.TierDefinition!.Tier, tf.TierDefinition.MaxBranches, tf.Feature!.Code })
            .ToListAsync();
        var maxBranches = await master.TierDefinitions.AsNoTracking()
            .Where(t => t.Tier == tier).Select(t => t.MaxBranches).FirstOrDefaultAsync();

        return new LicenceResponse
        {
            CompanyId = caller.Company.CompanyId,
            CompanyCode = caller.Company.CompanyCode,
            CompanyName = caller.Company.CompanyName,
            ContactEmail = EmailController.ReplyAddress(caller.Company) ?? "",
            IsSuspended = !caller.Company.IsActive || !caller.Branch.IsActive,
            BranchId = caller.Branch.BranchId,
            BranchName = caller.Branch.BranchName,
            IsMainBranch = caller.Branch.IsMainBranch,
            Tier = tier,
            SubscriptionEndDate = subscription?.EndDate,
            MaxBranches = maxBranches,
            GrantedFeatures = enabled.Where(e => e.Tier == tier).Select(e => e.Code).Distinct().ToList(),
            BasicFeatures = enabled.Where(e => e.Tier == SubscriptionTiers.Basic).Select(e => e.Code).Distinct().ToList(),
            ServerTimeUtc = DateTime.UtcNow
        };
    }
}
