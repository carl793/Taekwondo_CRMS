using Microsoft.AspNetCore.Mvc;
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
public sealed class LicenceController(BranchKeyAuthenticator auth, ClubFacts facts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<LicenceResponse>> Get()
    {
        // A suspended club or a deactivated branch still gets an answer (IsSuspended), so its app
        // turns read-only instead of silently keeping an outdated, fully-usable licence.
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });

        var plan = await facts.PlanAsync(caller.Company.CompanyId);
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
            Tier = plan.Tier,
            SubscriptionEndDate = plan.EndDate,
            MaxBranches = plan.MaxBranches,
            GrantedFeatures = plan.Granted.ToList(),
            BasicFeatures = plan.Basic.ToList(),
            ServerTimeUtc = DateTime.UtcNow,
            // Lab 3: Main keeps the club's branch list (its Branch table) in step with Master.
            Branches = await facts.BranchesAsync(caller.Company.CompanyId)
        };
    }
}
