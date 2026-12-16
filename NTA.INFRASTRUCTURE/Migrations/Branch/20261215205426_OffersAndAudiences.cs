using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <inheritdoc />
    public partial class OffersAndAudiences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Eligibility",
                table: "Promos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Everyone");

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "Promos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "General");

            migrationBuilder.AddColumn<bool>(
                name: "MembershipOnly",
                table: "Promos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "OncePerPerson",
                table: "Promos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AudienceRule",
                table: "Campaigns",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AudienceText",
                table: "Campaigns",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FindingCode",
                table: "Campaigns",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Promos_Eligibility",
                table: "Promos",
                sql: "[Eligibility] IN ('Everyone','CampaignOnly')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Promos_Eligibility",
                table: "Promos");

            migrationBuilder.DropColumn(
                name: "Eligibility",
                table: "Promos");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Promos");

            migrationBuilder.DropColumn(
                name: "MembershipOnly",
                table: "Promos");

            migrationBuilder.DropColumn(
                name: "OncePerPerson",
                table: "Promos");

            migrationBuilder.DropColumn(
                name: "AudienceRule",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "AudienceText",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "FindingCode",
                table: "Campaigns");
        }
    }
}
