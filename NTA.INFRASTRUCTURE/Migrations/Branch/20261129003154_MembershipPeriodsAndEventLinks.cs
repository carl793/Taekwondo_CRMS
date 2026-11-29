using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class MembershipPeriodsAndEventLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "PeriodEnd",
                table: "Charges",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeriodStart",
                table: "Charges",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PromotionTestId",
                table: "Charges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TournamentId",
                table: "Charges",
                type: "uniqueidentifier",
                nullable: true);

            // Backfill (runs the same on the local and the cloud copy, so no re-sync is needed).
            // 1. Each membership charge's period: from its start, for its plan's length.
            migrationBuilder.Sql("""
                UPDATE c SET PeriodStart = c.DueDate, PeriodEnd = DATEADD(month, p.DurationMonths, c.DueDate)
                FROM Charges c
                JOIN Athletes a ON a.AthleteId = c.AthleteId
                JOIN MembershipPlans p ON p.PlanId = COALESCE(c.MembershipPlanId, a.MembershipPlanId)
                WHERE c.ChargeType = 'Membership' AND c.DueDate IS NOT NULL AND p.DurationMonths > 0;
                """);
            // 2. The athlete's latest running period ends where the athlete's expiry says today, so
            //    nobody's membership moves when the dates start being worked out from the periods.
            migrationBuilder.Sql("""
                WITH latest AS (
                    SELECT c.ChargeId, a.MembershipExpiryDate,
                           ROW_NUMBER() OVER (PARTITION BY c.AthleteId ORDER BY c.PeriodStart DESC, c.CreatedAt DESC) AS n
                    FROM Charges c JOIN Athletes a ON a.AthleteId = c.AthleteId
                    WHERE c.ChargeType = 'Membership' AND c.Status <> 'Void' AND c.PeriodStart IS NOT NULL AND c.CancelledOn IS NULL AND c.IsDeleted = 0)
                UPDATE c SET PeriodEnd = l.MembershipExpiryDate
                FROM Charges c JOIN latest l ON l.ChargeId = c.ChargeId
                WHERE l.n = 1 AND l.MembershipExpiryDate IS NOT NULL AND l.MembershipExpiryDate > c.PeriodStart;
                """);
            // 3. Each event fee's event.
            migrationBuilder.Sql("""
                UPDATE c SET PromotionTestId = p.PromotionTestId FROM Charges c JOIN PromotionTestParticipants p ON p.FeeChargeId = c.ChargeId;
                UPDATE c SET TournamentId = r.TournamentId FROM Charges c JOIN TournamentRosters r ON r.FeeChargeId = c.ChargeId;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Charges_PromotionTestId",
                table: "Charges",
                column: "PromotionTestId");

            migrationBuilder.CreateIndex(
                name: "IX_Charges_TournamentId",
                table: "Charges",
                column: "TournamentId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Charges_OneEvent",
                table: "Charges",
                sql: "[PromotionTestId] IS NULL OR [TournamentId] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Charges_Period",
                table: "Charges",
                sql: "[PeriodStart] IS NULL OR [PeriodEnd] IS NULL OR [PeriodEnd] > [PeriodStart]");

            migrationBuilder.AddForeignKey(
                name: "FK_Charges_PromotionTestEvents_PromotionTestId",
                table: "Charges",
                column: "PromotionTestId",
                principalTable: "PromotionTestEvents",
                principalColumn: "PromotionTestId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Charges_TournamentEvents_TournamentId",
                table: "Charges",
                column: "TournamentId",
                principalTable: "TournamentEvents",
                principalColumn: "TournamentId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Charges_PromotionTestEvents_PromotionTestId",
                table: "Charges");

            migrationBuilder.DropForeignKey(
                name: "FK_Charges_TournamentEvents_TournamentId",
                table: "Charges");

            migrationBuilder.DropIndex(
                name: "IX_Charges_PromotionTestId",
                table: "Charges");

            migrationBuilder.DropIndex(
                name: "IX_Charges_TournamentId",
                table: "Charges");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Charges_OneEvent",
                table: "Charges");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Charges_Period",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "PeriodEnd",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "PeriodStart",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "PromotionTestId",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "TournamentId",
                table: "Charges");
        }
    }
}
