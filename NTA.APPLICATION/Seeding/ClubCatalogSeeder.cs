using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Security;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Seeding;

/// <summary>
/// Seeds the club-wide catalogs that the data-collection dropdowns depend on. Runs ONLY at the
/// Main branch (single writer); other branches receive these rows from Main through sync.
///
/// Runs at every start-up, so it must be idempotent and NON-DESTRUCTIVE. Two kinds of list:
///   - Lists the club can RENAME (belts, age and weight categories, inquiry reasons, plans,
///     promos) are seeded once, while the list has never had a row. After that the list belongs
///     to the club: an entry that was renamed, re-ordered or re-priced is never added again.
///   - Lists keyed by a FIXED SYSTEM CODE (fees, email templates and their triggers) are topped
///     up by code, so a club set up by an older release receives codes added later.
/// Extending a renameable list here reaches new clubs only (by design). To give existing clubs a
/// new default, insert it under a FIXED id and check for that id, never the name; skip it when its
/// name or order is taken. Not in a migration: those also run in the cloud and would differ in ids.
///
/// All sample values are placeholders from the Data Collection Modules spec, section 1 — confirm
/// belt progression, age brackets and especially weight divisions with the club before go-live.
/// </summary>
public static class ClubCatalogSeeder
{
    public sealed record SeedReport(int Inserted, bool UsersSeeded, string Summary);

    public static SeedReport Seed(CrmsDatabases databases, string mainBranchName, string? devUserPassword)
    {
        if (databases.Identity is not { IsMainBranch: true } identity)
            return new SeedReport(0, false, "Not the Main branch: catalogs come from Main through sync.");

        using var db = databases.Branch();
        var log = new List<string>();
        var inserted = 0;

        void Insert<T>(List<T> rows, string label) where T : class
        {
            if (rows.Count == 0) return;
            db.Set<T>().AddRange(rows);
            inserted += rows.Count;
            log.Add($"{label}: +{rows.Count}");
        }

        // Renameable lists: a name can't tell whether a default was already seeded, so the defaults
        // go in only while the list has never had a row (removed rows count: they keep their unique
        // name and order in the database).
        void SeedOnce<T>(IEnumerable<T> rows, string label) where T : class
        {
            if (!db.Set<T>().IgnoreQueryFilters().Any()) Insert(rows.ToList(), label);
        }

        // Code-keyed lists: nobody can rename a code, so a missing code was never seeded.
        void AddMissingCodes<T>(Func<T, string> codeOf, IEnumerable<T> rows, string label) where T : class
        {
            var codes = db.Set<T>().IgnoreQueryFilters().AsNoTracking().AsEnumerable().Select(codeOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Insert(rows.Where(r => !codes.Contains(codeOf(r))).ToList(), label);
        }

        // This branch's own row, with the id Master issued (cross-tier: Branch.BranchId = BranchDirectory.BranchId).
        if (!db.Branches.IgnoreQueryFilters().Any(b => b.BranchId == identity.BranchId))
        {
            db.Branches.Add(new Branch { BranchId = identity.BranchId, BranchName = mainBranchName, IsMainBranch = true });
            inserted++;
            log.Add("Branch: +1 (Main)");
        }

        // BeltRank — RequiredSessions = sessions at this rank before eligible to test for the next.
        SeedOnce<BeltRank>(
        [
            // CompetitionLevel groups belts in tournament divisions (confirmed 2026-11-24).
            new BeltRank { Name = "White", SortOrder = 1, RequiredSessions = 20, CompetitionLevel = CompetitionLevels.Novice },
            new BeltRank { Name = "Yellow", SortOrder = 2, RequiredSessions = 25, CompetitionLevel = CompetitionLevels.Novice },
            new BeltRank { Name = "Orange", SortOrder = 3, RequiredSessions = 25, CompetitionLevel = CompetitionLevels.Intermediate },
            new BeltRank { Name = "Green", SortOrder = 4, RequiredSessions = 30, CompetitionLevel = CompetitionLevels.Intermediate },
            new BeltRank { Name = "Blue", SortOrder = 5, RequiredSessions = 30, CompetitionLevel = CompetitionLevels.Intermediate },
            new BeltRank { Name = "Brown", SortOrder = 6, RequiredSessions = 35, CompetitionLevel = CompetitionLevels.Advanced },
            new BeltRank { Name = "Red", SortOrder = 7, RequiredSessions = 40, CompetitionLevel = CompetitionLevels.Advanced },
            new BeltRank { Name = "Black", SortOrder = 8, RequiredSessions = null, CompetitionLevel = CompetitionLevels.Advanced }, // no further promotion modeled
        ], "BeltRank");

        SeedOnce<AgeCategory>(
        [
            new AgeCategory { Name = "Kids", MinAge = 4, MaxAge = 7 },
            new AgeCategory { Name = "Juniors", MinAge = 8, MaxAge = 12 },
            new AgeCategory { Name = "Teens", MinAge = 13, MaxAge = 17 },
            new AgeCategory { Name = "Adults", MinAge = 18, MaxAge = 39 },
            new AgeCategory { Name = "Masters", MinAge = 40, MaxAge = 99 },
        ], "AgeCategory");

        // EXAMPLE divisions only — confirm the real competition weight classes with the club.
        SeedOnce<WeightCategory>(
        [
            new WeightCategory { Name = "Fin", MinWeight = 0m, MaxWeight = 45m },
            new WeightCategory { Name = "Fly", MinWeight = 45.01m, MaxWeight = 51m },
            new WeightCategory { Name = "Bantam", MinWeight = 51.01m, MaxWeight = 55m },
            new WeightCategory { Name = "Feather", MinWeight = 55.01m, MaxWeight = 59m },
            new WeightCategory { Name = "Light", MinWeight = 59.01m, MaxWeight = 63m },
            new WeightCategory { Name = "Welter", MinWeight = 63.01m, MaxWeight = 68m },
            new WeightCategory { Name = "Middle", MinWeight = 68.01m, MaxWeight = 74m },
            new WeightCategory { Name = "Heavy", MinWeight = 74.01m, MaxWeight = 999m },
        ], "WeightCategory");

        SeedOnce<InquiryReasonType>(
        [
            new InquiryReasonType { Name = "Training Programs", SortOrder = 1 },
            new InquiryReasonType { Name = "Schedule", SortOrder = 2 },
            new InquiryReasonType { Name = "Facilities", SortOrder = 3 },
            new InquiryReasonType { Name = "Payment Rates", SortOrder = 4 },
            new InquiryReasonType { Name = "Other", SortOrder = 5 },
        ], "InquiryReasonType");

        // Prices from the HTML mock (sample-data.js). PLACEHOLDERS for development — the club
        // owner sets the real figures. Applied only where Price is still blank (see below).
        var planPrices = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["Monthly"] = 1200m, ["Quarterly"] = 3300m, ["Semi-Annual"] = 6000m, ["Annual"] = 10800m
        };
        SeedOnce<MembershipPlan>(
        [
            new MembershipPlan { Name = "Monthly", Price = planPrices["Monthly"], DurationMonths = 1 },
            new MembershipPlan { Name = "Quarterly", Price = planPrices["Quarterly"], DurationMonths = 3 },
            new MembershipPlan { Name = "Semi-Annual", Price = planPrices["Semi-Annual"], DurationMonths = 6 },
            new MembershipPlan { Name = "Annual", Price = planPrices["Annual"], DurationMonths = 12 },
        ], "MembershipPlan");
        // Fill-if-blank only: never overwrite a price the club already set.
        var unpriced = db.MembershipPlans.Where(p => p.Price == null).AsEnumerable()
            .Where(p => planPrices.ContainsKey(p.Name)).ToList();
        foreach (var plan in unpriced) plan.Price = planPrices[plan.Name];
        if (unpriced.Count > 0) { inserted += unpriced.Count; log.Add($"MembershipPlan prices: {unpriced.Count} filled"); }

        // Non-membership price list (membership is priced by the plan).
        AddMissingCodes<ChargeFee>(f => f.ChargeType,
        [
            new ChargeFee { ChargeType = ChargeTypes.WalkIn, Amount = 250m },
            new ChargeFee { ChargeType = ChargeTypes.PromotionTest, Amount = 850m },
            new ChargeFee { ChargeType = ChargeTypes.Tournament, Amount = 1500m },
        ], "ChargeFee");

        // Promos from the mock, with their validity windows.
        SeedOnce<Promo>(
        [
            new Promo { Name = "New Student Welcome", DiscountType = PromoDiscountTypes.Percentage, DiscountValue = 10, ValidFrom = new(2026, 10, 1), ValidTo = new(2026, 12, 31) },
            new Promo { Name = "Sibling Enrollment", DiscountType = PromoDiscountTypes.Percentage, DiscountValue = 15, ValidFrom = new(2026, 1, 1), ValidTo = new(2026, 12, 31) },
            new Promo { Name = "Summer Camp", DiscountType = PromoDiscountTypes.FixedAmount, DiscountValue = 500, ValidFrom = new(2026, 4, 1), ValidTo = new(2026, 5, 31) },
            new Promo { Name = "Bring a Friend", DiscountType = PromoDiscountTypes.FixedAmount, DiscountValue = 300, ValidFrom = new(2026, 9, 1), ValidTo = new(2026, 11, 30) },
            new Promo { Name = "Early Annual Renewal", DiscountType = PromoDiscountTypes.Percentage, DiscountValue = 8, ValidFrom = new(2026, 10, 15), ValidTo = new(2026, 12, 15) },
        ], "Promo");

        // One trigger per built-in automatic email (kind + default condition); added if missing.
        AddMissingCodes<RiskRuleConfig>(r => r.RuleType,
            EmailTemplates.BuiltIns.Select(b => new RiskRuleConfig
            {
                RuleType = b.TriggerKind,
                ThresholdValue = EmailTemplates.Kind(b.TriggerKind)!.HasDays ? EmailTemplates.Kind(b.TriggerKind)!.DefaultDays : 1
            })
            // The at-risk rules (Catalog, Standard plan): separate from the email triggers.
            .Append(new RiskRuleConfig { RuleType = RiskRuleTypes.AtRiskNoAttendance, ThresholdValue = 7 })
            .Append(new RiskRuleConfig { RuleType = RiskRuleTypes.AtRiskNotRenewed, ThresholdValue = 7 })
            .Append(new RiskRuleConfig { RuleType = RiskRuleTypes.AtRiskUnpaid, ThresholdValue = 7, IsActive = false })
            // Lab 2 revision: off until the club switches it on (or applies the suggestion from the evidence).
            .Append(new RiskRuleConfig { RuleType = RiskRuleTypes.AtRiskAttendanceDrop, ThresholdValue = 50, IsActive = false })
            .Append(new RiskRuleConfig { RuleType = RiskRuleTypes.AtRiskStopAfter, ThresholdValue = 90 }), "RiskRuleConfig");

        db.SaveChanges();

        // Templates after rules, so each built-in email points at its trigger.
        var rules = db.RiskRuleConfigs.OrderBy(r => r.CreatedAt).ToList();
        var linked = db.EmailTemplateConfigs.Where(t => t.TriggerRuleId != null).Select(t => t.TriggerRuleId!.Value).ToList();
        Guid? TriggerFor(string type) =>
            EmailTemplates.BuiltIn(type) is { } builtIn
                ? (rules.FirstOrDefault(r => r.RuleType == builtIn.TriggerKind && !linked.Contains(r.RuleId))
                   ?? rules.FirstOrDefault(r => r.RuleType == builtIn.TriggerKind))?.RuleId
                : null;
        AddMissingCodes<EmailTemplateConfig>(t => t.TemplateType,
            EmailTemplateTypes.All.Select(type => new EmailTemplateConfig { TemplateType = type, TriggerRuleId = TriggerFor(type) }),
            "EmailTemplateConfig");
        // Clubs seeded before a built-in email had a trigger: link it now.
        foreach (var template in db.EmailTemplateConfigs.Where(t => t.TriggerRuleId == null).ToList())
            if (TriggerFor(template.TemplateType) is { } ruleId) { template.TriggerRuleId = ruleId; linked.Add(ruleId); }

        // Development logins — only when no users exist AND a password is configured in User Secrets.
        var usersSeeded = false;
        if (!db.Users.Any() && !string.IsNullOrEmpty(devUserPassword))
        {
            var mainBranch = db.Branches.Local.FirstOrDefault(b => b.BranchId == identity.BranchId) ?? db.Branches.First(b => b.BranchId == identity.BranchId);
            db.Users.AddRange(
                DevUser("Ana Villanueva", "admin@nta.local", UserRoles.Admin, null, devUserPassword),
                DevUser("Paolo Reyes", "manager@nta.local", UserRoles.Manager, mainBranch, devUserPassword),
                DevUser("Maria Santos", "desk@nta.local", UserRoles.DeskStaff, mainBranch, devUserPassword),
                DevUser("Jun Dela Cruz", "desk2@nta.local", UserRoles.DeskStaff, mainBranch, devUserPassword));
            inserted += 4;
            usersSeeded = true;
            log.Add("User: +4 (dev logins)");
        }

        db.SaveChanges();
        return new SeedReport(inserted, usersSeeded, log.Count == 0 ? "Catalogs already up to date." : string.Join(", ", log));
    }

    private static User DevUser(string name, string email, string role, Branch? branch, string password) => new()
    {
        FullName = name,
        Email = email,
        Role = role,
        Branch = branch,
        IsActive = true,
        PasswordHash = PasswordHasher.Hash(password)
    };
}
