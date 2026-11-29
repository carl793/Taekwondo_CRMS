namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// Master's copy of the feature catalog (NTA.DOMAIN.Licensing.Features), so the Library can bind
/// features to tiers. Code is the stable identifier the desktop app checks.
/// </summary>
public class Feature : MasterEntity
{
    public Guid FeatureId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>Usable at the Main branch only (lock #2), whatever the tier.</summary>
    public bool MainOnly { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Library switch: does this tier unlock this feature? One row per (tier, feature); toggled, never deleted.</summary>
public class TierFeature : MasterEntity
{
    public Guid TierFeatureId { get; set; }
    public Guid TierDefinitionId { get; set; }
    public Guid FeatureId { get; set; }
    public bool IsEnabled { get; set; }

    public TierDefinition? TierDefinition { get; set; }
    public Feature? Feature { get; set; }
}
