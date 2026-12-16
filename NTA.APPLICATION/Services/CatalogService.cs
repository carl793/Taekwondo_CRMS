using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Business Management → Catalog (Admin, Main branch only): the club-wide lists every branch
/// uses — membership plans, promos, fees, belt ranks, age and weight categories, inquiry reasons, and
/// from the Standard plan the at-risk rules (what flags an athlete, and after how many days).
/// Nothing is deleted: plans, promos, fees, reasons and rules are switched off instead; belts and
/// categories are edited (athletes point at them). Age / weight ranges may not overlap, and
/// changing them re-classifies this branch's athletes in the same save. Every change is written
/// to the club-wide audit log; other branches receive the new catalog when they sync.
/// </summary>
public sealed class CatalogService : ServiceBase
{
    private const decimal MaxMoney = 1_000_000m;

    public CatalogService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    /// <summary>Sessions-before-next-test only matters when the plan tracks promotions.</summary>
    public bool ShowsPromotionSessions => CanRead(Features.PromotionTests);

    /// <summary>Competition levels and gendered weight classes only matter when the plan has tournaments.</summary>
    public bool ShowsDivisions => CanRead(Features.TournamentRosters);

    /// <summary>The lists this plan uses.</summary>
    public IReadOnlyList<string> Kinds => CanRead(Features.RetentionActions) ? [.. CatalogKinds.All, CatalogKinds.RiskRules] : CatalogKinds.All;

    // ------------------------------------------------------------------ list

    public List<CatalogRow> List(string kind)
    {
        if (!CanReadAsAdmin(Features.Catalog)) return new();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        switch (kind)
        {
            case CatalogKinds.Plans:
                return db.MembershipPlans.AsNoTracking().OrderBy(p => p.DurationMonths).ThenBy(p => p.Name).ToList()
                    .Select(p => new CatalogRow
                    {
                        Id = p.PlanId, IsActive = p.IsActive, Name = p.Name,
                        Detail1 = p.Price is { } price ? AppClock.FormatMoney(price) : "Price not set",
                        Detail2 = Months(p.DurationMonths),
                        Status = p.IsActive ? "Active" : "Inactive"
                    }).ToList();

            case CatalogKinds.Promos:
                return db.Promos.AsNoTracking().OrderBy(p => p.Name).ToList()
                    .Select(p => new CatalogRow
                    {
                        Id = p.PromoId, IsActive = p.IsActive, Name = p.Name,
                        Detail1 = OfferTerms(p),
                        Detail2 = ValidDates(p.ValidFrom, p.ValidTo),
                        Status = !p.IsActive ? "Inactive" : p.ValidTo is { } end && end < today ? "Expired"
                            : p.ValidFrom is { } start && start > today ? "Scheduled" : "Active"
                    }).ToList();

            case CatalogKinds.Fees:
                var feeTypes = VisibleFeeTypes();
                return db.ChargeFees.AsNoTracking().ToList().Where(f => feeTypes.Contains(f.ChargeType))
                    .OrderBy(f => Array.IndexOf(ChargeTypes.All, f.ChargeType))
                    .Select(f => new CatalogRow
                    {
                        Id = f.ChargeFeeId, IsActive = f.IsActive, IsProtected = true,
                        Name = Labels.ChargeType(f.ChargeType) + " fee",
                        Detail1 = AppClock.FormatMoney(f.Amount),
                        Detail2 = FeeUse(f.ChargeType),
                        Status = f.IsActive ? "Active" : "Inactive"
                    }).ToList();

            case CatalogKinds.BeltRanks:
                var showSessions = ShowsPromotionSessions;
                var beltCounts = db.Athletes.AsNoTracking().GroupBy(a => a.BeltRankId).Select(g => new { g.Key, N = g.Count() })
                    .ToDictionary(x => x.Key, x => x.N);
                return db.BeltRanks.AsNoTracking().OrderBy(b => b.SortOrder).ToList()
                    .Select(b => new CatalogRow
                    {
                        Id = b.BeltRankId, IsActive = true, Name = b.Name,
                        Detail1 = $"#{b.SortOrder} in order" + (showSessions
                            ? b.RequiredSessions is { } s ? $" · {s} sessions before next test" : " · top rank" : "")
                            + (ShowsDivisions ? $" · {b.CompetitionLevel ?? "no competition level"}" : ""),
                        Detail2 = Athletes(beltCounts.GetValueOrDefault(b.BeltRankId))
                    }).ToList();

            case CatalogKinds.AgeCategories:
                var ageCounts = db.Athletes.AsNoTracking().Where(a => a.AgeCategoryId != null).GroupBy(a => a.AgeCategoryId!.Value)
                    .Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
                return db.AgeCategories.AsNoTracking().OrderBy(a => a.MinAge).ToList()
                    .Select(a => new CatalogRow
                    {
                        Id = a.AgeCategoryId, IsActive = true, Name = a.Name,
                        Detail1 = $"{a.MinAge}–{a.MaxAge} years old",
                        Detail2 = Athletes(ageCounts.GetValueOrDefault(a.AgeCategoryId))
                    }).ToList();

            case CatalogKinds.WeightCategories:
                var weightCounts = db.Athletes.AsNoTracking().Where(a => a.WeightCategoryId != null).GroupBy(a => a.WeightCategoryId!.Value)
                    .Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
                return db.WeightCategories.AsNoTracking().OrderBy(w => w.MinWeight).ToList()
                    .Select(w => new CatalogRow
                    {
                        Id = w.WeightCategoryId, IsActive = true, Name = w.Name,
                        Detail1 = $"{w.MinWeight:0.##}–{w.MaxWeight:0.##} kg" + (w.Gender is { } g ? $" · {g} only" : ""),
                        Detail2 = Athletes(weightCounts.GetValueOrDefault(w.WeightCategoryId))
                    }).ToList();

            case CatalogKinds.RiskRules:
                if (!CanRead(Features.RetentionActions)) return new();
                return db.RiskRuleConfigs.AsNoTracking().ToList().Where(r => RiskRuleTypes.AtRiskSettings.Contains(r.RuleType))
                    .OrderBy(r => Array.IndexOf(RiskRuleTypes.AtRiskSettings, r.RuleType))
                    .Select(r => new CatalogRow
                    {
                        Id = r.RuleId, IsActive = r.IsActive,
                        Name = r.Name ?? Labels.AtRiskRule(r.RuleType),
                        Detail1 = RiskTrigger(r.RuleType, (int)r.ThresholdValue),
                        Detail2 = RiskClears(r.RuleType),
                        Status = r.IsActive ? "Active" : "Inactive"
                    }).ToList();

            case CatalogKinds.InquiryReasons:
                return db.InquiryReasonTypes.AsNoTracking().OrderBy(r => r.SortOrder).ToList()
                    .Select(r => new CatalogRow
                    {
                        Id = r.InquiryReasonId, IsActive = r.IsActive, Name = r.Name,
                        IsProtected = IsOther(r.Name),
                        Detail1 = $"#{r.SortOrder} in the list",
                        Detail2 = IsOther(r.Name) ? "Asks staff to describe the reason" : "",
                        Status = r.IsActive ? "Active" : "Inactive"
                    }).ToList();

            default:
                return new();
        }
    }

    /// <summary>The list's current entries in one line (shown in the editor to avoid clashes).</summary>
    public string ExistingSummary(string kind, Guid? exceptId)
    {
        using var db = Databases.Branch();
        var items = kind switch
        {
            CatalogKinds.BeltRanks => db.BeltRanks.AsNoTracking().Where(b => b.BeltRankId != exceptId).OrderBy(b => b.SortOrder)
                .Select(b => "#" + b.SortOrder + " " + b.Name).ToList(),
            CatalogKinds.AgeCategories => db.AgeCategories.AsNoTracking().Where(a => a.AgeCategoryId != exceptId).OrderBy(a => a.MinAge).ToList()
                .Select(a => $"{a.Name} {a.MinAge}–{a.MaxAge}").ToList(),
            CatalogKinds.WeightCategories => db.WeightCategories.AsNoTracking().Where(w => w.WeightCategoryId != exceptId).OrderBy(w => w.MinWeight).ToList()
                .Select(w => $"{w.Name} {w.MinWeight:0.##}–{w.MaxWeight:0.##}").ToList(),
            CatalogKinds.InquiryReasons => db.InquiryReasonTypes.AsNoTracking().Where(r => r.InquiryReasonId != exceptId).OrderBy(r => r.SortOrder)
                .Select(r => "#" + r.SortOrder + " " + r.Name).ToList(),
            _ => new List<string>()
        };
        return items.Count == 0 ? "" : "Existing: " + string.Join(" · ", items);
    }

    // ------------------------------------------------------------------ edit

    public CatalogItemModel New(string kind)
    {
        using var db = Databases.Branch();
        var model = new CatalogItemModel { Kind = kind, IsActive = true };
        switch (kind)
        {
            case CatalogKinds.Plans: model.Number1 = 1; break;
            case CatalogKinds.Promos: model.Code = PromoDiscountTypes.Percentage; break;
            case CatalogKinds.BeltRanks: model.Number1 = (db.BeltRanks.Max(b => (int?)b.SortOrder) ?? 0) + 1; break;
            case CatalogKinds.InquiryReasons: model.Number1 = (db.InquiryReasonTypes.Max(r => (int?)r.SortOrder) ?? 0) + 1; break;
        }
        return model;
    }

    public OperationResult<CatalogItemModel> Get(string kind, Guid id)
    {
        if (!CanReadAsAdmin(Features.Catalog)) return OperationResult<CatalogItemModel>.Fail("Only an Admin at the Main branch can edit the catalog.");
        using var db = Databases.Branch();
        CatalogItemModel? m = kind switch
        {
            CatalogKinds.Plans => db.MembershipPlans.AsNoTracking().Where(x => x.PlanId == id).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.Name, Amount = x.Price, Number1 = x.DurationMonths, IsActive = x.IsActive }).FirstOrDefault(),
            CatalogKinds.Promos => db.Promos.AsNoTracking().Where(x => x.PromoId == id).Select(x =>
                new CatalogItemModel
                {
                    Kind = kind, Id = id, Name = x.Name, Code = x.DiscountType, Amount = x.DiscountValue, Date1 = x.ValidFrom, Date2 = x.ValidTo, IsActive = x.IsActive,
                    OfferKind = x.Kind, Eligibility = x.Eligibility, MembershipOnly = x.MembershipOnly, OncePerPerson = x.OncePerPerson
                }).FirstOrDefault(),
            CatalogKinds.Fees => db.ChargeFees.AsNoTracking().Where(x => x.ChargeFeeId == id).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.ChargeType, Code = x.ChargeType, Amount = x.Amount, IsActive = x.IsActive, NameLocked = true }).FirstOrDefault(),
            CatalogKinds.BeltRanks => db.BeltRanks.AsNoTracking().Where(x => x.BeltRankId == id).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.Name, Number1 = x.SortOrder, Number2 = x.RequiredSessions, Code = x.CompetitionLevel }).FirstOrDefault(),
            CatalogKinds.AgeCategories => db.AgeCategories.AsNoTracking().Where(x => x.AgeCategoryId == id).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.Name, Number1 = x.MinAge, Number2 = x.MaxAge }).FirstOrDefault(),
            CatalogKinds.WeightCategories => db.WeightCategories.AsNoTracking().Where(x => x.WeightCategoryId == id).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.Name, Amount = x.MinWeight, Amount2 = x.MaxWeight, Code = x.Gender }).FirstOrDefault(),
            CatalogKinds.RiskRules when CanRead(Features.RetentionActions) => db.RiskRuleConfigs.AsNoTracking().Where(x => x.RuleId == id).ToList()
                .Where(x => RiskRuleTypes.AtRiskSettings.Contains(x.RuleType)).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.Name ?? Labels.AtRiskRule(x.RuleType), Number1 = (int)x.ThresholdValue, Code = x.RuleType, IsActive = x.IsActive }).FirstOrDefault(),
            CatalogKinds.InquiryReasons => db.InquiryReasonTypes.AsNoTracking().Where(x => x.InquiryReasonId == id).Select(x =>
                new CatalogItemModel { Kind = kind, Id = id, Name = x.Name, Number1 = x.SortOrder, IsActive = x.IsActive }).FirstOrDefault(),
            _ => null
        };
        if (m is null) return OperationResult<CatalogItemModel>.Fail("Catalog entry not found.");
        if (kind == CatalogKinds.InquiryReasons && IsOther(m.Name)) m.NameLocked = true;
        if (kind == CatalogKinds.Fees) m.Name = Labels.ChargeType(m.Code!) + " fee";
        return OperationResult<CatalogItemModel>.Ok(m);
    }

    /// <summary>Adds or updates an entry. The result text says what else changed (e.g. athletes re-classified).</summary>
    public OperationResult<string> Save(CatalogItemModel m)
    {
        if (DenyAdminWrite<string>(Features.Catalog, "change the catalog") is { } denied) return denied;
        if (m.Id is null && !CatalogKinds.CanAdd(m.Kind))
            return OperationResult<string>.Fail(m.Kind == CatalogKinds.RiskRules ? "At-risk rules are fixed per trigger: edit the days, or switch a rule on or off." : "Fees are fixed per charge type: edit the amount instead.");
        using var db = Databases.Branch();
        var wasNew = m.Id is null;
        var name = CleanRequired(m.Name);
        var errors = new List<string>();
        if (!m.NameLocked && m.Kind != CatalogKinds.Fees)
        {
            errors.AddIf(InputRules.Title(name, "Name", 100));
        }

        var result = m.Kind switch
        {
            CatalogKinds.Plans => SavePlan(db, m, name, errors),
            CatalogKinds.Promos => SavePromo(db, m, name, errors),
            CatalogKinds.Fees => SaveFee(db, m, errors),
            CatalogKinds.BeltRanks => SaveBelt(db, m, name, errors),
            CatalogKinds.AgeCategories => SaveAgeCategory(db, m, name, errors),
            CatalogKinds.WeightCategories => SaveWeightCategory(db, m, name, errors),
            CatalogKinds.InquiryReasons => SaveInquiryReason(db, m, name, errors),
            CatalogKinds.RiskRules => SaveRiskRule(db, m, name, errors),
            _ => OperationResult<string>.Fail("Unknown catalog list.")
        };
        if (!result.Succeeded) return result;
        try
        {
            db.SaveChanges();
        }
        catch
        {
            if (wasNew) m.Id = null;   // nothing was saved: the form may try again as a new entry
            throw;
        }
        return result;
    }

    /// <summary>Switches a plan, promo, fee or inquiry reason on or off (never deletes).</summary>
    public OperationResult SetActive(string kind, Guid id, bool active)
    {
        if (DenyAdminWrite(Features.Catalog, "change the catalog") is { } denied) return denied;
        if (!CatalogKinds.CanDeactivate(kind)) return OperationResult.Fail($"{CatalogKinds.Label(kind)} are edited, not switched off.");
        using var db = Databases.Branch();
        string? label = null;
        switch (kind)
        {
            case CatalogKinds.Plans when db.MembershipPlans.FirstOrDefault(x => x.PlanId == id) is { } p:
                if (!active && db.MembershipPlans.Count(x => x.IsActive && x.PlanId != id) == 0)
                    return OperationResult.Fail("Keep at least one active membership plan: registration needs one.");
                p.IsActive = active; label = p.Name; break;
            case CatalogKinds.Promos when db.Promos.FirstOrDefault(x => x.PromoId == id) is { } p:
                p.IsActive = active; label = p.Name; break;
            case CatalogKinds.Fees when db.ChargeFees.FirstOrDefault(x => x.ChargeFeeId == id) is { } f:
                f.IsActive = active; label = Labels.ChargeType(f.ChargeType) + " fee"; break;
            case CatalogKinds.InquiryReasons when db.InquiryReasonTypes.FirstOrDefault(x => x.InquiryReasonId == id) is { } r:
                if (IsOther(r.Name) && !active) return OperationResult.Fail("\"Other\" stays available: staff use it when no listed reason fits.");
                r.IsActive = active; label = r.Name; break;
            case CatalogKinds.RiskRules when CanRead(Features.RetentionActions) && db.RiskRuleConfigs.FirstOrDefault(x => x.RuleId == id) is { } rule && RiskRuleTypes.AtRiskSettings.Contains(rule.RuleType):
                rule.IsActive = active; label = rule.Name ?? Labels.AtRiskRule(rule.RuleType); break;
        }
        if (label is null) return OperationResult.Fail("Catalog entry not found.");
        ClubAudit(db, active ? AuditActions.Activate : AuditActions.Deactivate, EntityName(kind), id, label);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ per kind

    private OperationResult<string> SavePlan(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (m.Amount is not { } price || price <= 0 || price > MaxMoney) errors.Add("Price: more than ₱0 and at most ₱1,000,000.");
        if (m.Number1 is not { } months || months < 1 || months > 36) errors.Add("Duration: 1 to 36 months.");
        if (db.MembershipPlans.IgnoreQueryFilters().Any(p => p.Name == name && p.PlanId != (m.Id ?? Guid.Empty))) errors.Add("Another plan already has this name.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        var plan = m.Id is { } id ? db.MembershipPlans.FirstOrDefault(p => p.PlanId == id) : null;
        if (m.Id is not null && plan is null) return OperationResult<string>.Fail("Plan not found.");
        var changes = new List<string>();
        if (plan is null)
        {
            plan = new MembershipPlan { IsActive = true };
            db.MembershipPlans.Add(plan);
        }
        else
        {
            Change(changes, "Name", plan.Name, name);
            Change(changes, "Price", AppClock.FormatMoney(plan.Price), AppClock.FormatMoney(m.Amount));
            Change(changes, "Duration", Months(plan.DurationMonths), Months(m.Number1!.Value));
        }
        var isNew = changes.Count == 0 && m.Id is null;
        plan.Name = name;
        plan.Price = Math.Round(m.Amount!.Value, 2);
        plan.DurationMonths = m.Number1!.Value;
        AuditSave(db, m.Id is null, nameof(MembershipPlan), plan.PlanId, name,
            isNew ? $"{AppClock.FormatMoney(plan.Price)} for {Months(plan.DurationMonths)}" : null, changes);
        return OperationResult<string>.Ok("");
    }

    private OperationResult<string> SavePromo(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (m.Code is not (PromoDiscountTypes.Percentage or PromoDiscountTypes.FixedAmount)) errors.Add("Choose a discount type.");
        else if (m.Code == PromoDiscountTypes.Percentage && (m.Amount is not { } pct || pct <= 0 || pct > 100)) errors.Add("Percentage: more than 0 and at most 100.");
        else if (m.Code == PromoDiscountTypes.FixedAmount && (m.Amount is not { } amt || amt <= 0 || amt > MaxMoney)) errors.Add("Amount off: more than ₱0 and at most ₱1,000,000.");
        if (m.Date1 is { } from && m.Date2 is { } to && to < from) errors.Add("\"Valid until\" can't be before \"Valid from\".");
        if (m.Id is null && m.Date2 is { } until && until < AppClock.Today) errors.Add("\"Valid until\" is in the past: a new offer must be usable.");
        if (!PromoKinds.All.Contains(m.OfferKind)) errors.Add("Choose what kind of deal it is.");
        if (!PromoEligibility.All.Contains(m.Eligibility)) errors.Add("Choose who can use it.");
        if (db.Promos.IgnoreQueryFilters().Any(p => p.Name == name && p.PromoId != (m.Id ?? Guid.Empty))) errors.Add("Another promo already has this name.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        var promo = m.Id is { } id ? db.Promos.FirstOrDefault(p => p.PromoId == id) : null;
        if (m.Id is not null && promo is null) return OperationResult<string>.Fail("Promo not found.");
        var changes = new List<string>();
        string Describe(string type, decimal value) => type == PromoDiscountTypes.Percentage ? $"{value:0.##}%" : AppClock.FormatMoney(value);
        if (promo is null)
        {
            promo = new Promo { IsActive = true };
            db.Promos.Add(promo);
        }
        else
        {
            Change(changes, "Name", promo.Name, name);
            Change(changes, "Discount", Describe(promo.DiscountType, promo.DiscountValue), Describe(m.Code!, m.Amount!.Value));
            Change(changes, "Valid", ValidDates(promo.ValidFrom, promo.ValidTo), ValidDates(m.Date1, m.Date2));
            Change(changes, "Kind", Labels.PromoKind(promo.Kind), Labels.PromoKind(m.OfferKind));
            Change(changes, "Who can use it", Labels.OfferWho(promo.Eligibility), Labels.OfferWho(m.Eligibility));
            Change(changes, "Memberships only", promo.MembershipOnly ? "Yes" : "No", m.MembershipOnly ? "Yes" : "No");
            Change(changes, "Once per person", promo.OncePerPerson ? "Yes" : "No", m.OncePerPerson ? "Yes" : "No");
        }
        promo.Name = name;
        promo.DiscountType = m.Code!;
        promo.DiscountValue = Math.Round(m.Amount!.Value, 2);
        promo.ValidFrom = m.Date1;
        promo.ValidTo = m.Date2;
        promo.Kind = m.OfferKind;
        promo.Eligibility = m.Eligibility;
        promo.MembershipOnly = m.MembershipOnly;
        promo.OncePerPerson = m.OncePerPerson;
        AuditSave(db, m.Id is null, nameof(Promo), promo.PromoId, name,
            $"{OfferTerms(promo)}, {ValidDates(promo.ValidFrom, promo.ValidTo)}", changes);
        m.Id ??= promo.PromoId;   // the campaign planner selects the offer it just added
        return OperationResult<string>.Ok("");
    }

    /// <summary>"20% off · memberships only · once per person · campaign people only".</summary>
    public static string OfferTerms(Promo p)
    {
        var parts = new List<string> { TenantLookups.PromoValue(p) };
        if (p.Kind != PromoKinds.General) parts.Add(Labels.PromoKind(p.Kind).ToLowerInvariant());
        if (p.MembershipOnly) parts.Add("memberships only");
        if (p.OncePerPerson) parts.Add("once per person");
        if (p.Eligibility == PromoEligibility.CampaignOnly) parts.Add("campaign people only");
        return string.Join(" · ", parts);
    }

    private OperationResult<string> SaveFee(BranchDbContext db, CatalogItemModel m, List<string> errors)
    {
        if (m.Amount is not { } amount || amount <= 0 || amount > MaxMoney) errors.Add("Amount: more than ₱0 and at most ₱1,000,000.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);
        var fee = db.ChargeFees.FirstOrDefault(f => f.ChargeFeeId == m.Id);
        if (fee is null) return OperationResult<string>.Fail("Fee not found.");
        var label = Labels.ChargeType(fee.ChargeType) + " fee";
        var changes = new List<string>();
        Change(changes, "Amount", AppClock.FormatMoney(fee.Amount), AppClock.FormatMoney(m.Amount));
        fee.Amount = Math.Round(m.Amount!.Value, 2);
        AuditSave(db, false, nameof(ChargeFee), fee.ChargeFeeId, label, null, changes);
        return OperationResult<string>.Ok("");
    }

    private OperationResult<string> SaveBelt(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (m.Number1 is not { } order || order < 1 || order > 99) errors.Add("Order: 1 to 99 (1 = first belt).");
        else if (db.BeltRanks.IgnoreQueryFilters().FirstOrDefault(b => b.SortOrder == order && b.BeltRankId != (m.Id ?? Guid.Empty)) is { } taken)
            errors.Add($"Order #{order} is already {taken.Name}. Use a free number.");
        if (m.Number2 is { } sessions && (sessions < 1 || sessions > 500)) errors.Add("Sessions before next test: 1 to 500, or blank for the top rank.");
        if (db.BeltRanks.IgnoreQueryFilters().Any(b => b.Name == name && b.BeltRankId != (m.Id ?? Guid.Empty))) errors.Add("Another belt rank already has this name.");
        if (ShowsDivisions && m.Code is not null && !CompetitionLevels.All.Contains(m.Code)) errors.Add("Choose a competition level from the list.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        var belt = m.Id is { } id ? db.BeltRanks.FirstOrDefault(b => b.BeltRankId == id) : null;
        if (m.Id is not null && belt is null) return OperationResult<string>.Fail("Belt rank not found.");
        // Participants were enlisted for a specific next belt: its place can't move under them.
        if (belt is not null && belt.SortOrder != m.Number1
            && db.PromotionTestParticipants.AsNoTracking()
                .Where(p => p.Result == PromotionResults.Pending && p.PromotionTest!.Status == PromotionTestStatuses.Open
                            && (p.FromBeltRankId == belt.BeltRankId || p.TargetBeltRankId == belt.BeltRankId))
                .Select(p => p.PromotionTest!.Name).FirstOrDefault() is { } openTest)
            return OperationResult<string>.Fail($"\"{openTest}\" is open and tests athletes for this belt. Change the order after its results are recorded.");
        var changes = new List<string>();
        // Without promotion tracking in the plan, the sessions value isn't shown or edited: keep it.
        var sessionsValue = ShowsPromotionSessions ? m.Number2 : belt?.RequiredSessions;
        if (belt is null)
        {
            belt = new BeltRank();
            db.BeltRanks.Add(belt);
        }
        else
        {
            Change(changes, "Name", belt.Name, name);
            Change(changes, "Order", $"#{belt.SortOrder}", $"#{m.Number1}");
            Change(changes, "Sessions before next test", belt.RequiredSessions?.ToString() ?? "top rank", sessionsValue?.ToString() ?? "top rank");
            if (ShowsDivisions) Change(changes, "Competition level", belt.CompetitionLevel ?? "not set", m.Code ?? "not set");
        }
        if (ShowsDivisions) belt.CompetitionLevel = m.Code;
        belt.Name = name;
        belt.SortOrder = m.Number1!.Value;
        belt.RequiredSessions = sessionsValue;
        AuditSave(db, m.Id is null, nameof(BeltRank), belt.BeltRankId, name, $"order #{belt.SortOrder}", changes);
        return OperationResult<string>.Ok("");
    }

    private OperationResult<string> SaveAgeCategory(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (m.Number1 is not { } min || m.Number2 is not { } max || min < 3 || max > 120 || min > max)
            errors.Add("Ages: from 3 to 120, and \"from\" can't be above \"to\".");
        var all = db.AgeCategories.ToList();
        if (errors.Count == 0 && all.FirstOrDefault(c => c.AgeCategoryId != m.Id && m.Number1 <= c.MaxAge && c.MinAge <= m.Number2) is { } clash)
            errors.Add($"{m.Number1}–{m.Number2} overlaps {clash.Name} ({clash.MinAge}–{clash.MaxAge}). Each age may belong to one category only.");
        if (db.AgeCategories.IgnoreQueryFilters().Any(c => c.Name == name && c.AgeCategoryId != (m.Id ?? Guid.Empty))) errors.Add("Another age category already has this name.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        var cat = m.Id is { } id ? all.FirstOrDefault(c => c.AgeCategoryId == id) : null;
        if (m.Id is not null && cat is null) return OperationResult<string>.Fail("Age category not found.");
        var changes = new List<string>();
        if (cat is null)
        {
            cat = new AgeCategory();
            db.AgeCategories.Add(cat);
            all.Add(cat);
        }
        else
        {
            Change(changes, "Name", cat.Name, name);
            Change(changes, "Ages", $"{cat.MinAge}–{cat.MaxAge}", $"{m.Number1}–{m.Number2}");
        }
        cat.Name = name;
        cat.MinAge = m.Number1!.Value;
        cat.MaxAge = m.Number2!.Value;
        var moved = Reclassify(db, all, null);
        AuditSave(db, m.Id is null, nameof(AgeCategory), cat.AgeCategoryId, name, $"{cat.MinAge}–{cat.MaxAge} years", changes, moved);
        return OperationResult<string>.Ok(ReclassifiedText(moved));
    }

    private OperationResult<string> SaveWeightCategory(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (m.Amount is not { } min || m.Amount2 is not { } max || min < 0 || max > 999 || min > max)
            errors.Add("Weights: from 0 to 999 kg (999 = \"and above\"), and \"from\" can't be above \"to\".");
        var all = db.WeightCategories.ToList();
        var cat = m.Id is { } id ? all.FirstOrDefault(c => c.WeightCategoryId == id) : null;
        if (m.Id is not null && cat is null) return OperationResult<string>.Fail("Weight category not found.");
        // Without tournaments in the plan the gender isn't shown or edited: keep it.
        var gender = ShowsDivisions ? m.Code : cat?.Gender;
        if (gender is not null && !Genders.All.Contains(gender)) errors.Add("Choose Male, Female or everyone.");
        // Two classes may overlap only when no athlete could belong to both (one for men, one for women).
        if (errors.Count == 0 && all.FirstOrDefault(c => c.WeightCategoryId != m.Id && m.Amount <= c.MaxWeight && c.MinWeight <= m.Amount2
                                                         && (c.Gender is null || gender is null || c.Gender == gender)) is { } clash)
            errors.Add($"{m.Amount:0.##}–{m.Amount2:0.##} kg overlaps {clash.Name} ({clash.MinWeight:0.##}–{clash.MaxWeight:0.##} kg). Each weight may belong to one category only.");
        if (db.WeightCategories.IgnoreQueryFilters().Any(c => c.Name == name && c.Gender == gender && c.WeightCategoryId != (m.Id ?? Guid.Empty))) errors.Add("Another weight category already has this name.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        var changes = new List<string>();
        if (cat is null)
        {
            cat = new WeightCategory();
            db.WeightCategories.Add(cat);
            all.Add(cat);
        }
        else
        {
            Change(changes, "Name", cat.Name, name);
            Change(changes, "Weights", $"{cat.MinWeight:0.##}–{cat.MaxWeight:0.##} kg", $"{m.Amount:0.##}–{m.Amount2:0.##} kg");
            Change(changes, "For", cat.Gender ?? "everyone", gender ?? "everyone");
        }
        cat.Name = name;
        cat.Gender = gender;
        cat.MinWeight = Math.Round(m.Amount!.Value, 2);
        cat.MaxWeight = Math.Round(m.Amount2!.Value, 2);
        var moved = Reclassify(db, null, all);
        AuditSave(db, m.Id is null, nameof(WeightCategory), cat.WeightCategoryId, name, $"{cat.MinWeight:0.##}–{cat.MaxWeight:0.##} kg", changes, moved);
        return OperationResult<string>.Ok(ReclassifiedText(moved));
    }

    private OperationResult<string> SaveInquiryReason(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (m.Number1 is not { } order || order < 1 || order > 99) errors.Add("Order: 1 to 99.");
        var reason = m.Id is { } id ? db.InquiryReasonTypes.FirstOrDefault(r => r.InquiryReasonId == id) : null;
        if (m.Id is not null && reason is null) return OperationResult<string>.Fail("Inquiry reason not found.");
        if (reason is not null && IsOther(reason.Name)) name = reason.Name;   // "Other" keeps its name (leads rely on it)
        else if (IsOther(name)) errors.Add("\"Other\" is built in: choose another name.");
        if (db.InquiryReasonTypes.IgnoreQueryFilters().Any(r => r.Name == name && r.InquiryReasonId != (m.Id ?? Guid.Empty))) errors.Add("Another inquiry reason already has this name.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        var changes = new List<string>();
        if (reason is null)
        {
            reason = new InquiryReasonType { IsActive = true };
            db.InquiryReasonTypes.Add(reason);
        }
        else
        {
            Change(changes, "Name", reason.Name, name);
            Change(changes, "Order", $"#{reason.SortOrder}", $"#{m.Number1}");
        }
        reason.Name = name;
        reason.SortOrder = m.Number1!.Value;
        AuditSave(db, m.Id is null, nameof(InquiryReasonType), reason.InquiryReasonId, name, $"order #{reason.SortOrder}", changes);
        return OperationResult<string>.Ok("");
    }

    private OperationResult<string> SaveRiskRule(BranchDbContext db, CatalogItemModel m, string name, List<string> errors)
    {
        if (!CanRead(Features.RetentionActions)) return OperationResult<string>.Fail("At-risk rules are part of the Standard plan.");
        var rule = db.RiskRuleConfigs.FirstOrDefault(r => r.RuleId == m.Id);
        if (rule is null || !RiskRuleTypes.AtRiskSettings.Contains(rule.RuleType)) return OperationResult<string>.Fail("At-risk rule not found.");
        var (min, max) = RiskDays(rule.RuleType);
        if (m.Number1 is not { } days || days < min || days > max)
            errors.Add(rule.RuleType == RiskRuleTypes.AtRiskAttendanceDrop ? $"Percent: {min} to {max}." : $"Days: {min} to {max}.");
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);
        var builtIn = Labels.AtRiskRule(rule.RuleType);
        var changes = new List<string>();
        Change(changes, "Name", rule.Name ?? builtIn, name);
        Change(changes, "Trigger", RiskTrigger(rule.RuleType, (int)rule.ThresholdValue), RiskTrigger(rule.RuleType, m.Number1!.Value));
        rule.Name = name == builtIn ? null : name;
        rule.ThresholdValue = m.Number1!.Value;
        AuditSave(db, false, nameof(RiskRuleConfig), rule.RuleId, name, null, changes);
        return OperationResult<string>.Ok("");
    }

    /// <summary>The values a rule may be set to (days; a percent for the attendance drop).</summary>
    public static (int Min, int Max) RiskDays(string type) => type switch
    {
        RiskRuleTypes.AtRiskStopAfter => (14, 730),
        RiskRuleTypes.AtRiskAttendanceDrop => (10, 90),
        _ => (1, 180)
    };

    /// <summary>What sets the rule off, with its value.</summary>
    private static string RiskTrigger(string type, int days) => type switch
    {
        RiskRuleTypes.AtRiskStopAfter => $"An athlete gone {days} days or more is no longer flagged",
        RiskRuleTypes.AtRiskAttendanceDrop => $"Check-ins in the last 2 weeks fell below {days}% of the athlete's own usual weekly rate",
        RiskRuleTypes.AtRiskNoAttendance => $"No check-in for {days} day{(days == 1 ? "" : "s")} after the last one (active members)",
        RiskRuleTypes.AtRiskNotRenewed => $"{days} day{(days == 1 ? "" : "s")} after the membership expired, not renewed",
        RiskRuleTypes.AtRiskUnpaid => $"A membership or walk-in charge unpaid {days} day{(days == 1 ? "" : "s")} after its due date",
        _ => ""
    };

    private static string RiskClears(string type) => type switch
    {
        RiskRuleTypes.AtRiskNoAttendance => "Clears at the next check-in",
        RiskRuleTypes.AtRiskNotRenewed => "Clears when renewed",
        RiskRuleTypes.AtRiskUnpaid => "Clears when paid",
        RiskRuleTypes.AtRiskAttendanceDrop => "Clears when attendance is back to usual",
        RiskRuleTypes.AtRiskStopAfter => "Applies to every rule above",
        _ => ""
    };

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// Re-derives the age / weight category of THIS branch's athletes after a range change
    /// (each branch owns its athletes; other branches re-derive when their athletes are next saved).
    /// </summary>
    private int Reclassify(BranchDbContext db, List<AgeCategory>? ages, List<WeightCategory>? weights)
    {
        var today = AppClock.Today;
        ages ??= db.AgeCategories.ToList();
        weights ??= db.WeightCategories.ToList();
        var moved = 0;
        foreach (var athlete in db.Athletes.Where(a => a.BranchId == Session.BranchId).ToList())
        {
            var age = AthleteRules.DeriveAgeCategoryId(athlete.Birthdate, today, ages);
            var weight = AthleteRules.DeriveWeightCategoryId(athlete.WeightKg, athlete.Gender, weights);
            if (athlete.AgeCategoryId == age && athlete.WeightCategoryId == weight) continue;
            athlete.AgeCategoryId = age;
            athlete.WeightCategoryId = weight;
            moved++;
        }
        return moved;
    }

    private static string ReclassifiedText(int moved) =>
        moved == 0 ? "" : $"{moved} athlete(s) were moved to their new category.";

    private void AuditSave(BranchDbContext db, bool isNew, string entity, Guid id, string name, string? created, List<string> changes, int reclassified = 0)
    {
        var tail = reclassified > 0 ? $" ({reclassified} athlete(s) re-classified)" : "";
        if (isNew) ClubAudit(db, AuditActions.Create, entity, id, $"{name}: {created}{tail}");
        else if (changes.Count > 0) ClubAudit(db, AuditActions.Update, entity, id, $"{name}: {string.Join("; ", changes)}{tail}");
    }

    private static void Change(List<string> changes, string field, string? before, string? after)
    {
        if (before != after) changes.Add($"{field} {before ?? "—"} → {after ?? "—"}");
    }

    private HashSet<string> VisibleFeeTypes()
    {
        var types = new HashSet<string> { ChargeTypes.WalkIn };
        if (CanRead(Features.PromotionTests)) types.Add(ChargeTypes.PromotionTest);
        if (CanRead(Features.TournamentRosters)) types.Add(ChargeTypes.Tournament);
        return types;
    }

    private static string FeeUse(string chargeType) => chargeType switch
    {
        ChargeTypes.WalkIn => "Charged for a single walk-in session",
        ChargeTypes.PromotionTest => "Charged when an athlete joins a promotion test",
        ChargeTypes.Tournament => "Charged when an athlete joins a tournament roster",
        _ => ""
    };

    private static string EntityName(string kind) => kind switch
    {
        CatalogKinds.Plans => nameof(MembershipPlan),
        CatalogKinds.Promos => nameof(Promo),
        CatalogKinds.Fees => nameof(ChargeFee),
        CatalogKinds.InquiryReasons => nameof(InquiryReasonType),
        _ => kind
    };

    private static bool IsOther(string? name) => string.Equals(name?.Trim(), LeadRules.OtherInquiryReasonName, StringComparison.OrdinalIgnoreCase);
    private static string Months(int months) => months == 1 ? "1 month" : $"{months} months";
    private static string Athletes(int n) => n == 1 ? "1 athlete" : $"{n} athletes";

    private static string ValidDates(DateOnly? from, DateOnly? to) => (from, to) switch
    {
        (null, null) => "No date limits",
        ({ } f, null) => $"From {AppClock.FormatDate(f)}",
        (null, { } t) => $"Until {AppClock.FormatDate(t)}",
        ({ } f, { } t) => $"{AppClock.FormatDate(f)} – {AppClock.FormatDate(t)}"
    };
}
