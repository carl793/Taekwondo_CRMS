namespace NTA.DOMAIN.Common;

/// <summary>
/// CRMS subscription tiers, each one including everything in the tier below:
/// Basic (free) ⊂ Standard ⊂ Premium. What each tier unlocks is configured in Master
/// (TierDefinition / TierFeature) through the Provider Console; the defaults come from
/// <see cref="Licensing.Features"/>.
/// </summary>
public static class SubscriptionTiers
{
    public const string Basic = "Basic";
    public const string Standard = "Standard";
    public const string Premium = "Premium";
    public static readonly string[] All = [Basic, Standard, Premium];

    public static int Rank(string? tier) => tier switch
    {
        Basic => 1,
        Standard => 2,
        Premium => 3,
        _ => 0
    };

    public static bool IsValid(string? tier) => Rank(tier) > 0;
}
