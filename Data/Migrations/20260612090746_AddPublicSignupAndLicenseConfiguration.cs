using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdvancedAccounting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicSignupAndLicenseConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "AppUsers",
                type: "TEXT",
                maxLength: 254,
                nullable: true,
                collation: "NOCASE");

            migrationBuilder.CreateTable(
                name: "LicenseConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    LicenseKey = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                    DeviceFingerprint = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 64, nullable: false),
                    LicenseType = table.Column<int>(type: "INTEGER", nullable: false),
                    ExpirationDate = table.Column<string>(type: "TEXT", nullable: false),
                    ActivatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LicenseConfigurations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Email",
                table: "AppUsers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LicenseConfigurations_DeviceFingerprint",
                table: "LicenseConfigurations",
                column: "DeviceFingerprint");

            migrationBuilder.CreateIndex(
                name: "IX_LicenseConfigurations_ExpirationDate",
                table: "LicenseConfigurations",
                column: "ExpirationDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LicenseConfigurations");

            migrationBuilder.DropIndex(
                name: "IX_AppUsers_Email",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "AppUsers");
        }
    }
}
