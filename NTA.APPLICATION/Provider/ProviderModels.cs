using NTA.DOMAIN.Licensing;

namespace NTA.APPLICATION.Provider;

/// <summary>The signed-in provider (super admin) using the Provider Console.</summary>
public sealed record ProviderSession(Guid UserId, string Email);

public sealed class TierModel
{
    public string Tier { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public decimal MonthlyPrice { get; init; }
    /// <summary>Total branches allowed, Main included. Null = unlimited.</summary>
    public int? MaxBranches { get; init; }
    public string? Description { get; init; }
    public int EnabledFeatures { get; init; }
    public int Tenants { get; init; }
}

/// <summary>One tile of the Library: a feature and whether the selected tier unlocks it.</summary>
public sealed class FeatureTile
{
    public string Code { get; init; } = "";
    public string Module { get; init; } = "";
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public bool MainOnly { get; init; }
    public bool Enabled { get; init; }
    public int SortOrder { get; init; }
}

public sealed class TenantListItem
{
    public Guid CompanyId { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string Tier { get; init; } = "";
    public LicenceStatus Status { get; init; }
    public DateOnly? PaidUntil { get; init; }
    public int Branches { get; init; }
}

public sealed class BranchItem
{
    public Guid BranchId { get; init; }
    public string Name { get; init; } = "";
    public string? Address { get; init; }
    public bool IsMain { get; init; }
    public bool IsActive { get; init; }
    /// <summary>Last 4 characters of the branch's active key, or null if none is active.</summary>
    public string? ActiveKeyHint { get; init; }
}

public sealed class KeyItem
{
    public Guid CredentialId { get; init; }
    public string BranchName { get; init; } = "";
    public string Hint { get; init; } = "";
    public DateTime IssuedAt { get; init; }
    public DateTime? RevokedAt { get; init; }
    public bool IsActive { get; init; }
}

public sealed class SubscriptionItem
{
    public string Tier { get; init; } = "";
    public decimal MonthlyPrice { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public bool IsActive { get; init; }
}

public sealed class TenantDetail
{
    public Guid CompanyId { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string ContactEmail { get; init; } = "";
    public bool IsSuspended { get; init; }
    public string Tier { get; init; } = "";
    public decimal MonthlyPrice { get; init; }
    public DateOnly? PaidUntil { get; init; }
    public LicenceStatus Status { get; init; }
    public int? MaxBranches { get; init; }
    public string? CloudServer { get; init; }
    public string? CloudDatabase { get; init; }
    public string? CloudCredentialKey { get; init; }
    public List<BranchItem> Branches { get; init; } = new();
    public List<KeyItem> Keys { get; init; } = new();
    public List<SubscriptionItem> History { get; init; } = new();
}

public sealed class NewTenantModel
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string Tier { get; set; } = DOMAIN.Common.SubscriptionTiers.Basic;
    /// <summary>Paid-up-to date; required for a paid tier, empty for free Basic.</summary>
    public DateOnly? PaidUntil { get; set; }
    public string MainBranchName { get; set; } = "Main Branch";
    public string? MainBranchAddress { get; set; }
    /// <summary>Name of the connection string (in NTA.API / console configuration) of the tenant's cloud database.</summary>
    public string CloudCredentialKey { get; set; } = "";
}

/// <summary>A freshly issued branch key. Shown ONCE — only its hash is stored.</summary>
public sealed record IssuedKey(string CompanyName, string BranchName, string Key);
