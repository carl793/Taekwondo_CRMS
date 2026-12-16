using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Lookups;

/// <summary>Minimal user projection — password hashes never leave the Auth service.</summary>
public sealed record StaffMember(Guid UserId, string FullName, string Role, bool IsActive);

/// <summary>
/// Read-only snapshot of the club-wide catalogs a screen needs (belt ranks, age and
/// weight categories, plans, inquiry reasons, staff). Branch rows reference these by Guid
/// only (club rows are replicated from Main, not foreign-keyed), so this is also how names are resolved.
/// </summary>
public sealed class TenantLookups
{
    internal TenantLookups(
        List<BeltRank> beltRanks, List<AgeCategory> ageCategories, List<WeightCategory> weightCategories,
        List<MembershipPlan> plans, List<InquiryReasonType> inquiryReasons, List<StaffMember> staff,
        List<Promo> promos, List<ChargeFee> fees)
    {
        Promos = promos.OrderBy(p => p.Name).ToList();
        ChargeFees = fees;
        BeltRanks = beltRanks.OrderBy(b => b.SortOrder).ToList();
        AgeCategories = ageCategories.OrderBy(a => a.MinAge).ToList();
        WeightCategories = weightCategories.OrderBy(w => w.MinWeight).ToList();
        MembershipPlans = plans.OrderBy(p => p.DurationMonths).ThenBy(p => p.Name).ToList();
        InquiryReasons = inquiryReasons.OrderBy(r => r.SortOrder).ToList();
        Staff = staff.OrderBy(s => s.FullName).ToList();
    }

    internal IReadOnlyList<BeltRank> BeltRanks { get; }
    internal IReadOnlyList<AgeCategory> AgeCategories { get; }
    internal IReadOnlyList<WeightCategory> WeightCategories { get; }
    internal IReadOnlyList<MembershipPlan> MembershipPlans { get; }
    internal IReadOnlyList<InquiryReasonType> InquiryReasons { get; }
    internal IReadOnlyList<StaffMember> Staff { get; }
    internal IReadOnlyList<Promo> Promos { get; }
    internal IReadOnlyList<ChargeFee> ChargeFees { get; }

    public static TenantLookups Load(CrmsDatabases databases)
    {
        using var db = databases.Branch();
        return new TenantLookups(
            db.BeltRanks.AsNoTracking().ToList(),
            db.AgeCategories.AsNoTracking().ToList(),
            db.WeightCategories.AsNoTracking().ToList(),
            db.MembershipPlans.AsNoTracking().ToList(),
            db.InquiryReasonTypes.AsNoTracking().ToList(),
            db.Users.AsNoTracking().Select(u => new StaffMember(u.UserId, u.FullName, u.Role, u.IsActive)).ToList(),
            db.Promos.AsNoTracking().ToList(),
            db.ChargeFees.AsNoTracking().ToList());
    }

    // ---- Name resolution -------------------------------------------------------------

    public string UserName(Guid? id) => id is { } g
        ? g == Guid.Empty ? "The app (automatic)" : Staff.FirstOrDefault(s => s.UserId == g)?.FullName ?? "(unknown user)"
        : "";
    public string BeltRankName(Guid? id) => BeltRanks.FirstOrDefault(b => b.BeltRankId == id)?.Name ?? "—";
    public string AgeCategoryName(Guid? id) => AgeCategories.FirstOrDefault(a => a.AgeCategoryId == id)?.Name ?? "—";
    public string WeightCategoryName(Guid? id) => WeightCategories.FirstOrDefault(w => w.WeightCategoryId == id)?.Name ?? "—";
    public string InquiryReasonName(Guid? id) => InquiryReasons.FirstOrDefault(r => r.InquiryReasonId == id)?.Name ?? "—";
    public string PlanName(Guid? id) => MembershipPlans.FirstOrDefault(p => p.PlanId == id)?.Name ?? "—";

    internal MembershipPlan? Plan(Guid? id) => MembershipPlans.FirstOrDefault(p => p.PlanId == id);
    internal InquiryReasonType? InquiryReason(Guid? id) => InquiryReasons.FirstOrDefault(r => r.InquiryReasonId == id);
    internal StaffMember? User(Guid? id) => Staff.FirstOrDefault(s => s.UserId == id);
    internal Promo? Promo(Guid? id) => Promos.FirstOrDefault(p => p.PromoId == id);

    /// <summary>Club price for a non-membership charge type (null if not priced / inactive).</summary>
    public decimal? FeeFor(string? chargeType) =>
        ChargeFees.FirstOrDefault(f => f.ChargeType == chargeType && f.IsActive)?.Amount;

    /// <summary>
    /// Promos anyone may use on a membership today (active, within their dates, for everyone). Campaign-only promos are
    /// added per person by the services (OfferEligibility), never listed for everyone.
    /// </summary>
    public List<ListOption> PromoOptions(DateOnly today) =>
        Promos.Where(p => p.Eligibility == PromoEligibility.Everyone && DOMAIN.Services.PricingRules.IsPromoAvailable(p.IsActive, p.ValidFrom, p.ValidTo, today))
            .Select(p => new ListOption(p.PromoId, PromoLabel(p)))
            .ToList();

    /// <summary>"Name — 20% off" or "Name — ₱200 off".</summary>
    public static string PromoLabel(Promo p) => p.DiscountType == PromoDiscountTypes.Percentage
        ? $"{p.Name} — {p.DiscountValue:0.##}% off"
        : $"{p.Name} — {AppClock.FormatMoney(p.DiscountValue)} off";

    /// <summary>"20% off" / "₱200 off".</summary>
    public static string PromoValue(Promo p) => p.DiscountType == PromoDiscountTypes.Percentage
        ? $"{p.DiscountValue:0.##}% off"
        : $"{AppClock.FormatMoney(p.DiscountValue)} off";

    // ---- Dropdown sources --------------------------------------------------------------

    public List<ListOption> BeltRankOptions() =>
        BeltRanks.Select(b => new ListOption(b.BeltRankId, b.Name)).ToList();

    public List<ListOption> AgeCategoryOptions() =>
        AgeCategories.Select(a => new ListOption(a.AgeCategoryId, $"{a.Name} ({a.MinAge}–{a.MaxAge})")).ToList();

    /// <summary>Weight classes for filters: "Fin (0–33 kg, Male)".</summary>
    public List<ListOption> WeightCategoryOptions() =>
        WeightCategories.Select(w => new ListOption(w.WeightCategoryId,
            $"{w.Name} ({w.MinWeight:0.#}–{w.MaxWeight:0.#} kg{(w.Gender is { Length: > 0 } g ? ", " + g : "")})")).ToList();

    public Guid? StartingBeltRankId => BeltRanks.FirstOrDefault()?.BeltRankId;

    /// <summary>Every plan by name, retired ones too (a filter: athletes may still be on a retired plan).</summary>
    public List<ListOption> PlanFilterOptions() =>
        MembershipPlans.Select(p => new ListOption(p.PlanId, p.Name)).ToList();

    /// <summary>Active plans, plus the currently-assigned plan even if it was since retired.</summary>
    public List<ListOption> MembershipPlanOptions(Guid? currentPlanId = null) =>
        MembershipPlans.Where(p => p.IsActive || p.PlanId == currentPlanId)
            .Select(p => new ListOption(p.PlanId,
                $"{p.Name} — {(p.Price is { } price ? AppClock.FormatMoney(price) : "price not set")} / {p.DurationMonths} mo"))
            .ToList();

    public List<ListOption> InquiryReasonOptions(Guid? currentId = null) =>
        InquiryReasons.Where(r => r.IsActive || r.InquiryReasonId == currentId)
            .Select(r => new ListOption(r.InquiryReasonId, r.Name)).ToList();

    public bool IsOtherInquiryReason(Guid? id) =>
        string.Equals(InquiryReason(id)?.Name, DOMAIN.Services.LeadRules.OtherInquiryReasonName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Lead.AssignedTo: active Desk Staff / Manager / Admin (+ current assignee if since deactivated).</summary>
    public List<ListOption> AssignableUserOptions(Guid? currentId = null) =>
        Staff.Where(s => (s.IsActive && UserRoles.Rank(s.Role) > 0) || s.UserId == currentId)
            .Select(s => new ListOption(s.UserId, $"{s.FullName} ({Labels.Role(s.Role)})")).ToList();

    /// <summary>All staff, for "Assigned To" / "Recorded By" filters.</summary>
    public List<ListOption> StaffFilterOptions() =>
        Staff.Select(s => new ListOption(s.UserId, s.FullName)).ToList();
}
