using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Entities.Master;

/// <summary>A subscription tier as sold: price and branch limit. Edited in the Provider Console's Library.</summary>
public class TierDefinition : MasterEntity
{
    public Guid TierDefinitionId { get; set; }
    /// <summary>SubscriptionTiers code (Basic / Standard / Premium).</summary>
    public string Tier { get; set; } = SubscriptionTiers.Basic;
    public string DisplayName { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
    /// <summary>Total branches allowed, Main included. Null = unlimited.</summary>
    public int? MaxBranches { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }

    public ICollection<TierFeature> Features { get; set; } = new List<TierFeature>();
}
