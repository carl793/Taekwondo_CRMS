using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class Lab2StandardTier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WeightCategories_Name",
                table: "WeightCategories");

            migrationBuilder.DropIndex(
                name: "IX_TournamentRosters_FeeChargeId",
                table: "TournamentRosters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailLogs_Status",
                table: "EmailLogs");

            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "WeightCategories",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FeeChargeId",
                table: "TournamentRosters",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<int>(
                name: "AgeAtEvent",
                table: "TournamentRosters",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgeCategoryName",
                table: "TournamentRosters",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BeltRankName",
                table: "TournamentRosters",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompetitionLevel",
                table: "TournamentRosters",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Discipline",
                table: "TournamentRosters",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Sparring");

            migrationBuilder.AddColumn<string>(
                name: "DivisionText",
                table: "TournamentRosters",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "TournamentRosters",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "TournamentRosters",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Listed");

            migrationBuilder.AddColumn<Guid>(
                name: "UnpaidAllowedBy",
                table: "TournamentRosters",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnpaidReason",
                table: "TournamentRosters",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WeightCategoryName",
                table: "TournamentRosters",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "TournamentRosters",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelReason",
                table: "TournamentEvents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CancelledBy",
                table: "TournamentEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedBy",
                table: "TournamentEvents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "FeeAmount",
                table: "TournamentEvents",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "TournamentEvents",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Organizer",
                table: "TournamentEvents",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "RegistrationDeadline",
                table: "TournamentEvents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "StartTime",
                table: "TournamentEvents",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "TournamentEvents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Open");

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "TournamentEvents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmittedBy",
                table: "TournamentEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Venue",
                table: "TournamentEvents",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "RiskRuleConfigs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "RiskRuleConfigs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ActionAt",
                table: "RetentionFlags",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EpisodeKey",
                table: "RetentionFlags",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "OpenedOn",
                table: "RetentionFlags",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                table: "RetentionFlags",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReasonCode",
                table: "RetentionFlags",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ResolutionNotes",
                table: "RetentionFlags",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAt",
                table: "RetentionFlags",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResolvedBy",
                table: "RetentionFlags",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BatchId",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewNotes",
                table: "FeedbackComplaints",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewStartedAt",
                table: "FeedbackComplaints",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewStartedBy",
                table: "FeedbackComplaints",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "EquipmentItems",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "EmailLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastError",
                table: "EmailLogs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderMessageId",
                table: "EmailLogs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SendAttempts",
                table: "EmailLogs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "SentBy",
                table: "EmailLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceKey",
                table: "EmailLogs",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ToAddress",
                table: "EmailLogs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelReason",
                table: "Charges",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CancelledBy",
                table: "Charges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "CancelledOn",
                table: "Charges",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Charges",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompetitionLevel",
                table: "BeltRanks",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReversed",
                table: "BeltPromotionRecords",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "PromotionTestId",
                table: "BeltPromotionRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReverseReason",
                table: "BeltPromotionRecords",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversedBy",
                table: "BeltPromotionRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SessionsCompleted",
                table: "BeltPromotionRecords",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PromotionTestEvents",
                columns: table => new
                {
                    PromotionTestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Venue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FeeAmount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    PaymentDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionTestEvents", x => x.PromotionTestId);
                    table.CheckConstraint("CK_PromotionTestEvents_CancelReason", "[Status] <> 'Cancelled' OR NULLIF(LTRIM(RTRIM([CancelReason])), '') IS NOT NULL");
                    table.CheckConstraint("CK_PromotionTestEvents_Fee", "[FeeAmount] >= 0");
                    table.CheckConstraint("CK_PromotionTestEvents_Status", "[Status] IN ('Open','Completed','Cancelled')");
                });

            migrationBuilder.CreateTable(
                name: "Refunds",
                columns: table => new
                {
                    RefundId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    RefundMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RefundDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RecordedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Refunds", x => x.RefundId);
                    table.CheckConstraint("CK_Refunds_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_Refunds_Kind", "[Kind] IN ('EventWithdrawal','EventCancelled','MembershipCancelled')");
                    table.CheckConstraint("CK_Refunds_Method", "[RefundMethod] IN ('Cash','Other')");
                    table.CheckConstraint("CK_Refunds_Reason", "NULLIF(LTRIM(RTRIM([Reason])), '') IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Refunds_Payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "PaymentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PromotionTestParticipants",
                columns: table => new
                {
                    ParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PromotionTestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromBeltRankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetBeltRankId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionsAtEnlist = table.Column<int>(type: "int", nullable: false),
                    RequiredAtEnlist = table.Column<int>(type: "int", nullable: true),
                    ExceptionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FeeChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UnpaidAllowedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UnpaidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Result = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ResultNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ResultBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResultAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PromotionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionTestParticipants", x => x.ParticipantId);
                    table.CheckConstraint("CK_PromotionTestParticipants_Belts", "[FromBeltRankId] <> [TargetBeltRankId]");
                    table.CheckConstraint("CK_PromotionTestParticipants_Result", "[Result] IN ('Pending','Passed','Failed','Absent','Withdrawn')");
                    table.CheckConstraint("CK_PromotionTestParticipants_UnpaidReason", "[UnpaidAllowedBy] IS NULL OR NULLIF(LTRIM(RTRIM([UnpaidReason])), '') IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_PromotionTestParticipants_Athletes_AthleteId",
                        column: x => x.AthleteId,
                        principalTable: "Athletes",
                        principalColumn: "AthleteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionTestParticipants_BeltPromotionRecords_PromotionId",
                        column: x => x.PromotionId,
                        principalTable: "BeltPromotionRecords",
                        principalColumn: "PromotionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionTestParticipants_Charges_FeeChargeId",
                        column: x => x.FeeChargeId,
                        principalTable: "Charges",
                        principalColumn: "ChargeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionTestParticipants_PromotionTestEvents_PromotionTestId",
                        column: x => x.PromotionTestId,
                        principalTable: "PromotionTestEvents",
                        principalColumn: "PromotionTestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeightCategories_Name_Gender",
                table: "WeightCategories",
                columns: new[] { "Name", "Gender" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_WeightCategories_Gender",
                table: "WeightCategories",
                sql: "[Gender] IS NULL OR [Gender] IN ('Male','Female')");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_FeeChargeId",
                table: "TournamentRosters",
                column: "FeeChargeId",
                unique: true,
                filter: "[FeeChargeId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TournamentRosters_Discipline",
                table: "TournamentRosters",
                sql: "[Discipline] IN ('Sparring','Poomsae','Both')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TournamentRosters_Status",
                table: "TournamentRosters",
                sql: "[Status] IN ('Listed','Withdrawn')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TournamentRosters_UnpaidReason",
                table: "TournamentRosters",
                sql: "[UnpaidAllowedBy] IS NULL OR NULLIF(LTRIM(RTRIM([UnpaidReason])), '') IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TournamentEvents_CancelReason",
                table: "TournamentEvents",
                sql: "[Status] <> 'Cancelled' OR NULLIF(LTRIM(RTRIM([CancelReason])), '') IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TournamentEvents_Fee",
                table: "TournamentEvents",
                sql: "[FeeAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TournamentEvents_Status",
                table: "TournamentEvents",
                sql: "[Status] IN ('Open','Submitted','Cancelled')");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionFlags_LivePerAthlete",
                table: "RetentionFlags",
                column: "AthleteId",
                unique: true,
                filter: "[Status] IN ('Open','ActionTaken') AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionFlags_OpenedOn",
                table: "RetentionFlags",
                column: "OpenedOn");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RetentionFlags_ResolutionNotes",
                table: "RetentionFlags",
                sql: "[Status] <> 'Dismissed' OR NULLIF(LTRIM(RTRIM([ResolutionNotes])), '') IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RetentionFlags_Status",
                table: "RetentionFlags",
                sql: "[Status] IN ('Open','ActionTaken','Resolved','Dismissed')");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_BatchId",
                table: "Payments",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailLogs_TemplateType_RecipientType_RecipientId_SourceKey",
                table: "EmailLogs",
                columns: new[] { "TemplateType", "RecipientType", "RecipientId", "SourceKey" },
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailLogs_Status",
                table: "EmailLogs",
                sql: "[Status] IN ('Draft-PendingReview','Approved','Sending','Sent','Failed','Discarded')");

            migrationBuilder.CreateIndex(
                name: "IX_BeltPromotionRecords_PromotionTestId",
                table: "BeltPromotionRecords",
                column: "PromotionTestId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BeltPromotionRecords_ReverseReason",
                table: "BeltPromotionRecords",
                sql: "[IsReversed] = 0 OR NULLIF(LTRIM(RTRIM([ReverseReason])), '') IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestEvents_BranchId",
                table: "PromotionTestEvents",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestEvents_EventDate",
                table: "PromotionTestEvents",
                column: "EventDate");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestEvents_SyncedAt_UpdatedAt",
                table: "PromotionTestEvents",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestParticipants_AthleteId_Result",
                table: "PromotionTestParticipants",
                columns: new[] { "AthleteId", "Result" });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestParticipants_BranchId",
                table: "PromotionTestParticipants",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestParticipants_FeeChargeId",
                table: "PromotionTestParticipants",
                column: "FeeChargeId",
                unique: true,
                filter: "[FeeChargeId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestParticipants_PromotionId",
                table: "PromotionTestParticipants",
                column: "PromotionId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestParticipants_PromotionTestId_AthleteId",
                table: "PromotionTestParticipants",
                columns: new[] { "PromotionTestId", "AthleteId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionTestParticipants_SyncedAt_UpdatedAt",
                table: "PromotionTestParticipants",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_BranchId",
                table: "Refunds",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_PaymentId",
                table: "Refunds",
                column: "PaymentId",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_RefundDate",
                table: "Refunds",
                column: "RefundDate");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_SyncedAt_UpdatedAt",
                table: "Refunds",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_BeltPromotionRecords_PromotionTestEvents_PromotionTestId",
                table: "BeltPromotionRecords",
                column: "PromotionTestId",
                principalTable: "PromotionTestEvents",
                principalColumn: "PromotionTestId",
                onDelete: ReferentialAction.Restrict);

            // Starting competition levels for the seeded belts (confirmed by Angga, 2026-11-24). By name,
            // only where empty, and UpdatedAt untouched: it runs the same on local and cloud databases.
            // A renamed belt stays empty; an Admin sets it in the Catalog.
            migrationBuilder.Sql("""
                UPDATE BeltRanks SET CompetitionLevel =
                    CASE WHEN Name IN ('White', 'Yellow') THEN 'Novice'
                         WHEN Name IN ('Orange', 'Green', 'Blue') THEN 'Intermediate'
                         WHEN Name IN ('Brown', 'Red', 'Black') THEN 'Advanced' END
                WHERE CompetitionLevel IS NULL
                  AND Name IN ('White', 'Yellow', 'Orange', 'Green', 'Blue', 'Brown', 'Red', 'Black');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BeltPromotionRecords_PromotionTestEvents_PromotionTestId",
                table: "BeltPromotionRecords");

            migrationBuilder.DropTable(
                name: "PromotionTestParticipants");

            migrationBuilder.DropTable(
                name: "Refunds");

            migrationBuilder.DropTable(
                name: "PromotionTestEvents");

            migrationBuilder.DropIndex(
                name: "IX_WeightCategories_Name_Gender",
                table: "WeightCategories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WeightCategories_Gender",
                table: "WeightCategories");

            migrationBuilder.DropIndex(
                name: "IX_TournamentRosters_FeeChargeId",
                table: "TournamentRosters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TournamentRosters_Discipline",
                table: "TournamentRosters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TournamentRosters_Status",
                table: "TournamentRosters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TournamentRosters_UnpaidReason",
                table: "TournamentRosters");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TournamentEvents_CancelReason",
                table: "TournamentEvents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TournamentEvents_Fee",
                table: "TournamentEvents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TournamentEvents_Status",
                table: "TournamentEvents");

            migrationBuilder.DropIndex(
                name: "IX_RetentionFlags_LivePerAthlete",
                table: "RetentionFlags");

            migrationBuilder.DropIndex(
                name: "IX_RetentionFlags_OpenedOn",
                table: "RetentionFlags");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RetentionFlags_ResolutionNotes",
                table: "RetentionFlags");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RetentionFlags_Status",
                table: "RetentionFlags");

            migrationBuilder.DropIndex(
                name: "IX_Payments_BatchId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_EmailLogs_TemplateType_RecipientType_RecipientId_SourceKey",
                table: "EmailLogs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailLogs_Status",
                table: "EmailLogs");

            migrationBuilder.DropIndex(
                name: "IX_BeltPromotionRecords_PromotionTestId",
                table: "BeltPromotionRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BeltPromotionRecords_ReverseReason",
                table: "BeltPromotionRecords");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "WeightCategories");

            migrationBuilder.DropColumn(
                name: "AgeAtEvent",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "AgeCategoryName",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "BeltRankName",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "CompetitionLevel",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "Discipline",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "DivisionText",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "UnpaidAllowedBy",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "UnpaidReason",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "WeightCategoryName",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "TournamentRosters");

            migrationBuilder.DropColumn(
                name: "CancelReason",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "CancelledBy",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "FeeAmount",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "Organizer",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "RegistrationDeadline",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "SubmittedBy",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "Venue",
                table: "TournamentEvents");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "RiskRuleConfigs");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "RiskRuleConfigs");

            migrationBuilder.DropColumn(
                name: "ActionAt",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "EpisodeKey",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "OpenedOn",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "ReasonCode",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "ResolutionNotes",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "ResolvedBy",
                table: "RetentionFlags");

            migrationBuilder.DropColumn(
                name: "BatchId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReviewNotes",
                table: "FeedbackComplaints");

            migrationBuilder.DropColumn(
                name: "ReviewStartedAt",
                table: "FeedbackComplaints");

            migrationBuilder.DropColumn(
                name: "ReviewStartedBy",
                table: "FeedbackComplaints");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "EquipmentItems");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "LastError",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "ProviderMessageId",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "SendAttempts",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "SentBy",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "SourceKey",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "ToAddress",
                table: "EmailLogs");

            migrationBuilder.DropColumn(
                name: "CancelReason",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "CancelledBy",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "CancelledOn",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "CompetitionLevel",
                table: "BeltRanks");

            migrationBuilder.DropColumn(
                name: "IsReversed",
                table: "BeltPromotionRecords");

            migrationBuilder.DropColumn(
                name: "PromotionTestId",
                table: "BeltPromotionRecords");

            migrationBuilder.DropColumn(
                name: "ReverseReason",
                table: "BeltPromotionRecords");

            migrationBuilder.DropColumn(
                name: "ReversedBy",
                table: "BeltPromotionRecords");

            migrationBuilder.DropColumn(
                name: "SessionsCompleted",
                table: "BeltPromotionRecords");

            migrationBuilder.AlterColumn<Guid>(
                name: "FeeChargeId",
                table: "TournamentRosters",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeightCategories_Name",
                table: "WeightCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRosters_FeeChargeId",
                table: "TournamentRosters",
                column: "FeeChargeId",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailLogs_Status",
                table: "EmailLogs",
                sql: "[Status] IN ('Draft-PendingReview','Approved','Sent','Discarded')");
        }
    }
}
