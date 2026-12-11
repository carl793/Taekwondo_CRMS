using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NTA.INFRASTRUCTURE.Migrations.Branch
{
    /// <summary>
    /// Athlete photo (Cloudinary, through NTA.API) and check-in QR code. No backfill here on purpose: the
    /// same migration runs on every branch database AND on the cloud database, so random codes made here
    /// would differ between them. Each branch issues codes to its own athletes when it opens (single writer,
    /// AthleteQr.IssueMissing), and they reach the cloud with the next Sync like any edit.
    /// </summary>
    public partial class AthletePhotoAndQr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PhotoConsent",
                table: "Athletes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PhotoPublicId",
                table: "Athletes",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoUrl",
                table: "Athletes",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QrToken",
                table: "Athletes",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Athletes_QrToken",
                table: "Athletes",
                column: "QrToken",
                unique: true,
                filter: "[QrToken] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Athletes_QrToken",
                table: "Athletes");

            migrationBuilder.DropColumn(
                name: "PhotoConsent",
                table: "Athletes");

            migrationBuilder.DropColumn(
                name: "PhotoPublicId",
                table: "Athletes");

            migrationBuilder.DropColumn(
                name: "PhotoUrl",
                table: "Athletes");

            migrationBuilder.DropColumn(
                name: "QrToken",
                table: "Athletes");
        }
    }
}
