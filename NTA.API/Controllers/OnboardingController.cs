using System.Net.Mail;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Entities.Master;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API.Controllers;

/// <summary>
/// Lab 3, branch set-up (onboarding):
///   POST api/onboarding/admin   a NEW branch creates its own first Admin account
/// Staff accounts are club-wide data that only Main writes (single writer). This is the one, narrow exception, decided
/// with Angga on 2026-12-15: a branch that has never had a staff account of its own may create ONE Admin, homed at
/// itself, before anyone can sign in there. Everything is decided here, from the key: the branch (never from the body),
/// the role (always Admin) and the home branch (always the caller). Once any account has been homed at the branch,
/// deactivated or deleted ones included, the door is closed for good; after that Main manages its staff in People.
/// Main takes the account into its own User table on its next Sync (BranchDownload.AdoptBranchStaffAsync).
/// </summary>
[ApiController]
[Route("api/onboarding")]
public sealed class OnboardingController(
    MasterCrmDbContext master, BranchKeyAuthenticator auth, ClubFacts facts, ILogger<OnboardingController> log) : ControllerBase
{
    [HttpPost("admin")]
    public async Task<ActionResult<BranchAdminCreated>> CreateAdmin([FromBody] BranchAdminCreate body)
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (caller.Branch.IsMainBranch)
            return StatusCode(403, new { error = "The Main branch has no branch set-up step: its Admin manages the club's staff in People." });
        if (!caller.Company.IsActive || !caller.Branch.IsActive)
            return StatusCode(403, new { error = "This club or branch is switched off; ask the provider." });

        var name = (body.FullName ?? "").Trim();
        var email = (body.Email ?? "").Trim().ToLowerInvariant();
        var hash = body.PasswordHash ?? "";
        if (body.UserId == Guid.Empty) return BadRequest(new { error = "The account id is missing." });
        if (name.Length is 0 or > 150) return BadRequest(new { error = "The full name needs 1 to 150 characters." });
        if (email.Length > 200 || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !email.Contains('.'))
            return BadRequest(new { error = "A valid email address is required (it is the sign-in name)." });
        if (hash.Length is < 20 or > 500) return BadRequest(new { error = "The password is missing." });

        var (cs, problem) = facts.CloudDatabase(caller);
        if (cs is null)
        {
            log.LogError("Onboarding for {Company}: {Problem}", caller.Company.CompanyCode, problem);
            return StatusCode(problem!.StartsWith("No active") ? 409 : 500, new { error = problem });
        }

        var branchId = caller.Branch.BranchId;
        using var cloud = CrmsDbContextFactory.CreateBranchForSync(cs);
        if ((await cloud.Database.GetPendingMigrationsAsync()).Any())
            return StatusCode(409, new { error = "This club's cloud database needs a schema update first. The provider must open the Provider Console → " +
                                                 "Tenants → this club → \"Apply cloud schema\"." });

        // A retry after a lost answer: the account is already there, nothing new is made.
        if (await cloud.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.UserId == body.UserId) is { } earlier)
            return earlier.BranchId == branchId
                ? new BranchAdminCreated { UserId = earlier.UserId, Email = earlier.Email, AlreadyCreated = true }
                : Conflict(new { error = "This account id is already used. Close the set-up and open it again." });

        if (await cloud.Users.IgnoreQueryFilters().AnyAsync(u => u.BranchId == branchId))
            return Conflict(new { error = $"{caller.Branch.BranchName} already has staff accounts of its own, so it was set up before. " +
                                          "Sign in with one of them, or ask Main's Admin to reset its password (People)." });
        if (await cloud.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email))
            return Conflict(new { error = $"Another staff account of the club already uses {email}. Use a different email." });

        var now = DateTime.UtcNow;
        // The new admin's home branch must exist in the club's branch list. Main adds it on its next Sync; until then the
        // row is written here from Master, which is where Main's copy comes from too (same id, name and address).
        if (!await cloud.Branches.IgnoreQueryFilters().AnyAsync(b => b.BranchId == branchId))
            cloud.Branches.Add(new Branch
            {
                BranchId = branchId, BranchName = caller.Branch.BranchName, Address = caller.Branch.Address, IsMainBranch = false, IsActive = true,
                CreatedAt = now, UpdatedAt = now, SyncedAt = now
            });
        cloud.Users.Add(new User
        {
            UserId = body.UserId, BranchId = branchId, FullName = name, Email = email, PasswordHash = hash,
            Role = UserRoles.Admin, IsActive = true, CreatedAt = now, UpdatedAt = now, SyncedAt = now
        });
        try
        {
            await cloud.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            // Two set-ups at once, or the same email saved meanwhile: the unique index decides.
            log.LogWarning(ex, "Onboarding admin for {Company}/{Branch} refused by the database.", caller.Company.CompanyCode, caller.Branch.BranchName);
            return Conflict(new { error = "The account couldn't be saved: its email is already used, or this branch was set up at the same moment. Try again." });
        }

        master.SystemLogs.Add(new SystemLog
        {
            CompanyId = caller.Company.CompanyId, BranchId = branchId, LogType = "BranchOnboarding", Status = "Succeeded",
            Details = $"{caller.Branch.BranchName}: first Admin account created at the branch's set-up", Timestamp = now
        });
        await master.SaveChangesAsync();
        return new BranchAdminCreated { UserId = body.UserId, Email = email };
    }
}
