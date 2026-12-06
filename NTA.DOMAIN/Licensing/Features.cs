using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Licensing;

/// <summary>
/// A lockable unit of the CRMS — one tab (or one panel set) of a module.
/// <see cref="MinimumTier"/> is only the DEFAULT used to seed Master's TierFeature table; after
/// that, the Provider Console's Library is the source of truth for what each tier unlocks.
/// </summary>
public sealed record FeatureDefinition(
    string Code,
    string Module,
    string Name,
    string Description,
    string MinimumTier,
    bool MainOnly,
    int SortOrder);

/// <summary>Sidebar modules, in menu order.</summary>
public static class FeatureModules
{
    public const string Dashboard = "Dashboard";
    public const string LeadsInquiries = "Leads & Inquiries";
    public const string Athletes = "Athletes";
    public const string PaymentsFeedback = "Payments & Feedback";
    public const string DevelopmentRetention = "Development & Retention";
    public const string BusinessManagement = "Business Management";
    public const string Reports = "Reports";

    public static readonly string[] InMenuOrder =
        [Dashboard, LeadsInquiries, Athletes, PaymentsFeedback, DevelopmentRetention, BusinessManagement, Reports];
}

/// <summary>
/// The feature catalog (accepted tier matrix, 2026-11-21). Codes are stable identifiers stored
/// in Master and checked by the services — never rename a code once released.
/// </summary>
public static class Features
{
    public const string Dashboard = "DASH.Dashboard";

    public const string Leads = "LEADS.Leads";
    public const string TrialBookings = "LEADS.Trials";
    public const string Emails = "LEADS.Emails";

    public const string Registration = "ATH.Registration";
    public const string Attendance = "ATH.Attendance";

    public const string Payments = "PAY.Payments";
    public const string Feedback = "PAY.Feedback";

    public const string AthleteRecords = "DEV.AthleteRecords";
    public const string PromotionTests = "DEV.PromotionTests";
    public const string TournamentRosters = "DEV.Tournaments";
    public const string RetentionActions = "DEV.Retention";
    public const string Inventory = "DEV.Inventory";
    /// <summary>Lab 2 revision (2026-12-03): the evidence behind the retention rules, opportunities and campaigns.</summary>
    public const string RetentionInsights = "DEV.RetentionInsights";

    public const string Operations = "BIZ.Operations";
    public const string Revenue = "BIZ.Revenue";
    public const string Catalog = "BIZ.Catalog";
    public const string Configuration = "BIZ.Configuration";
    public const string People = "BIZ.People";
    public const string AuditLogs = "BIZ.AuditLogs";
    public const string BranchManagement = "BIZ.Branches";

    public const string Reports = "RPT.Reports";
    public const string Consolidation = "RPT.Consolidation";

    private const string B = SubscriptionTiers.Basic, S = SubscriptionTiers.Standard, P = SubscriptionTiers.Premium;

    public static readonly IReadOnlyList<FeatureDefinition> All =
    [
        new(Dashboard, FeatureModules.Dashboard, "Dashboard", "Landing page with the 4 basic status cards.", B, false, 10),

        new(Leads, FeatureModules.LeadsInquiries, "Leads", "Record leads and inquiries.", B, false, 20),
        new(TrialBookings, FeatureModules.LeadsInquiries, "Trial Bookings", "Book and track free trial classes.", B, false, 21),
        new(Emails, FeatureModules.LeadsInquiries, "Emails", "Review system-drafted emails.", B, false, 22),

        new(Registration, FeatureModules.Athletes, "Registration", "Register athletes with their first membership payment.", B, false, 30),
        new(Attendance, FeatureModules.Athletes, "Attendance", "Check-ins with automatic allow / deny.", B, false, 31),

        new(Payments, FeatureModules.PaymentsFeedback, "Payments", "Charges, renewals and payments.", B, false, 40),
        new(Feedback, FeatureModules.PaymentsFeedback, "Feedback & Complaints", "Complaints, suggestions and compliments.", B, false, 41),

        new(AthleteRecords, FeatureModules.DevelopmentRetention, "Athlete Records", "Athlete profiles through their development.", B, false, 50),
        new(PromotionTests, FeatureModules.DevelopmentRetention, "Promotion Tests", "Promotion test events and belt promotion history.", S, false, 51),
        new(TournamentRosters, FeatureModules.DevelopmentRetention, "Tournament Rosters", "Tournament events, rosters and history.", S, false, 52),
        new(RetentionActions, FeatureModules.DevelopmentRetention, "At-Risk & Retention", "At-risk flags and retention actions.", S, false, 53),
        new(Inventory, FeatureModules.DevelopmentRetention, "Inventory", "Equipment stock monitoring.", S, false, 54),
        new(RetentionInsights, FeatureModules.DevelopmentRetention, "Retention Insights", "The evidence behind the retention rules, opportunities found in the data, and campaigns with measured results.", S, false, 55),

        new(Operations, FeatureModules.BusinessManagement, "Operations", "Admin queues: denied check-ins to override, complaints to resolve.", B, false, 60),
        new(Revenue, FeatureModules.BusinessManagement, "Revenue", "Money collected, discounts, voids, price changes and unpaid balances, with filters.", B, false, 61),
        new(Catalog, FeatureModules.BusinessManagement, "Catalog", "Plans, prices, promos, fees, belts, age and weight categories.", B, true, 62),
        new(Configuration, FeatureModules.BusinessManagement, "Configuration", "Risk rules and email templates.", B, true, 63),
        new(People, FeatureModules.BusinessManagement, "People", "Staff accounts.", B, true, 64),
        new(AuditLogs, FeatureModules.BusinessManagement, "Audit Logs", "Who changed what, and when.", B, false, 65),
        new(BranchManagement, FeatureModules.BusinessManagement, "Branch Management", "Add and manage branches.", P, true, 66),

        new(Reports, FeatureModules.Reports, "Reports", "KPIs, 6 graphs, PDF and Excel export.", S, false, 70),
        new(Consolidation, FeatureModules.Reports, "Branch Consolidation", "Merged reports and branch filters across all branches.", P, true, 71),
    ];

    public static FeatureDefinition? Find(string? code) => All.FirstOrDefault(f => f.Code == code);

    /// <summary>Default feature codes for a tier: every feature whose minimum tier it reaches.</summary>
    public static IEnumerable<string> DefaultCodesFor(string tier) =>
        All.Where(f => SubscriptionTiers.Rank(f.MinimumTier) <= SubscriptionTiers.Rank(tier)).Select(f => f.Code);
}
