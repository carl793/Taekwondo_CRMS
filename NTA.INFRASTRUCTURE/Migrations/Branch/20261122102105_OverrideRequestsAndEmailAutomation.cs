using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class OverrideRequestsAndEmailAutomation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RiskRuleConfigs_RuleType",
                table: "RiskRuleConfigs");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "EmailTemplateConfigs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "EmailTemplateConfigs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OverrideRequestNote",
                table: "AttendanceRecords",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OverrideRequestedBy",
                table: "AttendanceRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OverrideStatus",
                table: "AttendanceRecords",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RiskRuleConfigs_RuleType",
                table: "RiskRuleConfigs",
                column: "RuleType");

            // Carry existing overrides into the request / review workflow (runs the same way on the
            // local and the cloud database, so both stay identical without a re-sync):
            //  - OverrideBy set              -> an approved override (the athlete was let in);
            //  - only OverrideReason set     -> a pending request (its note moves to OverrideRequestNote).
            migrationBuilder.Sql("UPDATE AttendanceRecords SET OverrideStatus = 'Approved' WHERE OverrideBy IS NOT NULL;");
            migrationBuilder.Sql("UPDATE AttendanceRecords SET OverrideStatus = 'Requested', OverrideRequestNote = LEFT(OverrideReason, 250), " +
                                 "OverrideRequestedBy = RecordedBy, OverrideReason = NULL WHERE OverrideBy IS NULL AND OverrideReason IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RiskRuleConfigs_RuleType",
                table: "RiskRuleConfigs");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "EmailTemplateConfigs");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "EmailTemplateConfigs");

            migrationBuilder.DropColumn(
                name: "OverrideRequestNote",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "OverrideRequestedBy",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "OverrideStatus",
                table: "AttendanceRecords");

            migrationBuilder.CreateIndex(
                name: "IX_RiskRuleConfigs_RuleType",
                table: "RiskRuleConfigs",
                column: "RuleType",
                unique: true);
        }
    }
}
