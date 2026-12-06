using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class RetentionIntelligence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Campaigns",
                columns: table => new
                {
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Basis = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OpportunityCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Audience = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PromoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MeasureDays = table.Column<int>(type: "int", nullable: false, defaultValue: 30),
                    HoldOut = table.Column<bool>(type: "bit", nullable: false),
                    BaselineRate = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    BaselineText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaigns", x => x.CampaignId);
                    table.CheckConstraint("CK_Campaigns_Audience", "[Audience] IN ('Lead','Athlete')");
                    table.CheckConstraint("CK_Campaigns_CancelReason", "[Status] <> 'Cancelled' OR NULLIF(LTRIM(RTRIM([CancelReason])), '') IS NOT NULL");
                    table.CheckConstraint("CK_Campaigns_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_Campaigns_Goal", "[Goal] IN ('Renewal','WinBack','Conversion','AtRisk','Seasonal')");
                    table.CheckConstraint("CK_Campaigns_MeasureDays", "[MeasureDays] BETWEEN 7 AND 120");
                    table.CheckConstraint("CK_Campaigns_Status", "[Status] IN ('Draft','Active','Ended','Cancelled')");
                });

            migrationBuilder.CreateTable(
                name: "RetentionActions",
                columns: table => new
                {
                    ActionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FlagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AthleteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ActionAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActionBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetentionActions", x => x.ActionId);
                    table.CheckConstraint("CK_RetentionActions_Notes", "NULLIF(LTRIM(RTRIM([Notes])), '') IS NOT NULL");
                    table.CheckConstraint("CK_RetentionActions_Type", "[ActionType] IN ('Call','Message','Email','InPerson','PromoOffer','ScheduleChange','Other')");
                    table.ForeignKey(
                        name: "FK_RetentionActions_RetentionFlags_FlagId",
                        column: x => x.FlagId,
                        principalTable: "RetentionFlags",
                        principalColumn: "FlagId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CampaignTargets",
                columns: table => new
                {
                    TargetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RecipientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InHoldOut = table.Column<bool>(type: "bit", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    OutcomeOn = table.Column<DateOnly>(type: "date", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignTargets", x => x.TargetId);
                    table.CheckConstraint("CK_CampaignTargets_Outcome", "[Outcome] IS NULL OR [Outcome] IN ('Renewed','Returned','Converted','UsedPromo','NoResponse')");
                    table.CheckConstraint("CK_CampaignTargets_RecipientType", "[RecipientType] IN ('Lead','Athlete')");
                    table.ForeignKey(
                        name: "FK_CampaignTargets_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "CampaignId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_BranchId",
                table: "Campaigns",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_Status_StartDate",
                table: "Campaigns",
                columns: new[] { "Status", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_SyncedAt_UpdatedAt",
                table: "Campaigns",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_BranchId",
                table: "CampaignTargets",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_CampaignId_RecipientType_RecipientId",
                table: "CampaignTargets",
                columns: new[] { "CampaignId", "RecipientType", "RecipientId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_SyncedAt_UpdatedAt",
                table: "CampaignTargets",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_AthleteId",
                table: "RetentionActions",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_BranchId",
                table: "RetentionActions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_FlagId_ActionAt",
                table: "RetentionActions",
                columns: new[] { "FlagId", "ActionAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RetentionActions_SyncedAt_UpdatedAt",
                table: "RetentionActions",
                columns: new[] { "SyncedAt", "UpdatedAt" });

            // Backfill: each flag's existing action notes become one action of type "Other". The flag's own id is
            // reused as the action id, so the local and the cloud database (both run this migration) produce the
            // same row and the next sync push matches it instead of adding a duplicate.
            migrationBuilder.Sql(@"
INSERT INTO RetentionActions (ActionId, FlagId, AthleteId, ActionType, Notes, ActionAt, ActionBy, CampaignId, BranchId, CreatedAt, UpdatedAt, IsDeleted, SyncedAt)
SELECT f.FlagId, f.FlagId, f.AthleteId, 'Other', LEFT(f.ActionNotes, 1000), f.ActionAt, f.ActionBy, NULL, f.BranchId, f.ActionAt, f.ActionAt, 0, NULL
FROM RetentionFlags f
WHERE f.ActionAt IS NOT NULL AND f.ActionBy IS NOT NULL AND NULLIF(LTRIM(RTRIM(f.ActionNotes)), '') IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM RetentionActions a WHERE a.ActionId = f.FlagId);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampaignTargets");

            migrationBuilder.DropTable(
                name: "RetentionActions");

            migrationBuilder.DropTable(
                name: "Campaigns");
        }
    }
}
