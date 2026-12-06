using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Entities.Master;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API.Controllers;

/// <summary>
/// Lab 3, branch expansion (decision D3: only the Provider Console creates branches; the club asks):
///   GET  api/branches                          the club's branches (with each one's last backup) and its requests
///   POST api/branches/requests                 Main's Admin asks for a new branch
///   POST api/branches/requests/{id}/cancel     ...or withdraws a request the provider hasn't decided yet
/// Requests are written to the CLOUD Master (BranchRequest, cloud-only); the provider approves or declines them in the
/// Provider Console. Only the Main branch of a club whose plan includes Branch Management may use these.
/// </summary>
[ApiController]
[Route("api/branches")]
public sealed class BranchesController(MasterCrmDbContext master, BranchKeyAuthenticator auth, ClubFacts facts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BranchOverview>> Get()
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (!caller.Branch.IsMainBranch)
            return StatusCode(403, new { error = "Branch Management is done at the Main branch." });

        var plan = await facts.PlanAsync(caller.Company.CompanyId);
        var branches = await facts.BranchesAsync(caller.Company.CompanyId);
        var requests = await master.BranchRequests.AsNoTracking().Where(r => r.CompanyId == caller.Company.CompanyId)
            .OrderByDescending(r => r.RequestedAt).ToListAsync();
        return new BranchOverview
        {
            Branches = branches,
            Requests = requests.Select(Info).ToList(),
            MaxBranches = plan.MaxBranches,
            CannotRequest = CannotRequest(caller, plan, branches.Count(b => b.IsActive), requests.Count(r => r.Status == BranchRequestStatuses.Pending))
        };
    }

    [HttpPost("requests")]
    public async Task<ActionResult<BranchRequestInfo>> Create([FromBody] BranchRequestCreate body)
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        var plan = await facts.PlanAsync(caller.Company.CompanyId);
        var companyId = caller.Company.CompanyId;
        var active = await master.BranchDirectories.CountAsync(b => b.CompanyId == companyId && b.IsActive);
        var pending = await master.BranchRequests.CountAsync(r => r.CompanyId == companyId && r.Status == BranchRequestStatuses.Pending);
        if (CannotRequest(caller, plan, active, pending) is { } refused)
            return StatusCode(403, new { error = refused });

        var name = (body.BranchName ?? "").Trim();
        var reason = (body.Reason ?? "").Trim();
        var who = (body.RequestedBy ?? "").Trim();
        if (name.Length is < 2 or > 150) return BadRequest(new { error = "The branch name needs 2 to 150 characters." });
        if (reason.Length == 0) return BadRequest(new { error = "Say why the club needs this branch." });
        if (reason.Length > 1000) return BadRequest(new { error = "The reason can have at most 1,000 characters." });
        if (who.Length == 0) return BadRequest(new { error = "Who is asking is missing." });
        var lower = name.ToLowerInvariant();
        if (await master.BranchDirectories.AnyAsync(b => b.CompanyId == companyId && b.BranchName.ToLower() == lower))
            return Conflict(new { error = $"The club already has a branch named {name}." });
        if (await master.BranchRequests.AnyAsync(r => r.CompanyId == companyId && r.Status == BranchRequestStatuses.Pending && r.BranchName.ToLower() == lower))
            return Conflict(new { error = $"A request for {name} is already waiting for the provider." });

        var request = new BranchRequest
        {
            RequestId = Guid.NewGuid(),
            CompanyId = companyId,
            RequestedByBranchId = caller.Branch.BranchId,
            RequestedBy = Cut(who, 150),
            RequestedAt = DateTime.UtcNow,
            BranchName = name,
            Address = Clean(body.Address, 300),
            ContactNumber = Clean(body.ContactNumber, 50),
            Reason = reason,
            Status = BranchRequestStatuses.Pending
        };
        master.BranchRequests.Add(request);
        master.SystemLogs.Add(new SystemLog
        {
            CompanyId = companyId, BranchId = caller.Branch.BranchId, LogType = "BranchRequest", Status = "Requested",
            Details = Cut($"{name}: requested by {who}", 1000), Timestamp = DateTime.UtcNow
        });
        await master.SaveChangesAsync();
        return Info(request);
    }

    [HttpPost("requests/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (!caller.Branch.IsMainBranch)
            return StatusCode(403, new { error = "Branch Management is done at the Main branch." });
        var request = await master.BranchRequests.FirstOrDefaultAsync(r => r.RequestId == id && r.CompanyId == caller.Company.CompanyId);
        if (request is null) return NotFound(new { error = "Request not found." });
        if (request.Status != BranchRequestStatuses.Pending)
            return Conflict(new { error = $"The provider has already decided this request ({request.Status.ToLowerInvariant()})." });
        request.Status = BranchRequestStatuses.Cancelled;
        request.DecidedAt = DateTime.UtcNow;
        request.DecisionNote = "Withdrawn by the club.";
        await master.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Why this caller can't ask for a branch now, or null.</summary>
    private static string? CannotRequest(BranchCaller caller, ClubPlan plan, int activeBranches, int pendingRequests)
    {
        if (!caller.Branch.IsMainBranch) return "Branch Management is done at the Main branch.";
        if (!caller.Company.IsActive) return "The club's account is suspended; contact the provider.";
        if (!plan.Granted.Contains(Features.BranchManagement)) return $"The {plan.Tier} plan doesn't include more branches (Premium does).";
        if (plan.MaxBranches is { } max && activeBranches + pendingRequests >= max)
            return $"The {plan.Tier} plan allows {max} branch(es): the club has {activeBranches}" + (pendingRequests > 0 ? $" and {pendingRequests} waiting." : ".");
        return null;
    }

    private static BranchRequestInfo Info(BranchRequest r) => new()
    {
        RequestId = r.RequestId, BranchName = r.BranchName, Address = r.Address, ContactNumber = r.ContactNumber, Reason = r.Reason,
        RequestedBy = r.RequestedBy, RequestedAt = r.RequestedAt, Status = r.Status, DecidedAt = r.DecidedAt, DecisionNote = r.DecisionNote,
        CreatedBranchId = r.CreatedBranchId
    };

    private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;
    private static string? Clean(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : Cut(s.Trim(), max);
}
