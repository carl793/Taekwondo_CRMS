using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;

namespace NTA.DOMAIN.Entities.Branch;

/// <summary>
/// LOCAL-ONLY, exactly one row: which club and branch this database belongs to, and the licence
/// last received from Master (tier, unlocked features, subscription end). Written when the
/// workstation is activated and refreshed at every online sign-in; read offline otherwise.
/// Never synced (not ISyncTracked), and the sync key is stored protected for this machine.
/// </summary>
public class BranchLicense : IAuditable
{
    public Guid BranchLicenseId { get; set; }

    public Guid CompanyId { get; set; }
    public string CompanyCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;

    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public bool IsMainBranch { get; set; }

    public string Tier { get; set; } = SubscriptionTiers.Basic;
    public DateOnly? SubscriptionEndDate { get; set; }
    public bool IsSuspended { get; set; }
    /// <summary>Comma-separated feature codes the tier unlocks.</summary>
    public string GrantedFeatures { get; set; } = string.Empty;
    /// <summary>Comma-separated Basic feature codes (applied if the subscription lapses).</summary>
    public string BasicFeatures { get; set; } = string.Empty;
    /// <summary>Branch limit of the tier; null = unlimited.</summary>
    public int? MaxBranches { get; set; }

    /// <summary>This branch's sync key, encrypted for this machine (Windows DPAPI).</summary>
    public string ProtectedSyncKey { get; set; } = string.Empty;

    public DateTime ActivatedAt { get; set; }
    /// <summary>Last time the licence was confirmed online with Master.</summary>
    public DateTime RefreshedAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public LicenceSnapshot ToSnapshot() => new(
        Tier,
        SubscriptionEndDate,
        IsSuspended,
        Split(GrantedFeatures),
        Split(BasicFeatures));

    public static string Join(IEnumerable<string> codes) => string.Join(",", codes.Distinct().OrderBy(c => c));

    private static HashSet<string> Split(string codes) =>
        codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
}
