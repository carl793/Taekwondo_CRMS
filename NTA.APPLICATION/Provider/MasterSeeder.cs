using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Master;
using NTA.DOMAIN.Licensing;

namespace NTA.APPLICATION.Provider;

/// <summary>
/// Seeds the Library in the LOCAL Master: the three tiers (accepted prices, 2026-11-21) and the
/// feature catalog with each tier's default switches.
///   - Tiers and tier switches are insert-if-missing: the provider's later edits are never overwritten.
///   - Feature rows mirror the code catalog (name, module, Main-only, order), because the code is
///     what actually implements and checks each feature.
/// </summary>
public static class MasterSeeder
{
    private sealed record TierSeed(string Tier, string DisplayName, decimal Price, int? MaxBranches, string Description, int Order);

    private static readonly TierSeed[] Tiers =
    [
        new(SubscriptionTiers.Basic, "Basic", 0m, 1,
            "Free. Main data collections plus the catalogs, configuration, people, audit logs, athlete records and dashboard they depend on. One branch.", 1),
        new(SubscriptionTiers.Standard, "Standard", 999m, 1,
            "Everything in Basic, plus promotion tests, tournament rosters, at-risk & retention actions, inventory and reports. One branch.", 2),
        // Branch limit not fixed by the club yet: unlimited until the provider sets one in the Library.
        new(SubscriptionTiers.Premium, "Premium", 2799m, null,
            "Everything in Standard, plus additional branches, branch management and consolidated reports.", 3),
    ];

    public static string Seed(MasterDatabases databases)
    {
        using var db = databases.Local();
        var log = new List<string>();

        var tiers = db.TierDefinitions.ToList();
        foreach (var seed in Tiers.Where(t => tiers.All(x => x.Tier != t.Tier)))
        {
            var tier = new TierDefinition
            {
                Tier = seed.Tier, DisplayName = seed.DisplayName, MonthlyPrice = seed.Price,
                MaxBranches = seed.MaxBranches, Description = seed.Description, SortOrder = seed.Order
            };
            db.TierDefinitions.Add(tier);
            tiers.Add(tier);
            log.Add($"Tier {seed.Tier}");
        }

        var features = db.Features.ToList();
        foreach (var def in NTA.DOMAIN.Licensing.Features.All)
        {
            var row = features.FirstOrDefault(f => f.Code == def.Code);
            if (row is null)
            {
                row = new Feature { Code = def.Code };
                db.Features.Add(row);
                features.Add(row);
                log.Add($"Feature {def.Code}");
            }
            if (row.Module != def.Module) row.Module = def.Module;
            if (row.Name != def.Name) row.Name = def.Name;
            if (row.Description != def.Description) row.Description = def.Description;
            if (row.MainOnly != def.MainOnly) row.MainOnly = def.MainOnly;
            if (row.SortOrder != def.SortOrder) row.SortOrder = def.SortOrder;
        }
        db.SaveChanges();

        var existing = db.TierFeatures.Select(tf => new { tf.TierDefinitionId, tf.FeatureId }).ToList()
            .Select(x => (x.TierDefinitionId, x.FeatureId)).ToHashSet();
        foreach (var tier in tiers)
        {
            var defaults = NTA.DOMAIN.Licensing.Features.DefaultCodesFor(tier.Tier).ToHashSet();
            foreach (var feature in features.Where(f => !existing.Contains((tier.TierDefinitionId, f.FeatureId))))
            {
                db.TierFeatures.Add(new TierFeature
                {
                    TierDefinitionId = tier.TierDefinitionId,
                    FeatureId = feature.FeatureId,
                    IsEnabled = defaults.Contains(feature.Code)
                });
            }
        }
        db.SaveChanges();
        return log.Count == 0 ? "Library up to date." : "Seeded: " + string.Join(", ", log);
    }
}
