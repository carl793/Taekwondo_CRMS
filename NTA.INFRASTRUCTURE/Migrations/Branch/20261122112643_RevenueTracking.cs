using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class RevenueTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MembershipPlanId",
                table: "Charges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StandardPrice",
                table: "Charges",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_PaymentDate",
                table: "Payments",
                column: "PaymentDate");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Charges_StandardPrice",
                table: "Charges",
                sql: "[StandardPrice] IS NULL OR [StandardPrice] >= 0");

            // Existing membership charges: record the plan each one was bought on. Runs the same way
            // on the local and the cloud database, so both stay identical without a re-sync.
            //   1. the athlete's current plan, when its price matches the charge's list price;
            //   2. otherwise the only plan with that list price (the athlete changed plan since);
            //   3. otherwise the athlete's current plan (best available).
            // StandardPrice stays NULL for existing charges: the catalog price at the time is unknown.
            migrationBuilder.Sql(@"
UPDATE c SET c.MembershipPlanId = COALESCE(
    (SELECT p.PlanId FROM MembershipPlans p
      WHERE p.PlanId = a.MembershipPlanId AND p.Price = c.Amount + c.DiscountAmount),
    (SELECT CAST(MIN(CAST(p.PlanId AS nvarchar(36))) AS uniqueidentifier) FROM MembershipPlans p
      WHERE p.Price = c.Amount + c.DiscountAmount
     HAVING COUNT(*) = 1),
    a.MembershipPlanId)
FROM Charges c
JOIN Athletes a ON a.AthleteId = c.AthleteId
WHERE c.ChargeType = 'Membership' AND c.MembershipPlanId IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_PaymentDate",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Charges_StandardPrice",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "MembershipPlanId",
                table: "Charges");

            migrationBuilder.DropColumn(
                name: "StandardPrice",
                table: "Charges");
        }
    }
}
