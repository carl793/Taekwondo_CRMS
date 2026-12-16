using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;

namespace NTA.INFRASTRUCTURE.data;

/// <summary>Which branch a database belongs to (from its BranchLicense row).</summary>
public sealed record BranchIdentity(Guid BranchId, bool IsMainBranch);

/// <summary>
/// ONE branch = ONE database with this full schema, identical at every branch and in the cloud:
///   - club-wide tables (users, branch list, catalogs, configuration, tenant audit) are written
///     ONLY at the Main branch; other branches hold read-only copies refreshed on sync;
///   - day-to-day tables carry BranchId (stamped automatically) and are written only by their branch;
///   - BranchLicense says which club/branch this database is, and is never synced.
/// The tenant's single cloud database uses the same schema and holds every branch's rows.
/// Club references from day-to-day rows (users, belt ranks, plans...) are plain Guids, not
/// foreign keys, because the club rows are replicated from Main and validated in the services.
/// </summary>
public class BranchDbContext : DbContext
{
    public BranchDbContext(DbContextOptions<BranchDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// The branch this context writes for. Set by the factory for normal (stamped) contexts; the
    /// audit interceptor uses it to stamp BranchId and to enforce the single-writer rule.
    /// Null for sync contexts and before the workstation is activated.
    /// </summary>
    public BranchIdentity? Identity { get; init; }

    /// <summary>
    /// Lab 3 (decision D9): the branches whose day-to-day rows this context can see. A normal context sees only
    /// its own branch, so Main's screens never show the other branches' read-only copies; consolidated reports
    /// widen it explicitly. Null (sync contexts, the cloud, before activation) = no branch limit.
    /// </summary>
    public Guid[]? BranchScope { get; set; }

    // Club-wide (Main writes, other branches read)
    public DbSet<User> Users => Set<User>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<Promo> Promos => Set<Promo>();
    public DbSet<ChargeFee> ChargeFees => Set<ChargeFee>();
    public DbSet<BeltRank> BeltRanks => Set<BeltRank>();
    public DbSet<AgeCategory> AgeCategories => Set<AgeCategory>();
    public DbSet<WeightCategory> WeightCategories => Set<WeightCategory>();
    public DbSet<RiskRuleConfig> RiskRuleConfigs => Set<RiskRuleConfig>();
    public DbSet<EmailTemplateConfig> EmailTemplateConfigs => Set<EmailTemplateConfig>();
    public DbSet<TenantAuditLog> TenantAuditLogs => Set<TenantAuditLog>();
    public DbSet<InquiryReasonType> InquiryReasonTypes => Set<InquiryReasonType>();

    // This branch's identity and licence (local only)
    public DbSet<BranchLicense> BranchLicenses => Set<BranchLicense>();
    /// <summary>Lab 3, local-only: how far each table has been downloaded.</summary>
    public DbSet<SyncCursor> SyncCursors => Set<SyncCursor>();

    // Day-to-day (each branch writes its own)
    public DbSet<Athlete> Athletes => Set<Athlete>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<TrialSession> TrialSessions => Set<TrialSession>();
    public DbSet<EmailLog> EmailLogs => Set<EmailLog>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<Charge> Charges => Set<Charge>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<FeedbackComplaint> FeedbackComplaints => Set<FeedbackComplaint>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<BeltPromotionRecord> BeltPromotionRecords => Set<BeltPromotionRecord>();
    public DbSet<PromotionTestEvent> PromotionTestEvents => Set<PromotionTestEvent>();
    public DbSet<PromotionTestParticipant> PromotionTestParticipants => Set<PromotionTestParticipant>();
    public DbSet<TournamentEvent> TournamentEvents => Set<TournamentEvent>();
    public DbSet<TournamentRoster> TournamentRosters => Set<TournamentRoster>();
    public DbSet<RetentionFlag> RetentionFlags => Set<RetentionFlag>();
    public DbSet<RetentionAction> RetentionActions => Set<RetentionAction>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignTarget> CampaignTargets => Set<CampaignTarget>();
    public DbSet<EquipmentItem> EquipmentItems => Set<EquipmentItem>();
    public DbSet<EquipmentMovement> EquipmentMovements => Set<EquipmentMovement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ---------------------------------------------------------------- club-wide

        builder.Entity<User>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.Role).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('DeskStaff','Manager','Admin')"));

            e.HasOne(x => x.Branch)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.BranchId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Branch>(e =>
        {
            e.HasKey(x => x.BranchId);
            e.Property(x => x.BranchName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Address).HasMaxLength(500);
            e.HasIndex(x => x.BranchName).IsUnique();
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.IsMainBranch).IsUnique().HasFilter("[IsMainBranch] = 1");
        });

        builder.Entity<MembershipPlan>(e =>
        {
            e.HasKey(x => x.PlanId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Name).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_MembershipPlans_Price", "[Price] IS NULL OR [Price] >= 0");
                t.HasCheckConstraint("CK_MembershipPlans_Duration", "[DurationMonths] > 0");
            });
        });

        builder.Entity<Promo>(e =>
        {
            e.HasKey(x => x.PromoId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.DiscountType).HasMaxLength(30).IsRequired();
            e.Property(x => x.DiscountValue).HasPrecision(10, 2);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.Kind).HasMaxLength(20).IsRequired().HasDefaultValue(PromoKinds.General);
            e.Property(x => x.Eligibility).HasMaxLength(20).IsRequired().HasDefaultValue(PromoEligibility.Everyone);
            e.Property(x => x.MembershipOnly).HasDefaultValue(false);
            e.Property(x => x.OncePerPerson).HasDefaultValue(false);
            e.HasIndex(x => x.Name).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Promos_DiscountType", "[DiscountType] IN ('Percentage','FixedAmount')");
                t.HasCheckConstraint("CK_Promos_DiscountValue", "[DiscountValue] >= 0 AND ([DiscountType] <> 'Percentage' OR [DiscountValue] <= 100)");
                t.HasCheckConstraint("CK_Promos_Validity", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                t.HasCheckConstraint("CK_Promos_Eligibility", "[Eligibility] IN ('Everyone','CampaignOnly')");
            });
        });

        builder.Entity<ChargeFee>(e =>
        {
            e.HasKey(x => x.ChargeFeeId);
            e.Property(x => x.ChargeType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.ChargeType).IsUnique();
            e.ToTable(t =>
            {
                // Membership is priced by MembershipPlan, never by this table.
                t.HasCheckConstraint("CK_ChargeFees_ChargeType", "[ChargeType] IN ('WalkIn','PromotionTest','Tournament')");
                t.HasCheckConstraint("CK_ChargeFees_Amount", "[Amount] >= 0");
            });
        });

        builder.Entity<BeltRank>(e =>
        {
            e.HasKey(x => x.BeltRankId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.SortOrder).IsUnique();
            e.Property(x => x.CompetitionLevel).HasMaxLength(30);
            e.ToTable(t => t.HasCheckConstraint("CK_BeltRanks_RequiredSessions", "[RequiredSessions] IS NULL OR [RequiredSessions] >= 0"));
        });

        builder.Entity<AgeCategory>(e =>
        {
            e.HasKey(x => x.AgeCategoryId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_AgeCategories_Range", "[MinAge] >= 0 AND [MinAge] <= [MaxAge]"));
        });

        builder.Entity<WeightCategory>(e =>
        {
            e.HasKey(x => x.WeightCategoryId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.MinWeight).HasPrecision(5, 2);
            e.Property(x => x.MaxWeight).HasPrecision(5, 2);
            e.Property(x => x.Gender).HasMaxLength(10);
            // The same name may exist once per gender (and once shared). No filter: two shared
            // classes with one name must still clash.
            e.HasIndex(x => new { x.Name, x.Gender }).IsUnique().HasFilter(null);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_WeightCategories_Range", "[MinWeight] >= 0 AND [MinWeight] <= [MaxWeight]");
                t.HasCheckConstraint("CK_WeightCategories_Gender", "[Gender] IS NULL OR [Gender] IN ('Male','Female')");
            });
        });

        builder.Entity<RiskRuleConfig>(e =>
        {
            e.HasKey(x => x.RuleId);
            e.Property(x => x.RuleType).HasMaxLength(100).IsRequired();
            e.Property(x => x.ThresholdValue).HasPrecision(10, 2);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            // Not unique: each automatic email owns its trigger, and several may share a kind
            // (e.g. renewal reminders 7 days and 1 day before expiry).
            e.HasIndex(x => x.RuleType);
        });

        builder.Entity<EmailTemplateConfig>(e =>
        {
            e.HasKey(x => x.TemplateId);
            e.Property(x => x.TemplateType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(200);
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.TemplateType).IsUnique();

            e.HasOne(x => x.TriggerRule)
                .WithMany(x => x.EmailTemplates)
                .HasForeignKey(x => x.TriggerRuleId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TenantAuditLog>(e =>
        {
            e.HasKey(x => x.AuditId);
            e.Property(x => x.ActionType).HasMaxLength(50).IsRequired();
            e.Property(x => x.EntityAffected).HasMaxLength(100).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.HasIndex(x => x.Timestamp);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InquiryReasonType>(e =>
        {
            e.HasKey(x => x.InquiryReasonId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        builder.Entity<BranchLicense>(e =>
        {
            e.HasKey(x => x.BranchLicenseId);
            e.Property(x => x.CompanyCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
            e.Property(x => x.BranchName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Tier).HasMaxLength(20).IsRequired();
            e.Property(x => x.GrantedFeatures).HasMaxLength(2000).IsRequired();
            e.Property(x => x.BasicFeatures).HasMaxLength(2000).IsRequired();
            e.Property(x => x.ProtectedSyncKey).HasMaxLength(2000).IsRequired();
            // Exactly one row: this database belongs to exactly one branch.
            e.HasIndex(x => x.BranchId).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_BranchLicense_Tier", "[Tier] IN ('Basic','Standard','Premium')"));
        });

        // ---------------------------------------------------------------- day-to-day

        builder.Entity<Athlete>(e =>
        {
            e.HasKey(x => x.AthleteId);
            e.Ignore(x => x.FullName);
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Gender).HasMaxLength(10).IsRequired();
            e.Property(x => x.WeightKg).HasPrecision(5, 2);
            e.Property(x => x.Specialization).HasMaxLength(20).IsRequired();
            e.Property(x => x.ContactNumber).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(500);
            e.Property(x => x.EmergencyContact).HasMaxLength(200);
            e.Property(x => x.GuardianName).HasMaxLength(200);
            e.Property(x => x.GuardianContactNumber).HasMaxLength(30);
            e.Property(x => x.MembershipStatus).HasMaxLength(30).IsRequired();
            e.Property(x => x.PhotoUrl).HasMaxLength(500);
            e.Property(x => x.PhotoPublicId).HasMaxLength(300);
            e.Property(x => x.QrToken).HasMaxLength(40);
            e.HasIndex(x => new { x.LastName, x.FirstName });
            // A scanned code must name exactly one athlete (null until issued).
            e.HasIndex(x => x.QrToken).IsUnique().HasFilter("[QrToken] IS NOT NULL");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Athletes_Gender", "[Gender] IN ('Male','Female')");
                t.HasCheckConstraint("CK_Athletes_Specialization", "[Specialization] IN ('Sparring','Poomsae','Both')");
                t.HasCheckConstraint("CK_Athletes_Weight", "[WeightKg] > 0");
                t.HasCheckConstraint("CK_Athletes_MembershipStatus", "[MembershipStatus] IN ('Active','Expired','Suspended')");
            });
            // Guardian rule (required if under 18) is enforced in AthleteRules, not here:
            // age depends on "today", which a static constraint can't express correctly.
        });

        builder.Entity<Lead>(e =>
        {
            e.HasKey(x => x.LeadId);
            e.Ignore(x => x.FullName);
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.GuardianName).HasMaxLength(200);
            e.Property(x => x.ContactNumber).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Source).HasMaxLength(20).IsRequired();
            e.Property(x => x.InterestNotes).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.ConvertedAthleteId).IsUnique().HasFilter("[ConvertedAthleteId] IS NOT NULL");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Leads_Source", "[Source] IN ('Facebook','Instagram','Telegram','WalkIn','Other')");
                t.HasCheckConstraint("CK_Leads_Status", "[Status] IN ('New','Contacted','FollowUp','Converted','Lost')");
            });

            e.HasOne(x => x.ConvertedAthlete)
                .WithMany()
                .HasForeignKey(x => x.ConvertedAthleteId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TrialSession>(e =>
        {
            e.HasKey(x => x.TrialId);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.ScheduledAt);
            e.HasIndex(x => new { x.LeadId, x.Status });
            e.ToTable(t => t.HasCheckConstraint("CK_TrialSessions_Status",
                "[Status] IN ('Scheduled','Attended','NoShow','Rescheduled','Cancelled')"));

            e.HasOne(x => x.Lead)
                .WithMany(x => x.TrialSessions)
                .HasForeignKey(x => x.LeadId)
                .OnDelete(DeleteBehavior.Restrict);

            // A reschedule creates a new row pointing back at the one it replaced.
            e.HasOne(x => x.RescheduledFrom)
                .WithMany()
                .HasForeignKey(x => x.RescheduledFromId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EmailLog>(e =>
        {
            e.HasKey(x => x.EmailId);
            e.Property(x => x.RecipientType).HasMaxLength(10).IsRequired();
            e.Property(x => x.TemplateType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(300);
            e.Property(x => x.Body).HasMaxLength(4000);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => new { x.RecipientType, x.RecipientId });
            e.Property(x => x.ToAddress).HasMaxLength(200);
            e.Property(x => x.SourceKey).HasMaxLength(150);
            e.Property(x => x.LastError).HasMaxLength(500);
            e.Property(x => x.ProviderMessageId).HasMaxLength(200);
            // One draft per email, recipient and situation, whatever its status: two PCs signing in
            // together can't draft it twice, and a discarded draft is not drafted again.
            e.HasIndex(x => new { x.TemplateType, x.RecipientType, x.RecipientId, x.SourceKey }).IsUnique().HasFilter("[SourceKey] IS NOT NULL");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_EmailLogs_RecipientType", "[RecipientType] IN ('Lead','Athlete')");
                t.HasCheckConstraint("CK_EmailLogs_Status", "[Status] IN ('Draft-PendingReview','Approved','Sending','Sent','Failed','Discarded')");
            });
        });

        builder.Entity<AttendanceRecord>(e =>
        {
            e.HasKey(x => x.AttendanceId);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.DenialReason).HasMaxLength(500);
            e.Property(x => x.OverrideReason).HasMaxLength(500);
            e.Property(x => x.OverrideStatus).HasMaxLength(20);
            e.Property(x => x.OverrideRequestNote).HasMaxLength(250);
            e.Ignore(x => x.LetIn);
            e.HasIndex(x => new { x.AthleteId, x.CheckInDateTime });
            e.HasIndex(x => x.CheckInDateTime);
            // One let-in per athlete per day (confirmed) is enforced in AttendanceService under a day
            // lock: a unique index can't express it, because denied attempts are kept as rows too.
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_AttendanceRecords_OverrideReason",
                    "[OverrideBy] IS NULL OR NULLIF(LTRIM(RTRIM([OverrideReason])), '') IS NOT NULL");
                t.HasCheckConstraint("CK_AttendanceRecords_Status", "[Status] IN ('Allowed','Denied')");
                // Denied rows always carry a reason; an override never rewrites Status to Allowed.
                t.HasCheckConstraint("CK_AttendanceRecords_DenialReason",
                    "([Status] = 'Allowed' AND [DenialReason] IS NULL AND [OverrideBy] IS NULL) OR " +
                    "([Status] = 'Denied' AND [DenialReason] IN ('ExpiredMembership','UnpaidBalance','Both'))");
            });

            e.HasOne(x => x.Athlete)
                .WithMany(x => x.AttendanceRecords)
                .HasForeignKey(x => x.AthleteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Charge>(e =>
        {
            e.HasKey(x => x.ChargeId);
            e.Property(x => x.ChargeType).HasMaxLength(50).IsRequired();
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(10, 2).HasDefaultValue(0m);
            e.Property(x => x.StandardPrice).HasPrecision(10, 2);
            e.Property(x => x.Description).HasMaxLength(200);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.AthleteId, x.Status });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Charges_Amount", "[Amount] >= 0");
                t.HasCheckConstraint("CK_Charges_Discount", "[DiscountAmount] >= 0");
                t.HasCheckConstraint("CK_Charges_StandardPrice", "[StandardPrice] IS NULL OR [StandardPrice] >= 0");
                t.HasCheckConstraint("CK_Charges_Status", "[Status] IN ('Unpaid','Paid','Void')");
                t.HasCheckConstraint("CK_Charges_ChargeType", "[ChargeType] IN ('Membership','WalkIn','PromotionTest','Tournament')");
                t.HasCheckConstraint("CK_Charges_Period", "[PeriodStart] IS NULL OR [PeriodEnd] IS NULL OR [PeriodEnd] > [PeriodStart]");
                t.HasCheckConstraint("CK_Charges_OneEvent", "[PromotionTestId] IS NULL OR [TournamentId] IS NULL");
            });

            e.HasOne(x => x.Athlete)
                .WithMany(x => x.Charges)
                .HasForeignKey(x => x.AthleteId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PromotionTest).WithMany().HasForeignKey(x => x.PromotionTestId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Tournament).WithMany().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Payment>(e =>
        {
            e.HasKey(x => x.PaymentId);
            e.Property(x => x.AmountDue).HasPrecision(10, 2);
            e.Property(x => x.AmountTendered).HasPrecision(10, 2);
            e.Property(x => x.ChangeGiven).HasPrecision(10, 2);
            e.Property(x => x.PaymentMethod).HasMaxLength(20).IsRequired();
            e.Property(x => x.VoidReason).HasMaxLength(500);

            // "Settled by" at most one live payment; voided payments stay as history.
            e.HasIndex(x => x.ChargeId).IsUnique().HasFilter("[IsVoided] = 0 AND [IsDeleted] = 0");
            e.HasIndex(x => x.PaymentDate);   // revenue by period
            e.HasIndex(x => x.BatchId);

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Payments_PaymentMethod", "[PaymentMethod] IN ('Cash','Other')");
                t.HasCheckConstraint("CK_Payments_NoPartial", "[AmountTendered] >= [AmountDue]");
                t.HasCheckConstraint("CK_Payments_Change", "[ChangeGiven] = [AmountTendered] - [AmountDue]");
                t.HasCheckConstraint("CK_Payments_VoidReason",
                    "[IsVoided] = 0 OR NULLIF(LTRIM(RTRIM([VoidReason])), '') IS NOT NULL");
            });

            e.HasOne(x => x.Charge)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.ChargeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Refund>(e =>
        {
            e.HasKey(x => x.RefundId);
            e.Property(x => x.Kind).HasMaxLength(30).IsRequired();
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.Property(x => x.RefundMethod).HasMaxLength(20).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            // Money is given back at most once per payment.
            e.HasIndex(x => x.PaymentId).IsUnique().HasFilter("[IsDeleted] = 0");
            e.HasIndex(x => x.RefundDate);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Refunds_Kind", "[Kind] IN ('EventWithdrawal','EventCancelled','MembershipCancelled')");
                t.HasCheckConstraint("CK_Refunds_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_Refunds_Method", "[RefundMethod] IN ('Cash','Other')");
                t.HasCheckConstraint("CK_Refunds_Reason", "NULLIF(LTRIM(RTRIM([Reason])), '') IS NOT NULL");
            });

            e.HasOne(x => x.Payment)
                .WithMany(x => x.Refunds)
                .HasForeignKey(x => x.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FeedbackComplaint>(e =>
        {
            e.HasKey(x => x.FeedbackId);
            e.Property(x => x.ReviewNotes).HasMaxLength(1000);
            e.Property(x => x.Type).HasMaxLength(20).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.ResolutionNotes).HasMaxLength(2000);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.SubjectStaffId);
            // "Never about an Admin" and "only Admin resolves" need the Tenant-Shared
            // User table, so they are enforced in the application layer.
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_FeedbackComplaints_ResolutionNotes",
                    "[Status] NOT IN ('Resolved','Dismissed') OR NULLIF(LTRIM(RTRIM([ResolutionNotes])), '') IS NOT NULL");
                t.HasCheckConstraint("CK_FeedbackComplaints_Type", "[Type] IN ('Complaint','Suggestion','Compliment')");
                t.HasCheckConstraint("CK_FeedbackComplaints_Status", "[Status] IN ('Pending','UnderReview','Resolved','Dismissed')");
            });

            e.HasOne(x => x.Athlete)
                .WithMany(x => x.FeedbackFiled)
                .HasForeignKey(x => x.AthleteId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BeltPromotionRecord>(e =>
        {
            e.HasKey(x => x.PromotionId);
            e.HasIndex(x => new { x.AthleteId, x.PromotionDate });
            e.Property(x => x.IsReversed).HasDefaultValue(false);
            e.Property(x => x.ReverseReason).HasMaxLength(500);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BeltPromotionRecords_DifferentBelt", "[FromBeltRankId] <> [ToBeltRankId]");
                t.HasCheckConstraint("CK_BeltPromotionRecords_ReverseReason",
                    "[IsReversed] = 0 OR NULLIF(LTRIM(RTRIM([ReverseReason])), '') IS NOT NULL");
            });

            e.HasOne(x => x.Athlete)
                .WithMany(x => x.Promotions)
                .HasForeignKey(x => x.AthleteId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PromotionTest)
                .WithMany()
                .HasForeignKey(x => x.PromotionTestId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PromotionTestEvent>(e =>
        {
            e.HasKey(x => x.PromotionTestId);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Venue).HasMaxLength(200);
            e.Property(x => x.FeeAmount).HasPrecision(10, 2);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.HasIndex(x => x.EventDate);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PromotionTestEvents_Fee", "[FeeAmount] >= 0");
                t.HasCheckConstraint("CK_PromotionTestEvents_Status", "[Status] IN ('Open','Completed','Cancelled')");
                t.HasCheckConstraint("CK_PromotionTestEvents_CancelReason",
                    "[Status] <> 'Cancelled' OR NULLIF(LTRIM(RTRIM([CancelReason])), '') IS NOT NULL");
            });
        });

        builder.Entity<PromotionTestParticipant>(e =>
        {
            e.HasKey(x => x.ParticipantId);
            e.Property(x => x.ExceptionReason).HasMaxLength(500);
            e.Property(x => x.UnpaidReason).HasMaxLength(500);
            e.Property(x => x.Result).HasMaxLength(20).IsRequired();
            e.Property(x => x.ResultNotes).HasMaxLength(500);
            e.HasIndex(x => new { x.PromotionTestId, x.AthleteId }).IsUnique().HasFilter("[IsDeleted] = 0");
            e.HasIndex(x => x.FeeChargeId).IsUnique().HasFilter("[FeeChargeId] IS NOT NULL AND [IsDeleted] = 0");
            e.HasIndex(x => new { x.AthleteId, x.Result });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PromotionTestParticipants_Result", "[Result] IN ('Pending','Passed','Failed','Absent','Withdrawn')");
                t.HasCheckConstraint("CK_PromotionTestParticipants_Belts", "[FromBeltRankId] <> [TargetBeltRankId]");
                t.HasCheckConstraint("CK_PromotionTestParticipants_UnpaidReason",
                    "[UnpaidAllowedBy] IS NULL OR NULLIF(LTRIM(RTRIM([UnpaidReason])), '') IS NOT NULL");
            });

            e.HasOne(x => x.PromotionTest)
                .WithMany(x => x.Participants)
                .HasForeignKey(x => x.PromotionTestId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Athlete)
                .WithMany()
                .HasForeignKey(x => x.AthleteId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.FeeCharge)
                .WithMany()
                .HasForeignKey(x => x.FeeChargeId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Promotion)
                .WithMany()
                .HasForeignKey(x => x.PromotionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TournamentEvent>(e =>
        {
            e.HasKey(x => x.TournamentId);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Venue).HasMaxLength(200);
            e.Property(x => x.Organizer).HasMaxLength(200);
            e.Property(x => x.FeeAmount).HasPrecision(10, 2);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue("Open");
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.HasIndex(x => x.EventDate);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TournamentEvents_Fee", "[FeeAmount] >= 0");
                t.HasCheckConstraint("CK_TournamentEvents_Status", "[Status] IN ('Open','Submitted','Cancelled')");
                t.HasCheckConstraint("CK_TournamentEvents_CancelReason",
                    "[Status] <> 'Cancelled' OR NULLIF(LTRIM(RTRIM([CancelReason])), '') IS NOT NULL");
            });
        });

        builder.Entity<TournamentRoster>(e =>
        {
            e.HasKey(x => x.RosterId);
            e.HasIndex(x => new { x.TournamentId, x.AthleteId }).IsUnique().HasFilter("[IsDeleted] = 0");
            e.HasIndex(x => x.FeeChargeId).IsUnique().HasFilter("[FeeChargeId] IS NOT NULL AND [IsDeleted] = 0");
            e.Property(x => x.Discipline).HasMaxLength(20).IsRequired().HasDefaultValue("Sparring");
            e.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue("Listed");
            e.Property(x => x.UnpaidReason).HasMaxLength(500);
            e.Property(x => x.WeightKg).HasPrecision(5, 2);
            e.Property(x => x.Gender).HasMaxLength(10);
            e.Property(x => x.AgeCategoryName).HasMaxLength(100);
            e.Property(x => x.WeightCategoryName).HasMaxLength(100);
            e.Property(x => x.BeltRankName).HasMaxLength(100);
            e.Property(x => x.CompetitionLevel).HasMaxLength(30);
            e.Property(x => x.DivisionText).HasMaxLength(200);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TournamentRosters_Discipline", "[Discipline] IN ('Sparring','Poomsae','Both')");
                t.HasCheckConstraint("CK_TournamentRosters_Status", "[Status] IN ('Listed','Withdrawn')");
                t.HasCheckConstraint("CK_TournamentRosters_UnpaidReason",
                    "[UnpaidAllowedBy] IS NULL OR NULLIF(LTRIM(RTRIM([UnpaidReason])), '') IS NOT NULL");
            });

            e.HasOne(x => x.Tournament)
                .WithMany(x => x.Roster)
                .HasForeignKey(x => x.TournamentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Athlete)
                .WithMany(x => x.TournamentEntries)
                .HasForeignKey(x => x.AthleteId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.FeeCharge)
                .WithMany()
                .HasForeignKey(x => x.FeeChargeId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RetentionFlag>(e =>
        {
            e.HasKey(x => x.FlagId);
            e.Property(x => x.FlagReason).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.ActionNotes).HasMaxLength(2000);
            e.Property(x => x.ReasonCode).HasMaxLength(200).IsRequired().HasDefaultValue("");
            e.Property(x => x.EpisodeKey).HasMaxLength(300).IsRequired().HasDefaultValue("");
            e.Property(x => x.Outcome).HasMaxLength(30);
            e.Property(x => x.ResolutionNotes).HasMaxLength(2000);
            e.HasIndex(x => new { x.AthleteId, x.Status });
            e.HasIndex(x => x.OpenedOn);
            // One flag being watched per athlete, even when two PCs sign in together.
            e.HasIndex(x => x.AthleteId, "IX_RetentionFlags_LivePerAthlete").IsUnique()
                .HasFilter("[Status] IN ('Open','ActionTaken') AND [IsDeleted] = 0");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RetentionFlags_ActionNotes",
                    "[Status] <> 'ActionTaken' OR NULLIF(LTRIM(RTRIM([ActionNotes])), '') IS NOT NULL");
                t.HasCheckConstraint("CK_RetentionFlags_Status", "[Status] IN ('Open','ActionTaken','Resolved','Dismissed')");
                t.HasCheckConstraint("CK_RetentionFlags_ResolutionNotes",
                    "[Status] <> 'Dismissed' OR NULLIF(LTRIM(RTRIM([ResolutionNotes])), '') IS NOT NULL");
            });

            e.HasOne(x => x.Athlete)
                .WithMany(x => x.RetentionFlags)
                .HasForeignKey(x => x.AthleteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Lab 2 revision (2026-12-03): retention based on evidence
        builder.Entity<RetentionAction>(e =>
        {
            e.HasKey(x => x.ActionId);
            e.Property(x => x.ActionType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
            e.HasIndex(x => new { x.FlagId, x.ActionAt });
            e.HasIndex(x => x.AthleteId);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RetentionActions_Type", "[ActionType] IN ('Call','Message','Email','InPerson','PromoOffer','ScheduleChange','Other')");
                t.HasCheckConstraint("CK_RetentionActions_Notes", "NULLIF(LTRIM(RTRIM([Notes])), '') IS NOT NULL");
            });
            e.HasOne(x => x.Flag)
                .WithMany()
                .HasForeignKey(x => x.FlagId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Campaign>(e =>
        {
            e.HasKey(x => x.CampaignId);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Goal).HasMaxLength(20).IsRequired();
            e.Property(x => x.Basis).HasMaxLength(2000).IsRequired();
            e.Property(x => x.OpportunityCode).HasMaxLength(30);
            e.Property(x => x.Audience).HasMaxLength(10).IsRequired();
            e.Property(x => x.AudienceRule).HasMaxLength(1000);
            e.Property(x => x.AudienceText).HasMaxLength(500);
            e.Property(x => x.FindingCode).HasMaxLength(40);
            e.Property(x => x.Subject).HasMaxLength(300);
            e.Property(x => x.Body).HasMaxLength(4000);
            e.Property(x => x.MeasureDays).HasDefaultValue(30);
            e.Property(x => x.BaselineRate).HasPrecision(5, 4);
            e.Property(x => x.BaselineText).HasMaxLength(500);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.HasIndex(x => new { x.Status, x.StartDate });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Campaigns_Goal", "[Goal] IN ('Renewal','WinBack','Conversion','AtRisk','Seasonal')");
                t.HasCheckConstraint("CK_Campaigns_Status", "[Status] IN ('Draft','Active','Ended','Cancelled')");
                t.HasCheckConstraint("CK_Campaigns_Audience", "[Audience] IN ('Lead','Athlete')");
                t.HasCheckConstraint("CK_Campaigns_Dates", "[EndDate] >= [StartDate]");
                t.HasCheckConstraint("CK_Campaigns_MeasureDays", "[MeasureDays] BETWEEN 7 AND 120");
                t.HasCheckConstraint("CK_Campaigns_CancelReason",
                    "[Status] <> 'Cancelled' OR NULLIF(LTRIM(RTRIM([CancelReason])), '') IS NOT NULL");
            });
        });

        builder.Entity<CampaignTarget>(e =>
        {
            e.HasKey(x => x.TargetId);
            e.Property(x => x.RecipientType).HasMaxLength(10).IsRequired();
            e.Property(x => x.Outcome).HasMaxLength(20);
            // Each athlete or lead at most once per campaign (re-adding after removal reuses nothing: removal is a soft delete).
            e.HasIndex(x => new { x.CampaignId, x.RecipientType, x.RecipientId }).IsUnique().HasFilter("[IsDeleted] = 0");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CampaignTargets_RecipientType", "[RecipientType] IN ('Lead','Athlete')");
                t.HasCheckConstraint("CK_CampaignTargets_Outcome", "[Outcome] IS NULL OR [Outcome] IN ('Renewed','Returned','Converted','UsedPromo','NoResponse')");
            });
            e.HasOne(x => x.Campaign)
                .WithMany(x => x.Targets)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EquipmentItem>(e =>
        {
            e.HasKey(x => x.ItemId);
            e.Property(x => x.ItemName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.ItemName);
            e.ToTable(t => t.HasCheckConstraint("CK_EquipmentItems_ReorderThreshold", "[ReorderThreshold] >= 0"));
        });

        builder.Entity<EquipmentMovement>(e =>
        {
            e.HasKey(x => x.MovementId);
            e.Property(x => x.MovementType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.ItemId, x.MovementDate });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_EquipmentMovements_Type", "[MovementType] IN ('In','Discard','Adjustment','Correction')");
                t.HasCheckConstraint("CK_EquipmentMovements_Quantity", "[Quantity] <> 0");
            });

            e.HasOne(x => x.Item)
                .WithMany(x => x.Movements)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasKey(x => x.AuditId);
            e.Property(x => x.ActionType).HasMaxLength(50).IsRequired();
            e.Property(x => x.EntityAffected).HasMaxLength(100).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.HasIndex(x => x.Timestamp);
        });

        builder.Entity<SyncCursor>(e =>
        {
            e.HasKey(x => x.Entity);
            e.Property(x => x.Entity).HasMaxLength(100);
        });

        builder.ApplyGlobalConventions();
        ApplyBranchScope(builder);
    }

    /// <summary>
    /// D9: every branch-owned table gets "not deleted AND (no scope OR BranchId in scope)" as its query filter
    /// (it replaces the soft-delete-only filter). EF reads BranchScope from the context running the query.
    /// </summary>
    private void ApplyBranchScope(ModelBuilder builder)
    {
        foreach (var type in builder.Model.GetEntityTypes().Where(t => typeof(NTA.DOMAIN.Common.IBranchOwned).IsAssignableFrom(t.ClrType)).ToList())
        {
            var e = System.Linq.Expressions.Expression.Parameter(type.ClrType, "e");
            var scope = System.Linq.Expressions.Expression.Property(System.Linq.Expressions.Expression.Constant(this), nameof(BranchScope));
            var notDeleted = System.Linq.Expressions.Expression.Not(System.Linq.Expressions.Expression.Property(e, nameof(NTA.DOMAIN.Common.ISyncable.IsDeleted)));
            var noScope = System.Linq.Expressions.Expression.Equal(scope, System.Linq.Expressions.Expression.Constant(null, typeof(Guid[])));
            var inScope = System.Linq.Expressions.Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(Guid)],
                scope, System.Linq.Expressions.Expression.Property(e, nameof(NTA.DOMAIN.Common.IBranchOwned.BranchId)));
            var body = System.Linq.Expressions.Expression.AndAlso(notDeleted, System.Linq.Expressions.Expression.OrElse(noScope, inScope));
            builder.Entity(type.ClrType).HasQueryFilter(System.Linq.Expressions.Expression.Lambda(body, e));
        }
    }
}
