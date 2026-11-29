using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Master;

namespace NTA.APPLICATION.Provider;

/// <summary>
/// The Provider Console's Library: what each tier costs, how many branches it allows, and which
/// features it unlocks. Changes are made in the LOCAL Master and reach the clubs after
/// "Sync Master to cloud" (each club picks them up at its next online sign-in).
/// </summary>
public sealed class LibraryService
{
    private readonly MasterDatabases _databases;
    private readonly ProviderSession _session;

    public LibraryService(MasterDatabases databases, ProviderSession session)
    {
        _databases = databases;
        _session = session;
    }

    public List<TierModel> Tiers()
    {
        using var db = _databases.Local();
        var enabled = db.TierFeatures.AsNoTracking().Where(tf => tf.IsEnabled)
            .GroupBy(tf => tf.TierDefinitionId).Select(g => new { g.Key, Count = g.Count() }).ToList();
        var tenants = db.CompanySubscriptions.AsNoTracking().Where(s => s.IsActive)
            .GroupBy(s => s.Tier).Select(g => new { g.Key, Count = g.Count() }).ToList();
        return db.TierDefinitions.AsNoTracking().OrderBy(t => t.SortOrder).ToList()
            .Select(t => new TierModel
            {
                Tier = t.Tier,
                DisplayName = t.DisplayName,
                MonthlyPrice = t.MonthlyPrice,
                MaxBranches = t.MaxBranches,
                Description = t.Description,
                EnabledFeatures = enabled.FirstOrDefault(e => e.Key == t.TierDefinitionId)?.Count ?? 0,
                Tenants = tenants.FirstOrDefault(x => x.Key == t.Tier)?.Count ?? 0
            }).ToList();
    }

    public List<FeatureTile> Library(string tier)
    {
        using var db = _databases.Local();
        var tierId = db.TierDefinitions.AsNoTracking().Where(t => t.Tier == tier).Select(t => (Guid?)t.TierDefinitionId).FirstOrDefault();
        if (tierId is null) return new();
        var enabled = db.TierFeatures.AsNoTracking()
            .Where(tf => tf.TierDefinitionId == tierId && tf.IsEnabled).Select(tf => tf.FeatureId).ToHashSet();
        return db.Features.AsNoTracking().OrderBy(f => f.SortOrder).ToList()
            .Select(f => new FeatureTile
            {
                Code = f.Code, Module = f.Module, Name = f.Name, Description = f.Description,
                MainOnly = f.MainOnly, SortOrder = f.SortOrder, Enabled = enabled.Contains(f.FeatureId)
            }).ToList();
    }

    public OperationResult SetFeature(string tier, string featureCode, bool enabled)
    {
        using var db = _databases.Local();
        var row = db.TierFeatures.Include(tf => tf.TierDefinition).Include(tf => tf.Feature)
            .FirstOrDefault(tf => tf.TierDefinition!.Tier == tier && tf.Feature!.Code == featureCode);
        if (row is null) return OperationResult.Fail("That tier / feature pair was not found.");
        if (row.IsEnabled == enabled) return OperationResult.Ok();
        row.IsEnabled = enabled;
        ProviderLog.Add(db, _session, null, "LibraryChanged",
            $"{tier}: {row.Feature!.Name} {(enabled ? "unlocked" : "locked")}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    public OperationResult UpdateTier(string tier, decimal monthlyPrice, int? maxBranches, string? description)
    {
        var errors = new List<string>();
        if (monthlyPrice < 0) errors.Add("The monthly price can't be negative.");
        if (maxBranches is < 1) errors.Add("A tier must allow at least 1 branch (the Main branch).");
        if (errors.Count > 0) return OperationResult.Fail(errors);

        using var db = _databases.Local();
        var row = db.TierDefinitions.FirstOrDefault(t => t.Tier == tier);
        if (row is null) return OperationResult.Fail("Tier not found.");

        if (maxBranches is { } limit)
        {
            // Never strand a tenant above its plan's limit.
            var companies = db.CompanySubscriptions.Where(s => s.IsActive && s.Tier == tier).Select(s => s.CompanyId).ToList();
            var over = db.BranchDirectories.Where(b => b.IsActive && companies.Contains(b.CompanyId))
                .GroupBy(b => b.Company!.CompanyName).Select(g => new { Name = g.Key, Count = g.Count() })
                .Where(x => x.Count > limit).ToList();
            if (over.Count > 0)
                return OperationResult.Fail($"These {tier} tenants have more than {limit} active branch(es): " +
                                            string.Join(", ", over.Select(o => $"{o.Name} ({o.Count})")) + ".");
        }

        row.MonthlyPrice = monthlyPrice;
        row.MaxBranches = maxBranches;
        row.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        ProviderLog.Add(db, _session, null, "TierChanged",
            $"{tier}: {AppClock.FormatMoney(monthlyPrice)}/month, branches {(maxBranches?.ToString() ?? "unlimited")}");
        db.SaveChanges();
        return OperationResult.Ok();
    }
}

/// <summary>Provider actions are recorded in SystemLog (synced to the cloud Master with everything else).</summary>
internal static class ProviderLog
{
    public static void Add(NTA.INFRASTRUCTURE.data.MasterCrmDbContext db, ProviderSession session, Guid? companyId, string action, string details, Guid? branchId = null)
    {
        var text = $"{details} (by {session.Email})";
        db.SystemLogs.Add(new SystemLog
        {
            CompanyId = companyId,
            BranchId = branchId,
            LogType = "Provider",
            Status = action,
            Details = text.Length > 1000 ? text[..1000] : text,
            Timestamp = Clock.UtcNow
        });
    }
}
