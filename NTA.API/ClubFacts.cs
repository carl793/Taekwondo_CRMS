using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Common;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API;

/// <summary>What Master says about a club right now: its plan, the features the plan unlocks, its branch limit.</summary>
public sealed record ClubPlan(string Tier, DateOnly? EndDate, int? MaxBranches, IReadOnlySet<string> Granted, IReadOnlySet<string> Basic);

/// <summary>Lab 3: shared look-ups for the controllers (plan and features, branches, the club's cloud database).</summary>
public sealed class ClubFacts(MasterCrmDbContext master, IConfiguration config)
{
    public async Task<ClubPlan> PlanAsync(Guid companyId)
    {
        var subscription = await master.CompanySubscriptions.AsNoTracking()
            .Where(s => s.CompanyId == companyId && s.IsActive)
            .OrderByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();
        var tier = subscription?.Tier ?? SubscriptionTiers.Basic;
        var enabled = await master.TierFeatures.AsNoTracking()
            .Where(tf => tf.IsEnabled)
            .Select(tf => new { tf.TierDefinition!.Tier, tf.Feature!.Code })
            .ToListAsync();
        var maxBranches = await master.TierDefinitions.AsNoTracking()
            .Where(t => t.Tier == tier).Select(t => t.MaxBranches).FirstOrDefaultAsync();
        return new ClubPlan(tier, subscription?.EndDate, maxBranches,
            enabled.Where(e => e.Tier == tier).Select(e => e.Code).ToHashSet(),
            enabled.Where(e => e.Tier == SubscriptionTiers.Basic).Select(e => e.Code).ToHashSet());
    }

    /// <summary>The club's branches, with when the cloud last received each one's data.</summary>
    public async Task<List<BranchInfo>> BranchesAsync(Guid companyId)
    {
        var lastSync = await master.SystemLogs.AsNoTracking()
            .Where(l => l.CompanyId == companyId && l.LogType == "Sync" && l.Status == "Succeeded" && l.BranchId != null)
            .GroupBy(l => l.BranchId)
            .Select(g => new { BranchId = g.Key, Last = g.Max(l => l.Timestamp) })
            .ToListAsync();
        return (await master.BranchDirectories.AsNoTracking().Where(b => b.CompanyId == companyId)
                .OrderByDescending(b => b.IsMainBranch).ThenBy(b => b.BranchName).ToListAsync())
            .Select(b => new BranchInfo
            {
                BranchId = b.BranchId, BranchName = b.BranchName, Address = b.Address, IsMainBranch = b.IsMainBranch, IsActive = b.IsActive,
                LastSyncUtc = lastSync.FirstOrDefault(s => s.BranchId == b.BranchId)?.Last
            }).ToList();
    }

    /// <summary>The club's cloud database connection string (from this API's configuration), or the reason there is none.</summary>
    public (string? ConnectionString, string? Problem) CloudDatabase(BranchCaller caller)
    {
        var target = caller.Branch.CompanyDatabase;
        if (target is not { IsActive: true }) return (null, "No active cloud database is registered for this club.");
        var cs = config.GetConnectionString(target.CredentialKey);
        return string.IsNullOrWhiteSpace(cs) ? (null, "The server is missing configuration for this club's cloud database.") : (cs, null);
    }
}
