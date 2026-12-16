using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Entities.Club;

// Club-wide data. These tables exist in EVERY branch database (identical schema), but only the
// Main branch writes them (IMainOwned). Other branches keep read-only copies that are refreshed
// from the cloud when they sync, so logins and dropdowns keep working offline.
// (Replaces the former Tenant-Shared database, dropped on 2026-11-21.)

public abstract class ClubEntity : IMainOwned
{
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? SyncedAt { get; set; }
}

public class User : ClubEntity
{
    public Guid UserId { get; set; }
    /// <summary>
    /// Home branch. Staff with a branch may only sign in at that branch; null (e.g. an Admin
    /// with no fixed branch) may sign in at any branch of the club.
    /// </summary>
    public Guid? BranchId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = UserRoles.DeskStaff;
    public bool IsActive { get; set; } = true;
    /// <summary>Written by whichever branch the user signs in at, so it is never synced.</summary>
    [LocalOnly]
    public DateTime? LastLoginAt { get; set; }

    public Branch? Branch { get; set; }
}

/// <summary>
/// The club's branches. BranchId always equals Master's BranchDirectory.BranchId, which is
/// issued by the Provider Console (cross-tier, application-enforced).
/// </summary>
public class Branch : ClubEntity
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsMainBranch { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<User> Users { get; set; } = new List<User>();
}

public class MembershipPlan : ClubEntity
{
    public Guid PlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Null until the club owner sets it — never assumed.</summary>
    public decimal? Price { get; set; }
    public int DurationMonths { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Promo : ClubEntity
{
    public Guid PromoId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>PromoDiscountTypes: Percentage (DiscountValue = %) or FixedAmount (DiscountValue = pesos).</summary>
    public string DiscountType { get; set; } = string.Empty;
    public decimal DiscountValue { get; set; }
    /// <summary>Offered only while today is within [ValidFrom, ValidTo] (either end may be open).</summary>
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>PromoKinds: the sort of deal (seasonal, loyalty, early renewal, welcome back...).</summary>
    public string Kind { get; set; } = PromoKinds.General;
    /// <summary>
    /// PromoEligibility: Everyone (staff may apply it to anyone), or CampaignOnly: only the people a running campaign
    /// sent it to, during the campaign's dates (QA round, 2026-12-16: "who will be eligible to it").
    /// </summary>
    public string Eligibility { get; set; } = PromoEligibility.Everyone;
    /// <summary>Only for membership charges (enrolment and renewals), not for other fees.</summary>
    public bool MembershipOnly { get; set; }
    /// <summary>Each person may use it once (checked against their earlier charges).</summary>
    public bool OncePerPerson { get; set; }
}

/// <summary>
/// Club price list for non-membership charges (walk-in session, promotion test, tournament
/// registration). Membership charges are priced by MembershipPlan.Price instead.
/// </summary>
public class ChargeFee : ClubEntity
{
    public Guid ChargeFeeId { get; set; }
    /// <summary>ChargeTypes code; one row per type.</summary>
    public string ChargeType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsActive { get; set; } = true;
}

public class BeltRank : ClubEntity
{
    public Guid BeltRankId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    /// <summary>
    /// Allowed attendance sessions required at this rank before testing for the next one.
    /// Null for the top rank (no further promotion modeled).
    /// </summary>
    public int? RequiredSessions { get; set; }
    /// <summary>CompetitionLevels code used in tournament divisions. Null = not set yet.</summary>
    public string? CompetitionLevel { get; set; }
}

public class AgeCategory : ClubEntity
{
    public Guid AgeCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MinAge { get; set; }
    public int MaxAge { get; set; }
}

public class WeightCategory : ClubEntity
{
    public Guid WeightCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal MinWeight { get; set; }
    public decimal MaxWeight { get; set; }
    /// <summary>Genders code, or null for a class everyone shares.</summary>
    public string? Gender { get; set; }
}

public class RiskRuleConfig : ClubEntity
{
    public Guid RuleId { get; set; }
    public string RuleType { get; set; } = string.Empty;
    public decimal ThresholdValue { get; set; }
    /// <summary>At-risk rules only: the club's own name for the rule. Null = the built-in label.</summary>
    public string? Name { get; set; }
    /// <summary>At-risk rules only: switched off rules flag nobody. (An email's trigger follows its email.)</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<EmailTemplateConfig> EmailTemplates { get; set; } = new List<EmailTemplateConfig>();
}

public class EmailTemplateConfig : ClubEntity
{
    public Guid TemplateId { get; set; }
    /// <summary>Unique code: a built-in type (EmailTemplateTypes) or "Custom-xxxxxxxx" for a club's own email.</summary>
    public string TemplateType { get; set; } = string.Empty;
    /// <summary>Display name; null = the built-in label.</summary>
    public string? Name { get; set; }
    /// <summary>Drafted automatically only while active.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>The trigger (kind = RuleType, condition = ThresholdValue) that makes the system draft it.</summary>
    public Guid? TriggerRuleId { get; set; }
    /// <summary>Club's own wording, with {placeholders}. Null = the built-in default text.</summary>
    public string? Subject { get; set; }
    /// <summary>Club's own wording, with {placeholders}. Null = the built-in default text.</summary>
    public string? Body { get; set; }

    public RiskRuleConfig? TriggerRule { get; set; }
}

/// <summary>Audit of club-wide changes (staff, catalogs, configuration) made at the Main branch.</summary>
public class TenantAuditLog : ClubEntity
{
    public Guid AuditId { get; set; }
    public Guid UserId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string EntityAffected { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = Clock.UtcNow;

    public User? User { get; set; }
}

public class InquiryReasonType : ClubEntity
{
    public Guid InquiryReasonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
