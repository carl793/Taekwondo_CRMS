using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Licensing;

/// <summary>What a user may do with a feature. Services allow writes only at Full.</summary>
public enum FeatureAccess
{
    None = 0,
    ReadOnly = 1,
    Full = 2
}

public enum LicenceStatus
{
    /// <summary>Subscription paid up (or free Basic with no end date).</summary>
    Active,
    /// <summary>Past the end date but within the grace period: everything still works.</summary>
    Grace,
    /// <summary>Grace period over: the tenant falls back to Basic ("downgrade, not shutdown").</summary>
    Lapsed,
    /// <summary>Suspended by the provider: everything stays viewable, nothing can be recorded.</summary>
    Suspended
}

/// <summary>
/// The tenant's licence as last received from Master (cached locally so it works offline).
/// <see cref="BasicFeatures"/> is the fallback set applied once a paid subscription lapses.
/// </summary>
public sealed record LicenceSnapshot(
    string Tier,
    DateOnly? SubscriptionEndDate,
    bool IsSuspended,
    IReadOnlySet<string> GrantedFeatures,
    IReadOnlySet<string> BasicFeatures);

/// <summary>
/// Lock #1 (tier) and lock #2 (branch type). Lock #3 (role) stays in the services.
/// Pure rules — the same answer offline from the cached licence as online.
/// </summary>
public static class Entitlements
{
    public const int GracePeriodDays = 14;

    public static DateOnly? GraceEndsOn(DateOnly? subscriptionEnd) => subscriptionEnd?.AddDays(GracePeriodDays);

    public static LicenceStatus Status(LicenceSnapshot licence, DateOnly today)
    {
        if (licence.IsSuspended) return LicenceStatus.Suspended;
        if (licence.SubscriptionEndDate is not { } end || today <= end) return LicenceStatus.Active;
        return today <= end.AddDays(GracePeriodDays) ? LicenceStatus.Grace : LicenceStatus.Lapsed;
    }

    public static FeatureAccess Access(LicenceSnapshot licence, string featureCode, bool isMainBranch, DateOnly today)
    {
        var feature = Features.Find(featureCode);
        if (feature is null) return FeatureAccess.None;
        if (feature.MainOnly && !isMainBranch) return FeatureAccess.None;

        var granted = licence.GrantedFeatures.Contains(featureCode);
        var basic = licence.BasicFeatures.Contains(featureCode);

        switch (Status(licence, today))
        {
            case LicenceStatus.Active:
            case LicenceStatus.Grace:
                return granted ? FeatureAccess.Full : FeatureAccess.None;

            case LicenceStatus.Suspended:
                return granted ? FeatureAccess.ReadOnly : FeatureAccess.None;

            default: // Lapsed → Basic. Paid features stay viewable; extra branches become read-only.
                if (!granted && !basic) return FeatureAccess.None;
                if (!isMainBranch) return FeatureAccess.ReadOnly;
                return basic ? FeatureAccess.Full : FeatureAccess.ReadOnly;
        }
    }
}
