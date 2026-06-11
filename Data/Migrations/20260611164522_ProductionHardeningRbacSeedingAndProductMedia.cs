using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdvancedAccounting.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProductionHardeningRbacSeedingAndProductMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GeneralLedgerEntries_InvoiceId_SequenceNumber",
                table: "GeneralLedgerEntries");

            migrationBuilder.AddColumn<double>(
                name: "ReorderPoint",
                table: "WarehouseStocks",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Products",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                table: "Products",
                type: "TEXT",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "Invoices",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerClubCardId",
                table: "Invoices",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "Invoices",
                type: "TEXT",
                maxLength: 32,
                nullable: true,
                collation: "NOCASE");

            migrationBuilder.AddColumn<Guid>(
                name: "FiscalYearId",
                table: "Invoices",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                table: "GeneralLedgerEntries",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "TEXT");

            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "GeneralLedgerEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                table: "GeneralLedgerEntries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FiscalYearId",
                table: "GeneralLedgerEntries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseInvoiceId",
                table: "GeneralLedgerEntries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false, collation: "NOCASE"),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    Role = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerClubCards",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CustomerName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    PhoneNumber = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false, collation: "NOCASE"),
                    LoyaltyPoints = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    TotalSpent = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    Tier = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerClubCards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FiscalYears",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    YearName = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    StartDate = table.Column<string>(type: "TEXT", nullable: false),
                    EndDate = table.Column<string>(type: "TEXT", nullable: false),
                    IsClosed = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalYears", x => x.Id);
                    table.CheckConstraint("CK_FiscalYears_DateRange", "\"EndDate\" >= \"StartDate\"");
                });

            migrationBuilder.CreateTable(
                name: "Reminders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    TargetDate = table.Column<string>(type: "TEXT", nullable: false),
                    IsCompleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CompletedAt = table.Column<string>(type: "TEXT", nullable: true),
                    IntervalDays = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    RepeatCount = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    RemainingRepeats = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    SeriesId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reminders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    LoginTime = table.Column<string>(type: "TEXT", nullable: false),
                    LogoutTime = table.Column<string>(type: "TEXT", nullable: true),
                    TotalWorkingHours = table.Column<double>(type: "REAL", nullable: false, defaultValue: 0.0),
                    DateStamp = table.Column<string>(type: "TEXT", nullable: false),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceLogs", x => x.Id);
                    table.CheckConstraint("CK_AttendanceLogs_WorkingHours", "\"TotalWorkingHours\" >= 0");
                    table.ForeignKey(
                        name: "FK_AttendanceLogs_AppUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationalExpenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    AccountCode = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    ExpenseDate = table.Column<string>(type: "TEXT", nullable: false),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationalExpenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperationalExpenses_FiscalYears_FiscalYearId",
                        column: x => x.FiscalYearId,
                        principalTable: "FiscalYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseInvoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SupplierId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SupplierName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    WarehouseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FiscalYearId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Discount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Tax = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    FinalAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseInvoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoices_FiscalYears_FiscalYearId",
                        column: x => x.FiscalYearId,
                        principalTable: "FiscalYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoices_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryMovements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PurchaseInvoiceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    InvoiceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    MovementType = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<double>(type: "REAL", nullable: false),
                    UnitCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    OccurredAt = table.Column<string>(type: "TEXT", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryMovements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InventoryMovements_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryMovements_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryMovements_PurchaseInvoices_PurchaseInvoiceId",
                        column: x => x.PurchaseInvoiceId,
                        principalTable: "PurchaseInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryMovements_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseInvoiceItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PurchaseInvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Quantity = table.Column<double>(type: "REAL", nullable: false),
                    UnitCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    LineDiscount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    LineTax = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    TotalLineAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    RetailPriceAfterPurchase = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                    IsSynced = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseInvoiceItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceItems_PurchaseInvoices_PurchaseInvoiceId",
                        column: x => x.PurchaseInvoiceId,
                        principalTable: "PurchaseInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Warehouses",
                keyColumn: "Id",
                keyValue: new Guid("7f765f85-5d6c-4bb0-9462-3bf5dd89b326"),
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { "2026-01-01T00:00:00.0000000Z", "2026-01-01T00:00:00.0000000Z" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Category",
                table: "Products",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CreatedByUserId",
                table: "Invoices",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CustomerClubCardId",
                table: "Invoices",
                column: "CustomerClubCardId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_FiscalYearId",
                table: "Invoices",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_ContactId",
                table: "GeneralLedgerEntries",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_FiscalYearId",
                table: "GeneralLedgerEntries",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_PurchaseInvoiceId",
                table: "GeneralLedgerEntries",
                column: "PurchaseInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_IsActive",
                table: "AppUsers",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_IsSynced",
                table: "AppUsers",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Role",
                table: "AppUsers",
                column: "Role");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_ServerId",
                table: "AppUsers",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Username",
                table: "AppUsers",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_DateStamp",
                table: "AttendanceLogs",
                column: "DateStamp");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_IsSynced",
                table: "AttendanceLogs",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_LoginTime",
                table: "AttendanceLogs",
                column: "LoginTime");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_ServerId",
                table: "AttendanceLogs",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_UserId",
                table: "AttendanceLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_UserId_DateStamp",
                table: "AttendanceLogs",
                columns: new[] { "UserId", "DateStamp" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerClubCards_IsSynced",
                table: "CustomerClubCards",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerClubCards_PhoneNumber",
                table: "CustomerClubCards",
                column: "PhoneNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerClubCards_ServerId",
                table: "CustomerClubCards",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerClubCards_Tier",
                table: "CustomerClubCards",
                column: "Tier");

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYears_IsClosed",
                table: "FiscalYears",
                column: "IsClosed");

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYears_IsSynced",
                table: "FiscalYears",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYears_ServerId",
                table: "FiscalYears",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYears_StartDate_EndDate",
                table: "FiscalYears",
                columns: new[] { "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYears_YearName",
                table: "FiscalYears",
                column: "YearName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_InvoiceId",
                table: "InventoryMovements",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_IsSynced",
                table: "InventoryMovements",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_OccurredAt",
                table: "InventoryMovements",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_ProductId",
                table: "InventoryMovements",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_PurchaseInvoiceId",
                table: "InventoryMovements",
                column: "PurchaseInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_ServerId",
                table: "InventoryMovements",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_WarehouseId",
                table: "InventoryMovements",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationalExpenses_ExpenseDate",
                table: "OperationalExpenses",
                column: "ExpenseDate");

            migrationBuilder.CreateIndex(
                name: "IX_OperationalExpenses_FiscalYearId",
                table: "OperationalExpenses",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_OperationalExpenses_IsSynced",
                table: "OperationalExpenses",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_OperationalExpenses_ServerId",
                table: "OperationalExpenses",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoiceItems_IsSynced",
                table: "PurchaseInvoiceItems",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoiceItems_ProductId",
                table: "PurchaseInvoiceItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoiceItems_PurchaseInvoiceId",
                table: "PurchaseInvoiceItems",
                column: "PurchaseInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoiceItems_PurchaseInvoiceId_ProductId",
                table: "PurchaseInvoiceItems",
                columns: new[] { "PurchaseInvoiceId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoiceItems_ServerId",
                table: "PurchaseInvoiceItems",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_CreatedAt",
                table: "PurchaseInvoices",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_FiscalYearId",
                table: "PurchaseInvoices",
                column: "FiscalYearId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_InvoiceNumber",
                table: "PurchaseInvoices",
                column: "InvoiceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_IsSynced",
                table: "PurchaseInvoices",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_ServerId",
                table: "PurchaseInvoices",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_SupplierId",
                table: "PurchaseInvoices",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseInvoices_WarehouseId",
                table: "PurchaseInvoices",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_IsCompleted",
                table: "Reminders",
                column: "IsCompleted");

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_IsSynced",
                table: "Reminders",
                column: "IsSynced");

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_SeriesId",
                table: "Reminders",
                column: "SeriesId");

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_ServerId",
                table: "Reminders",
                column: "ServerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_TargetDate",
                table: "Reminders",
                column: "TargetDate");

            migrationBuilder.AddForeignKey(
                name: "FK_GeneralLedgerEntries_FiscalYears_FiscalYearId",
                table: "GeneralLedgerEntries",
                column: "FiscalYearId",
                principalTable: "FiscalYears",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GeneralLedgerEntries_PurchaseInvoices_PurchaseInvoiceId",
                table: "GeneralLedgerEntries",
                column: "PurchaseInvoiceId",
                principalTable: "PurchaseInvoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_AppUsers_CreatedByUserId",
                table: "Invoices",
                column: "CreatedByUserId",
                principalTable: "AppUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_CustomerClubCards_CustomerClubCardId",
                table: "Invoices",
                column: "CustomerClubCardId",
                principalTable: "CustomerClubCards",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_FiscalYears_FiscalYearId",
                table: "Invoices",
                column: "FiscalYearId",
                principalTable: "FiscalYears",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GeneralLedgerEntries_FiscalYears_FiscalYearId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_GeneralLedgerEntries_PurchaseInvoices_PurchaseInvoiceId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_AppUsers_CreatedByUserId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_CustomerClubCards_CustomerClubCardId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_FiscalYears_FiscalYearId",
                table: "Invoices");

            migrationBuilder.DropTable(
                name: "AttendanceLogs");

            migrationBuilder.DropTable(
                name: "CustomerClubCards");

            migrationBuilder.DropTable(
                name: "InventoryMovements");

            migrationBuilder.DropTable(
                name: "OperationalExpenses");

            migrationBuilder.DropTable(
                name: "PurchaseInvoiceItems");

            migrationBuilder.DropTable(
                name: "Reminders");

            migrationBuilder.DropTable(
                name: "AppUsers");

            migrationBuilder.DropTable(
                name: "PurchaseInvoices");

            migrationBuilder.DropTable(
                name: "FiscalYears");

            migrationBuilder.DropIndex(
                name: "IX_Products_Category",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CreatedByUserId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CustomerClubCardId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_FiscalYearId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_GeneralLedgerEntries_ContactId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_GeneralLedgerEntries_FiscalYearId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_GeneralLedgerEntries_PurchaseInvoiceId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropColumn(
                name: "ReorderPoint",
                table: "WarehouseStocks");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CustomerClubCardId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CustomerPhone",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "FiscalYearId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropColumn(
                name: "ContactId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropColumn(
                name: "FiscalYearId",
                table: "GeneralLedgerEntries");

            migrationBuilder.DropColumn(
                name: "PurchaseInvoiceId",
                table: "GeneralLedgerEntries");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                table: "GeneralLedgerEntries",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Warehouses",
                keyColumn: "Id",
                keyValue: new Guid("7f765f85-5d6c-4bb0-9462-3bf5dd89b326"),
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.CreateIndex(
                name: "IX_GeneralLedgerEntries_InvoiceId_SequenceNumber",
                table: "GeneralLedgerEntries",
                columns: new[] { "InvoiceId", "SequenceNumber" },
                unique: true);
        }
    }
}
