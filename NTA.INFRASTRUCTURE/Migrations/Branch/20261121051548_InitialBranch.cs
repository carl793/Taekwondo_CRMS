using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class InitialBranch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgeCategories",
                columns: table => new
                {
                    AgeCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MinAge = table.Column<int>(type: "int", nullable: false),
                    MaxAge = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgeCategories", x => x.AgeCategoryId);
                    table.CheckConstraint("CK_AgeCategories_Range", "[MinAge] >= 0 AND [MinAge] <= [MaxAge]");
                });

            migrationBuilder.CreateTable(
                name: "Athletes",
                columns: table => new
                {
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Birthdate = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    WeightKg = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Specialization = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContactNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EmergencyContact = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GuardianName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GuardianContactNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EmailOptIn = table.Column<bool>(type: "bit", nullable: false),
                    BeltRankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WeightCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AgeCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MembershipPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EnrollmentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MembershipStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    MembershipExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    MembershipStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LastPromotionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Athletes", x => x.AthleteId);
                    table.CheckConstraint("CK_Athletes_Gender", "[Gender] IN ('Male','Female')");
                    table.CheckConstraint("CK_Athletes_MembershipStatus", "[MembershipStatus] IN ('Active','Expired','Suspended')");
                    table.CheckConstraint("CK_Athletes_Specialization", "[Specialization] IN ('Sparring','Poomsae','Both')");
                    table.CheckConstraint("CK_Athletes_Weight", "[WeightKg] > 0");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    AuditId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityAffected = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.AuditId);
                });

            migrationBuilder.CreateTable(
                name: "BeltRanks",
                columns: table => new
                {
                    BeltRankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    RequiredSessions = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BeltRanks", x => x.BeltRankId);
                    table.CheckConstraint("CK_BeltRanks_RequiredSessions", "[RequiredSessions] IS NULL OR [RequiredSessions] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Branches",
                columns: table => new
                {
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsMainBranch = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branches", x => x.BranchId);
                });

            migrationBuilder.CreateTable(
                name: "BranchLicenses",
                columns: table => new
                {
                    BranchLicenseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsMainBranch = table.Column<bool>(type: "bit", nullable: false),
                    Tier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SubscriptionEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsSuspended = table.Column<bool>(type: "bit", nullable: false),
                    GrantedFeatures = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    BasicFeatures = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    MaxBranches = table.Column<int>(type: "int", nullable: true),
                    ProtectedSyncKey = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ActivatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RefreshedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchLicenses", x => x.BranchLicenseId);
                    table.CheckConstraint("CK_BranchLicense_Tier", "[Tier] IN ('Basic','Standard','Premium')");
                });

            migrationBuilder.CreateTable(
                name: "ChargeFees",
                columns: table => new
                {
                    ChargeFeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChargeType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChargeFees", x => x.ChargeFeeId);
                    table.CheckConstraint("CK_ChargeFees_Amount", "[Amount] >= 0");
                    table.CheckConstraint("CK_ChargeFees_ChargeType", "[ChargeType] IN ('WalkIn','PromotionTest','Tournament')");
                });

            migrationBuilder.CreateTable(
                name: "EmailLogs",
                columns: table => new
                {
                    EmailId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RecipientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ReviewedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailLogs", x => x.EmailId);
                    table.CheckConstraint("CK_EmailLogs_RecipientType", "[RecipientType] IN ('Lead','Athlete')");
                    table.CheckConstraint("CK_EmailLogs_Status", "[Status] IN ('Draft-PendingReview','Approved','Sent','Discarded')");
                });

            migrationBuilder.CreateTable(
                name: "EquipmentItems",
                columns: table => new
                {
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReorderThreshold = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentItems", x => x.ItemId);
                    table.CheckConstraint("CK_EquipmentItems_ReorderThreshold", "[ReorderThreshold] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "InquiryReasonTypes",
                columns: table => new
                {
                    InquiryReasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryReasonTypes", x => x.InquiryReasonId);
                });

            migrationBuilder.CreateTable(
                name: "MembershipPlans",
                columns: table => new
                {
                    PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    DurationMonths = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MembershipPlans", x => x.PlanId);
                    table.CheckConstraint("CK_MembershipPlans_Duration", "[DurationMonths] > 0");
                    table.CheckConstraint("CK_MembershipPlans_Price", "[Price] IS NULL OR [Price] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Promos",
                columns: table => new
                {
                    PromoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DiscountType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DiscountValue = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Promos", x => x.PromoId);
                    table.CheckConstraint("CK_Promos_DiscountType", "[DiscountType] IN ('Percentage','FixedAmount')");
                    table.CheckConstraint("CK_Promos_DiscountValue", "[DiscountValue] >= 0 AND ([DiscountType] <> 'Percentage' OR [DiscountValue] <= 100)");
                    table.CheckConstraint("CK_Promos_Validity", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
                });

            migrationBuilder.CreateTable(
                name: "RiskRuleConfigs",
                columns: table => new
                {
                    RuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ThresholdValue = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RiskRuleConfigs", x => x.RuleId);
                });

            migrationBuilder.CreateTable(
                name: "TournamentEvents",
                columns: table => new
                {
                    TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentEvents", x => x.TournamentId);
                });

            migrationBuilder.CreateTable(
                name: "WeightCategories",
                columns: table => new
                {
                    WeightCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MinWeight = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxWeight = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeightCategories", x => x.WeightCategoryId);
                    table.CheckConstraint("CK_WeightCategories_Range", "[MinWeight] >= 0 AND [MinWeight] <= [MaxWeight]");
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    AttendanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DenialReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OverrideBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OverrideReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => x.AttendanceId);
                    table.CheckConstraint("CK_AttendanceRecords_DenialReason", "([Status] = 'Allowed' AND [DenialReason] IS NULL AND [OverrideBy] IS NULL) OR ([Status] = 'Denied' AND [DenialReason] IN ('ExpiredMembership','UnpaidBalance','Both'))");
                    table.CheckConstraint("CK_AttendanceRecords_OverrideReason", "[OverrideBy] IS NULL OR NULLIF(LTRIM(RTRIM([OverrideReason])), '') IS NOT NULL");
                    table.CheckConstraint("CK_AttendanceRecords_Status", "[Status] IN ('Allowed','Denied')");
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BeltPromotionRecords",
                columns: table => new
                {
                    PromotionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromBeltRankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToBeltRankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PromotionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BeltPromotionRecords", x => x.PromotionId);
                    table.CheckConstraint("CK_BeltPromotionRecords_DifferentBelt", "[FromBeltRankId] <> [ToBeltRankId]");
                    table.ForeignKey(
                        name: "FK_BeltPromotionRecords_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Charges",
                columns: table => new
                {
                    ChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChargeType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PromoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DiscountAmount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Charges", x => x.ChargeId);
                    table.CheckConstraint("CK_Charges_Amount", "[Amount] >= 0");
                    table.CheckConstraint("CK_Charges_ChargeType", "[ChargeType] IN ('Membership','WalkIn','PromotionTest','Tournament')");
                    table.CheckConstraint("CK_Charges_Discount", "[DiscountAmount] >= 0");
                    table.CheckConstraint("CK_Charges_Status", "[Status] IN ('Unpaid','Paid','Void')");
                    table.ForeignKey(
                        name: "FK_Charges_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackComplaints",
                columns: table => new
                {
                    FeedbackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectStaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RecordedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResolvedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackComplaints", x => x.FeedbackId);
                    table.CheckConstraint("CK_FeedbackComplaints_ResolutionNotes", "[Status] NOT IN ('Resolved','Dismissed') OR NULLIF(LTRIM(RTRIM([ResolutionNotes])), '') IS NOT NULL");
                    table.CheckConstraint("CK_FeedbackComplaints_Status", "[Status] IN ('Pending','UnderReview','Resolved','Dismissed')");
                    table.CheckConstraint("CK_FeedbackComplaints_Type", "[Type] IN ('Complaint','Suggestion','Compliment')");
                    table.ForeignKey(
                        name: "FK_FeedbackComplaints_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Leads",
                columns: table => new
                {
                    LeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GuardianName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContactNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    InquiryReasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InterestNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AssignedTo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConvertedAthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leads", x => x.LeadId);
                    table.CheckConstraint("CK_Leads_Source", "[Source] IN ('Facebook','Instagram','Telegram','WalkIn','Other')");
                    table.CheckConstraint("CK_Leads_Status", "[Status] IN ('New','Contacted','FollowUp','Converted','Lost')");
                    table.ForeignKey(
                        name: "FK_Leads_Athletes_ConvertedAthleteId",
                        column: x => x.ConvertedAthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RetentionFlags",
                columns: table => new
                {
                    FlagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FlagReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ActionBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionFlags", x => x.FlagId);
                    table.CheckConstraint("CK_RetentionFlags_ActionNotes", "[Status] <> 'ActionTaken' OR NULLIF(LTRIM(RTRIM([ActionNotes])), '') IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_RetentionFlags_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_Users_Role", "[Role] IN ('DeskStaff','Manager','Admin')");
                    table.ForeignKey(
                        name: "FK_Users_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EquipmentMovements",
                columns: table => new
                {
                    MovementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovementType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MovementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentMovements", x => x.MovementId);
                    table.CheckConstraint("CK_EquipmentMovements_Quantity", "[Quantity] <> 0");
                    table.CheckConstraint("CK_EquipmentMovements_Type", "[MovementType] IN ('In','Discard','Adjustment','Correction')");
                    table.ForeignKey(
                        name: "FK_EquipmentMovements_EquipmentItems_ItemId",
                        column: x => x.ItemId,
                        principalTable: "EquipmentItems",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmailTemplateConfigs",
                columns: table => new
                {
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TriggerRuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailTemplateConfigs", x => x.TemplateId);
                    table.ForeignKey(
                        name: "FK_EmailTemplateConfigs_RiskRuleConfigs_TriggerRuleId",
                        column: x => x.TriggerRuleId,
                        principalTable: "RiskRuleConfigs",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AmountDue = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    AmountTendered = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    ChangeGiven = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VoidedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.PaymentId);
                    table.CheckConstraint("CK_Payments_Change", "[ChangeGiven] = [AmountTendered] - [AmountDue]");
                    table.CheckConstraint("CK_Payments_NoPartial", "[AmountTendered] >= [AmountDue]");
                    table.CheckConstraint("CK_Payments_PaymentMethod", "[PaymentMethod] IN ('Cash','Other')");
                    table.CheckConstraint("CK_Payments_VoidReason", "[IsVoided] = 0 OR NULLIF(LTRIM(RTRIM([VoidReason])), '') IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Payments_Charges_ChargeId",
                        column: x => x.ChargeId,
                        principalTable: "Charges",
                        principalColumn: "ChargeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TournamentRosters",
                columns: table => new
                {
                    RosterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeeChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentRosters", x => x.RosterId);
                    table.ForeignKey(
                        name: "FK_TournamentRosters_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentRosters_Charges_FeeChargeId",
                        column: x => x.FeeChargeId,
                        principalTable: "Charges",
                        principalColumn: "ChargeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentRosters_TournamentEvents_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "TournamentEvents",
                        principalColumn: "TournamentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TrialSessions",
                columns: table => new
                {
                    TrialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScheduledAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BookedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RescheduledFromId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrialSessions", x => x.TrialId);
                    table.CheckConstraint("CK_TrialSessions_Status", "[Status] IN ('Scheduled','Attended','NoShow','Rescheduled','Cancelled')");
                    table.ForeignKey(
                        name: "FK_TrialSessions_Leads_LeadId",
                        column: x => x.LeadId,
                        principalTable: "Leads",
                        principalColumn: "LeadId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TrialSessions_TrialSessions_RescheduledFromId",
                        column: x => x.RescheduledFromId,
                        principalTable: "TrialSessions",
                        principalColumn: "TrialId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TenantAuditLogs",
                columns: table => new
                {
                    AuditId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityAffected = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantAuditLogs", x => x.AuditId);
                    table.ForeignKey(
                        name: "FK_TenantAuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgeCategories_Name",
                table: "AgeCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgeCategories_SyncedAt_UpdatedAt",
                table: "AgeCategories",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Athletes_BranchId",
                table: "Athletes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Athletes_LastName_FirstName",
                table: "Athletes",
                columns: new[] { "LastName", "FirstName" });

            migrationBuilder.CreateIndex(
                name: "IX_Athletes_SyncedAt_UpdatedAt",
                table: "Athletes",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_AthleteId_CheckInDateTime",
                table: "AttendanceRecords",
                columns: new[] { "AthleteId", "CheckInDateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_BranchId",
                table: "AttendanceRecords",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_CheckInDateTime",
                table: "AttendanceRecords",
                column: "CheckInDateTime");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_SyncedAt_UpdatedAt",
                table: "AttendanceRecords",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_BranchId",
                table: "AuditLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_SyncedAt_UpdatedAt",
                table: "AuditLogs",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_BeltPromotionRecords_AthleteId_PromotionDate",
                table: "BeltPromotionRecords",
                columns: new[] { "AthleteId", "PromotionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BeltPromotionRecords_BranchId",
                table: "BeltPromotionRecords",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_BeltPromotionRecords_SyncedAt_UpdatedAt",
                table: "BeltPromotionRecords",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BeltRanks_Name",
                table: "BeltRanks",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BeltRanks_SortOrder",
                table: "BeltRanks",
                column: "SortOrder",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BeltRanks_SyncedAt_UpdatedAt",
                table: "BeltRanks",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Branches_BranchName",
                table: "Branches",
                column: "BranchName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Branches_IsMainBranch",
                table: "Branches",
                column: "IsMainBranch",
                unique: true,
                filter: "[IsMainBranch] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_SyncedAt_UpdatedAt",
                table: "Branches",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BranchLicenses_BranchId",
                table: "BranchLicenses",
                column: "BranchId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChargeFees_ChargeType",
                table: "ChargeFees",
                column: "ChargeType",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChargeFees_SyncedAt_UpdatedAt",
                table: "ChargeFees",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Charges_AthleteId_Status",
                table: "Charges",
                columns: new[] { "AthleteId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Charges_BranchId",
                table: "Charges",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_SyncedAt_UpdatedAt",
                table: "Charges",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailLogs_BranchId",
                table: "EmailLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailLogs_RecipientType_RecipientId",
                table: "EmailLogs",
                columns: new[] { "RecipientType", "RecipientId" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailLogs_Status",
                table: "EmailLogs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_EmailLogs_SyncedAt_UpdatedAt",
                table: "EmailLogs",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplateConfigs_SyncedAt_UpdatedAt",
                table: "EmailTemplateConfigs",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplateConfigs_TemplateType",
                table: "EmailTemplateConfigs",
                column: "TemplateType",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailTemplateConfigs_TriggerRuleId",
                table: "EmailTemplateConfigs",
                column: "TriggerRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentItems_BranchId",
                table: "EquipmentItems",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentItems_ItemName",
                table: "EquipmentItems",
                column: "ItemName");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentItems_SyncedAt_UpdatedAt",
                table: "EquipmentItems",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMovements_BranchId",
                table: "EquipmentMovements",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMovements_ItemId_MovementDate",
                table: "EquipmentMovements",
                columns: new[] { "ItemId", "MovementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMovements_SyncedAt_UpdatedAt",
                table: "EquipmentMovements",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackComplaints_AthleteId",
                table: "FeedbackComplaints",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackComplaints_BranchId",
                table: "FeedbackComplaints",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackComplaints_Status",
                table: "FeedbackComplaints",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackComplaints_SubjectStaffId",
                table: "FeedbackComplaints",
                column: "SubjectStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackComplaints_SyncedAt_UpdatedAt",
                table: "FeedbackComplaints",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InquiryReasonTypes_Name",
                table: "InquiryReasonTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InquiryReasonTypes_SyncedAt_UpdatedAt",
                table: "InquiryReasonTypes",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_BranchId",
                table: "Leads",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_ConvertedAthleteId",
                table: "Leads",
                column: "ConvertedAthleteId",
                unique: true,
                filter: "[ConvertedAthleteId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_Status",
                table: "Leads",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_SyncedAt_UpdatedAt",
                table: "Leads",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MembershipPlans_Name",
                table: "MembershipPlans",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MembershipPlans_SyncedAt_UpdatedAt",
                table: "MembershipPlans",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_BranchId",
                table: "Payments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ChargeId",
                table: "Payments",
                column: "ChargeId",
                unique: true,
                filter: "[IsVoided] = 0 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_SyncedAt_UpdatedAt",
                table: "Payments",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Promos_Name",
                table: "Promos",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Promos_SyncedAt_UpdatedAt",
                table: "Promos",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionFlags_AthleteId_Status",
                table: "RetentionFlags",
                columns: new[] { "AthleteId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionFlags_BranchId",
                table: "RetentionFlags",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionFlags_SyncedAt_UpdatedAt",
                table: "RetentionFlags",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RiskRuleConfigs_RuleType",
                table: "RiskRuleConfigs",
                column: "RuleType",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RiskRuleConfigs_SyncedAt_UpdatedAt",
                table: "RiskRuleConfigs",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TenantAuditLogs_SyncedAt_UpdatedAt",
                table: "TenantAuditLogs",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TenantAuditLogs_Timestamp",
                table: "TenantAuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_TenantAuditLogs_UserId",
                table: "TenantAuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentEvents_BranchId",
                table: "TournamentEvents",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentEvents_EventDate",
                table: "TournamentEvents",
                column: "EventDate");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentEvents_SyncedAt_UpdatedAt",
                table: "TournamentEvents",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_AthleteId",
                table: "TournamentRosters",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_BranchId",
                table: "TournamentRosters",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_FeeChargeId",
                table: "TournamentRosters",
                column: "FeeChargeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_SyncedAt_UpdatedAt",
                table: "TournamentRosters",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_TournamentId_AthleteId",
                table: "TournamentRosters",
                columns: new[] { "TournamentId", "AthleteId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TrialSessions_BranchId",
                table: "TrialSessions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_TrialSessions_LeadId_Status",
                table: "TrialSessions",
                columns: new[] { "LeadId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_TrialSessions_RescheduledFromId",
                table: "TrialSessions",
                column: "RescheduledFromId");

            migrationBuilder.CreateIndex(
                name: "IX_TrialSessions_ScheduledAt",
                table: "TrialSessions",
                column: "ScheduledAt");

            migrationBuilder.CreateIndex(
                name: "IX_TrialSessions_SyncedAt_UpdatedAt",
                table: "TrialSessions",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_BranchId",
                table: "Users",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_SyncedAt_UpdatedAt",
                table: "Users",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WeightCategories_Name",
                table: "WeightCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeightCategories_SyncedAt_UpdatedAt",
                table: "WeightCategories",
                columns: new[] { "SyncedAt", "UpdatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgeCategories");

            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "BeltPromotionRecords");

            migrationBuilder.DropTable(
                name: "BeltRanks");

            migrationBuilder.DropTable(
                name: "BranchLicenses");

            migrationBuilder.DropTable(
                name: "ChargeFees");

            migrationBuilder.DropTable(
                name: "EmailLogs");

            migrationBuilder.DropTable(
                name: "EmailTemplateConfigs");

            migrationBuilder.DropTable(
                name: "EquipmentMovements");

            migrationBuilder.DropTable(
                name: "FeedbackComplaints");

            migrationBuilder.DropTable(
                name: "InquiryReasonTypes");

            migrationBuilder.DropTable(
                name: "MembershipPlans");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "Promos");

            migrationBuilder.DropTable(
                name: "RetentionFlags");

            migrationBuilder.DropTable(
                name: "TenantAuditLogs");

            migrationBuilder.DropTable(
                name: "TournamentRosters");

            migrationBuilder.DropTable(
                name: "TrialSessions");

            migrationBuilder.DropTable(
                name: "WeightCategories");

            migrationBuilder.DropTable(
                name: "RiskRuleConfigs");

            migrationBuilder.DropTable(
                name: "EquipmentItems");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Charges");

            migrationBuilder.DropTable(
                name: "TournamentEvents");

            migrationBuilder.DropTable(
                name: "Leads");

            migrationBuilder.DropTable(
                name: "Branches");

            migrationBuilder.DropTable(
                name: "Athletes");
        }
    }
}
