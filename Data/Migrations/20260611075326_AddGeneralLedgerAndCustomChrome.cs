using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdvancedAccounting.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGeneralLedgerAndCustomChrome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GeneralLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    JournalNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SequenceNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    AccountCode = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    AccountName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    DebitAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    IsReversal = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralLedgerEntries", x => x.Id);
                    table.CheckConstraint("CK_GeneralLedgerEntries_DebitCredit", "CAST(DebitAmount AS REAL) >= 0\nAND CAST(CreditAmount AS REAL) >= 0\nAND NOT (\n    CAST(DebitAmount AS REAL) > 0\n    AND CAST(CreditAmount AS REAL) > 0\n)");
                    table.ForeignKey(
                        name: "FK_GeneralLedgerEntries_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_AccountCode",
                table: "GeneralLedgerEntries",
                column: "AccountCode");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_InvoiceId",
                table: "GeneralLedgerEntries",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_InvoiceId_SequenceNumber",
                table: "GeneralLedgerEntries",
                columns: new[] { "InvoiceId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_IsSynced",
                table: "GeneralLedgerEntries",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_JournalNumber",
                table: "GeneralLedgerEntries",
                column: "JournalNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_ServerId",
                table: "GeneralLedgerEntries",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_TransactionDate",
                table: "GeneralLedgerEntries",
                column: "TransactionDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GeneralLedgerEntries");
        }
    }
}
