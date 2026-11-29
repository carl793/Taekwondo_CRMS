using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// Subscription history. Exactly one row per company is active: the current tier. Changing tier
/// closes the active row and opens a new one, so past tiers and prices stay on record.
/// </summary>
public class CompanySubscription : MasterEntity
{
    public Guid SubscriptionId { get; set; }
    public Guid CompanyId { get; set; }
    public string Tier { get; set; } = SubscriptionTiers.Basic;
    /// <summary>Monthly price agreed when this subscription started (tier prices may change later).</summary>
    public decimal MonthlyPrice { get; set; }
    public DateOnly StartDate { get; set; }
    /// <summary>Paid-up-to date. Null = open-ended (e.g. free Basic). 14 days of grace follow it.</summary>
    public DateOnly? EndDate { get; set; }
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
}
