using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Entities.Master;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API.Controllers;

/// <summary>
/// Push from a branch's local database to its tenant's ONE cloud database.
/// The branch presents its own key (X-Sync-Key); Master maps key → company + branch → the
/// tenant's cloud database. The rows are then checked against the single-writer rule:
/// club-wide rows only from the Main branch, day-to-day rows only for the caller's own BranchId.
/// Cloud database passwords live only in this API's configuration, under CompanyDatabase.CredentialKey.
/// </summary>
[ApiController]
[Route("api/sync")]
public sealed class SyncController(
    MasterCrmDbContext master, BranchKeyAuthenticator auth, IConfiguration config, ILogger<SyncController> log) : ControllerBase
{
    [HttpPost("push")]
    public async Task<ActionResult<SyncPushResponse>> Push([FromBody] SyncPushRequest request)
    {
        // "Downgrade, not shutdown": a suspended club or deactivated branch is read-only in its app,
        // but whatever it already recorded can still be backed up. Only a revoked key is refused.
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (request.Rows.Count == 0) return new SyncPushResponse();
        if (request.Rows.Count > 1000) return BadRequest(new { error = "At most 1000 rows per push." });

        var target = caller.Branch.CompanyDatabase;
        if (target is not { IsActive: true })
            return StatusCode(409, new { error = "No active cloud database is registered for this club." });

        var connectionString = config.GetConnectionString(target.CredentialKey);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            log.LogError("Credential key {Key} for {Company} is not configured on the server.", target.CredentialKey, caller.Company.CompanyCode);
            return StatusCode(500, new { error = "The server is missing configuration for this club's cloud database." });
        }

        var writer = new SyncWriter(caller.Branch.BranchId, caller.Branch.IsMainBranch);
        try
        {
            using var cloud = CrmsDbContextFactory.CreateBranchForSync(connectionString);
            // A release that adds columns needs the provider's "Apply cloud schema" first; say so
            // plainly instead of failing on a missing column. Checked once per database per run.
            if (!SchemaChecked.ContainsKey(connectionString))
            {
                var pending = cloud.Database.GetPendingMigrations().ToList();
                if (pending.Count > 0)
                {
                    await LogAsync(caller, "Rejected", $"{request.Entity}: cloud schema out of date ({pending.Count} update(s) pending)");
                    return StatusCode(409, new { error = "This club's cloud database needs a schema update before it can accept backups. " +
                                                         "The provider must open the Provider Console → Tenants → this club → \"Apply cloud schema\". " +
                                                         "Nothing is lost: every change stays saved on this PC until then." });
                }
                SchemaChecked[connectionString] = true;
            }
            var result = SyncEngine.Apply(cloud, request, writer);
            log.LogInformation("Sync {Company}/{Branch}/{Entity}: {Applied} applied, {Skipped} older skipped.",
                caller.Company.CompanyCode, caller.Branch.BranchName, request.Entity, result.Applied, result.SkippedOlder);
            if (result.Applied > 0)
                await LogAsync(caller, "Succeeded", $"{request.Entity}: {result.Applied} applied, {result.SkippedOlder} older skipped");
            return result;
        }
        catch (SyncEngine.SyncRejectedException ex)
        {
            await LogAsync(caller, "Rejected", $"{request.Entity}: {ex.Message}");
            return BadRequest(new { error = ex.Message });
        }
        catch (DbUpdateException ex)
        {
            log.LogError(ex, "Sync write failed for {Company}/{Branch}/{Entity}.", caller.Company.CompanyCode, caller.Branch.BranchName, request.Entity);
            await LogAsync(caller, "Failed", $"{request.Entity}: {ex.GetBaseException().Message}");
            return StatusCode(500, new { error = "The cloud database rejected the rows: " + ex.GetBaseException().Message });
        }
    }

    /// <summary>Cloud databases already confirmed up to date in this API run.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> SchemaChecked = new();

    private async Task LogAsync(BranchCaller caller, string status, string details)
    {
        master.SystemLogs.Add(new SystemLog
        {
            CompanyId = caller.Company.CompanyId,
            BranchId = caller.Branch.BranchId,
            LogType = "Sync",
            Status = status,
            Details = details.Length > 1000 ? details[..1000] : details,
            Timestamp = DateTime.UtcNow
        });
        await master.SaveChangesAsync();
    }
}
