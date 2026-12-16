using System.ComponentModel;

namespace NTA.APPLICATION.Models;

// ============================================================================ Dashboard

/// <summary>The landing page. A card is null when the plan / branch can't see its feature.</summary>
public sealed class DashboardSummary
{
    public DashboardCard? CheckInsToday { get; init; }
    public DashboardCard? PendingLeads { get; init; }
    public DashboardCard? ActiveAthletes { get; init; }
    public DashboardCard? OpenFeedback { get; init; }
    /// <summary>Admin only (Revenue): money received this month.</summary>
    public DashboardCard? CollectedThisMonth { get; init; }
    /// <summary>Admin only (Revenue): open charges as of today.</summary>
    public DashboardCard? UnpaidBalances { get; init; }
    // Managers and Admins, from the Standard plan
    public DashboardCard? AtRisk { get; init; }
    public DashboardCard? PromotionEligible { get; init; }
    public DashboardCard? LowStock { get; init; }
    public DashboardCard? NextEvent { get; init; }
    /// <summary>The feature the Next event card opens (promotion tests or tournaments).</summary>
    public string NextEventFeature { get; init; } = "";
    /// <summary>Trial classes booked for the next 7 days (shown when a plan or role has no event cards).</summary>
    public DashboardCard? TrialsThisWeek { get; init; }
    /// <summary>System-drafted emails waiting for a person to review them.</summary>
    public DashboardCard? EmailsToReview { get; init; }
    /// <summary>The "Needs attention" list: only lines whose count is above zero.</summary>
    public List<AttentionItem> Attention { get; init; } = new();
    public List<RecentCheckInItem> RecentCheckIns { get; init; } = new();
}

/// <param name="Attention">True when the note describes something that needs action (shown in clay).</param>
/// <param name="Display">Shown instead of <paramref name="Value"/> when set (e.g. a peso amount).</param>
public sealed record DashboardCard(int Value, string Note, bool Attention, string? Display = null);

/// <summary>One line of the dashboard's "Needs attention" list: a count, what it counts, and the module that deals with it.</summary>
/// <param name="Kind">Stable key: Complaints, Emails, Stock or Overrides.</param>
/// <param name="Urgent">Shown with the clay tint (complaints waiting for an Admin).</param>
public sealed record AttentionItem(string Kind, int Count, string Text, string Feature, bool Urgent);

public sealed class RecentCheckInItem
{
    /// <summary>When it happened (UTC), for screens that show it more briefly than <see cref="Time"/>.</summary>
    [Browsable(false)] public DateTime CheckedInUtc { get; init; }
    public string Athlete { get; init; } = "";
    public string Time { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Reason if denied")] public string Reason { get; init; } = "";
}

// ============================================================================ Athlete records

public sealed class AthleteRecordFilter
{
    public string? Search { get; set; }
    public Guid? BeltRankId { get; set; }
    public string? MembershipStatus { get; set; }
    public string? Specialization { get; set; }
}

public sealed class AthleteRecordItem
{
    [Browsable(false)] public Guid AthleteId { get; init; }
    [Browsable(false)] public string Gender { get; init; } = "";

    public string Athlete { get; init; } = "";
    [DisplayName("Belt Rank")] public string BeltRank { get; init; } = "";
    public string Specialization { get; init; } = "";
    [DisplayName("Age Category")] public string AgeCategory { get; init; } = "";
    [DisplayName("Weight Category")] public string WeightCategory { get; init; } = "";
    [DisplayName("Membership Status")] public string MembershipStatus { get; init; } = "";
    /// <summary>The expiry date: the first day the membership no longer covers.</summary>
    [DisplayName("Expires")] public string ValidUntil { get; init; } = "";
    [DisplayName("Last Check-in")] public string LastCheckIn { get; init; } = "";
    /// <summary>Age and weight category in one line: "Teens · Fin" (either part alone when the other is not set).</summary>
    public string Category { get; init; } = "";
}

/// <summary>An athlete's complete record, as shown in the profile window.</summary>
public sealed class AthleteProfile
{
    public Guid AthleteId { get; init; }
    public string FullName { get; init; } = "";
    public bool CanEdit { get; init; }

    // Photo and check-in QR code
    /// <summary>The stored photo's address (null = none on record).</summary>
    public string? PhotoUrl { get; init; }
    /// <summary>A photo taken on this PC while offline, waiting for the next Sync.</summary>
    public bool PhotoPending { get; init; }
    public bool HasPhoto => PhotoUrl is not null || PhotoPending;
    /// <summary>May add a photo (any staff when there is none) or replace one (Manager+).</summary>
    public bool CanSetPhoto { get; init; }
    public bool CanRemovePhoto { get; init; }
    public bool CanReplaceQr { get; init; }

    // Personal
    public string Gender { get; init; } = "";
    public string Birthdate { get; init; } = "";
    public int Age { get; init; }
    public string Specialization { get; init; } = "";
    public string Contact { get; init; } = "";
    public string Email { get; init; } = "";
    public string Address { get; init; } = "";
    public string EmergencyContact { get; init; } = "";
    /// <summary>Empty for adults.</summary>
    public string Guardian { get; init; } = "";
    public string EmailUpdates { get; init; } = "";

    // Classification
    public string BeltRank { get; init; } = "";
    public string AgeCategory { get; init; } = "";
    public string WeightCategory { get; init; } = "";
    public string Weight { get; init; } = "";

    // Membership
    public string Plan { get; init; } = "";
    public string MembershipStatus { get; init; } = "";
    public string Enrolled { get; init; } = "";
    public string MembershipPeriod { get; init; } = "";

    // Attendance (recorded in every plan: check-ins are a Basic feature)
    public int SessionsAttended { get; init; }
    public int SessionsThisMonth { get; init; }
    public string LastCheckIn { get; init; } = "";
    public List<ProfileCheckIn> RecentCheckIns { get; init; } = new();

    // Payments (null when the plan can't see payments)
    public string? BalanceDue { get; init; }
    public string? LastPayment { get; init; }
    /// <summary>Every live payment so far, e.g. "₱4,800.00 (4 payments)".</summary>
    public string? PaidToDate { get; init; }

    // Development history: null = not included in this plan (the window says so instead).
    public List<ProfilePromotion>? Promotions { get; init; }
    public List<ProfileTournament>? Tournaments { get; init; }
    /// <summary>Sessions toward the next belt, e.g. "14/20 toward Yellow" (null when the plan doesn't track it).</summary>
    public string? PromotionProgress { get; init; }
    /// <summary>The plan tracks promotion tests: an Admin corrects a belt instead of editing it.</summary>
    public bool CanCorrectBelt { get; init; }
    public bool CanCancelMembership { get; init; }
    /// <summary>Admin: the current period's start date can be corrected.</summary>
    public bool CanCorrectDates { get; init; }
    public DateOnly? MembershipStart { get; init; }
    public Guid BeltRankId { get; init; }
    public string PlanName { get; init; } = "";
}

public sealed class ProfileCheckIn
{
    public string Date { get; init; } = "";
    public string Status { get; init; } = "";
    public string Note { get; init; } = "";
}

public sealed class ProfilePromotion
{
    public string Date { get; init; } = "";
    public string From { get; init; } = "";
    public string To { get; init; } = "";
    public string Event { get; init; } = "";
    public string Result { get; init; } = "";
    public string Sessions { get; init; } = "";
}

public sealed class ProfileTournament
{
    public string Date { get; init; } = "";
    public string Tournament { get; init; } = "";
    public string Division { get; init; } = "";
    public string Discipline { get; init; } = "";
    public string Status { get; init; } = "";
}

// ============================================================================ Operations

public sealed class OperationsQueue
{
    public List<AttendanceListItem> DeniedCheckIns { get; init; } = new();
    public List<FeedbackListItem> OpenFeedback { get; init; } = new();
}

// ============================================================================ Audit logs

public static class AuditScopes
{
    public const string Branch = "Branch";
    public const string Club = "Club-wide";
}

public sealed class AuditFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public Guid? UserId { get; set; }
    public string? Action { get; set; }
    /// <summary>AuditScopes value, or null for both.</summary>
    public string? Scope { get; set; }
    public string? Search { get; set; }
}

public sealed class AuditListItem
{
    [Browsable(false)] public DateTime TimestampUtc { get; init; }

    public string When { get; init; } = "";
    public string User { get; init; } = "";
    public string Action { get; init; } = "";
    public string Record { get; init; } = "";
    public string Details { get; init; } = "";
    public string Scope { get; init; } = "";
}

// ============================================================================ People

public sealed class StaffFilter
{
    public string? Search { get; set; }
    public string? Role { get; set; }
    /// <summary>true = active only, false = inactive only, null = all.</summary>
    public bool? Active { get; set; }
}

public sealed class StaffListItem
{
    [Browsable(false)] public Guid UserId { get; init; }
    [Browsable(false)] public bool IsActive { get; init; }
    [Browsable(false)] public bool IsSelf { get; init; }

    public string Name { get; init; } = "";
    public string Email { get; init; } = "";
    public string Role { get; init; } = "";
    [DisplayName("Signs in at")] public string HomeBranch { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Last sign-in (this PC)")] public string LastSignIn { get; init; } = "";
}

public sealed class StaffFormModel
{
    public Guid? UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Role { get; set; }
    /// <summary>Null = may sign in at any branch.</summary>
    public Guid? BranchId { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Required for a new account; ignored when editing (use Reset password).</summary>
    public string? Password { get; set; }
    public bool IsSelf { get; set; }
}

// ============================================================================ Catalog

public static class CatalogKinds
{
    public const string Plans = "Plans";
    public const string Promos = "Promos";
    public const string Fees = "Fees";
    public const string BeltRanks = "BeltRanks";
    public const string AgeCategories = "AgeCategories";
    public const string WeightCategories = "WeightCategories";
    public const string InquiryReasons = "InquiryReasons";
    /// <summary>What puts an athlete on the retention list (Standard plan and up).</summary>
    public const string RiskRules = "RiskRules";

    /// <summary>The lists of every plan. A plan with more features adds its own (CatalogService.Kinds).</summary>
    public static readonly string[] All = [Plans, Promos, Fees, BeltRanks, AgeCategories, WeightCategories, InquiryReasons];

    public static string Label(string kind) => kind switch
    {
        Plans => "Membership plans",
        Promos => "Promos",
        Fees => "Fees",
        BeltRanks => "Belt ranks",
        AgeCategories => "Age categories",
        WeightCategories => "Weight categories",
        InquiryReasons => "Inquiry reasons",
        RiskRules => "At-risk rules",
        _ => kind
    };

    /// <summary>Kinds with an IsActive switch (the rest are edited, never switched off).</summary>
    public static bool CanDeactivate(string kind) => kind is Plans or Promos or Fees or InquiryReasons or RiskRules;

    /// <summary>Fees are one fixed row per charge type and at-risk rules one per trigger: edited, not added.</summary>
    public static bool CanAdd(string kind) => kind is not (Fees or RiskRules);
}

/// <summary>One catalog entry as a grid row: Id plus the display columns of its kind.</summary>
public sealed class CatalogRow
{
    [Browsable(false)] public Guid Id { get; init; }
    [Browsable(false)] public bool IsActive { get; init; }
    [Browsable(false)] public bool IsProtected { get; init; }

    public string Name { get; init; } = "";
    [DisplayName("Details")] public string Detail1 { get; init; } = "";
    [DisplayName("")] public string Detail2 { get; init; } = "";
    public string Status { get; init; } = "";
}

/// <summary>
/// Editor model shared by every catalog kind (one dialog). Which fields apply depends on Kind:
/// Plans: Name, Amount (price), Number1 (months) · Promos: Name, Code (discount type), Amount, Date1/Date2, and the offer
/// fields (OfferKind, Eligibility, MembershipOnly, OncePerPerson; a new promo's Id is set once it is saved) ·
/// Fees: Code (charge type, fixed), Amount · BeltRanks: Name, Number1 (order), Number2 (sessions, optional) ·
/// AgeCategories: Name, Number1/Number2 (ages) · WeightCategories: Name, Amount/Amount2 (kg), Code (gender or null) ·
/// InquiryReasons: Name, Number1 (order) · RiskRules: Name, Number1 (days). BeltRanks also: Code (competition level or null).
/// </summary>
public sealed class CatalogItemModel
{
    public string Kind { get; set; } = "";
    public Guid? Id { get; set; }
    public string Name { get; set; } = "";
    public string? Code { get; set; }
    public decimal? Amount { get; set; }
    public decimal? Amount2 { get; set; }
    public int? Number1 { get; set; }
    public int? Number2 { get; set; }
    public DateOnly? Date1 { get; set; }
    public DateOnly? Date2 { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Shown read-only (e.g. the "Other" inquiry reason's name, a fee's charge type).</summary>
    public bool NameLocked { get; set; }

    // Promos only (QA round, 2026-12-16): what sort of deal it is, who may use it, and its conditions.
    /// <summary>PromoKinds code.</summary>
    public string OfferKind { get; set; } = DOMAIN.Common.PromoKinds.General;
    /// <summary>PromoEligibility code.</summary>
    public string Eligibility { get; set; } = DOMAIN.Common.PromoEligibility.Everyone;
    public bool MembershipOnly { get; set; }
    public bool OncePerPerson { get; set; }
}

// ============================================================================ Configuration

/// <summary>One automatic email in Configuration (its trigger included).</summary>
public sealed class AutomaticEmailItem
{
    [Browsable(false)] public string TemplateType { get; init; } = "";
    [Browsable(false)] public bool IsActive { get; init; }
    [Browsable(false)] public bool IsBuiltIn { get; init; }

    public string Email { get; init; } = "";
    [DisplayName("Drafted when")] public string Trigger { get; init; } = "";
    public string Status { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Wording { get; init; } = "";
}

public sealed class AutomaticEmailFormModel
{
    /// <summary>Null for a new (custom) email.</summary>
    public string? TemplateType { get; set; }
    public bool IsBuiltIn { get; set; }
    public string Name { get; set; } = "";
    /// <summary>EmailTriggerKind code (RiskRuleConfig.RuleType).</summary>
    public string? TriggerKind { get; set; }
    /// <summary>The trigger's condition in days (ignored by event kinds such as No-Show).</summary>
    public int Days { get; set; }
    public bool IsActive { get; set; } = true;
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
}

// ============================================================================ Revenue

/// <summary>What the Revenue grid shows: a breakdown, or every payment (Transactions).</summary>
public static class RevenueViews
{
    public const string ByType = "type";
    public const string ByMonth = "month";
    public const string ByDay = "day";
    public const string ByMethod = "method";
    public const string ByStaff = "staff";
    /// <summary>Event fees by the event they belong to (Standard).</summary>
    public const string ByEvent = "event";
    public const string Transactions = "transactions";
}

public sealed class RevenueFilter
{
    /// <summary>Received-at date range (inclusive); null = open-ended.</summary>
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? ChargeType { get; set; }
    public string? PaymentMethod { get; set; }
    public Guid? RecordedBy { get; set; }
    public string View { get; set; } = RevenueViews.ByType;
    /// <summary>Lab 3 consolidation (Main, Premium): branches to include; null or empty = this branch only.</summary>
    public List<Guid>? Branches { get; set; }
}

/// <summary>Totals for the filtered period plus the chosen breakdown (or transactions).</summary>
public sealed class RevenueReport
{
    /// <summary>Money received: amount due of every live payment (after discounts, voids excluded).</summary>
    public decimal Collected { get; init; }
    public int Payments { get; init; }
    /// <summary>Collected + discounts: what those charges were priced at before promos.</summary>
    public decimal ListTotal { get; init; }
    public decimal Discounts { get; init; }
    public int DiscountedPayments { get; init; }
    public decimal Voided { get; init; }
    public int VoidedPayments { get; init; }
    public int PriceChanges { get; init; }
    /// <summary>Charged minus club price over the changed charges (negative = charged less).</summary>
    public decimal PriceChangeDifference { get; init; }
    /// <summary>As of today, whatever the period: every open charge.</summary>
    public decimal UnpaidNow { get; init; }
    public int UnpaidCharges { get; init; }
    public decimal OverdueNow { get; init; }
    public int OverdueCharges { get; init; }
    /// <summary>Money given back in the period, by refund date (the payment keeps its own date).</summary>
    public decimal Refunded { get; init; }
    public int Refunds { get; init; }
    public decimal Net => Collected - Refunded;
    public string View { get; init; } = RevenueViews.ByType;
    public List<RevenueBreakdownRow> Breakdown { get; } = new();
    public List<RevenueLedgerRow> Transactions { get; } = new();
    /// <summary>True when Transactions was cut at RevenueService.TransactionLimit.</summary>
    public bool Truncated { get; set; }
}

public sealed class RevenueBreakdownRow
{
    /// <summary>Charge type and plan, month, day, payment type or staff member (header set per view).</summary>
    public string Group { get; init; } = "";
    public int Payments { get; init; }
    [DisplayName("List price")] public string ListPrice { get; init; } = "";
    public string Discounts { get; init; } = "";
    public string Collected { get; init; } = "";
    [DisplayName("Share of collected")] public string Share { get; init; } = "";
    /// <summary>Given back in the period (hidden when there are no refunds).</summary>
    public string Refunded { get; init; } = "";
    public string Net { get; init; } = "";
    [Browsable(false)] public decimal CollectedValue { get; init; }
    [Browsable(false)] public decimal RefundedValue { get; init; }
    /// <summary>The closing "Total" row.</summary>
    [Browsable(false)] public bool IsTotal { get; init; }
}

/// <summary>One payment on the Transactions view (voided ones included, marked, never counted).</summary>
public sealed class RevenueLedgerRow
{
    [Browsable(false)] public Guid PaymentId { get; init; }
    [Browsable(false)] public bool IsVoided { get; init; }
    /// <summary>Money given back (its own row, on its own date).</summary>
    [Browsable(false)] public bool IsRefund { get; init; }

    public string Received { get; init; } = "";
    public string Athlete { get; init; } = "";
    public string Charge { get; init; } = "";
    [DisplayName("List price")] public string ListPrice { get; init; } = "";
    public string Discount { get; init; } = "";
    public string Amount { get; init; } = "";
    [DisplayName("Payment type")] public string Method { get; init; } = "";
    [DisplayName("Recorded by")] public string RecordedBy { get; init; } = "";
    public string Status { get; init; } = "";
    public string Notes { get; init; } = "";
}
