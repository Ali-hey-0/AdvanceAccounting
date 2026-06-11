# AdvancedAccounting Project State

Last updated: June 11, 2026

## 1. Current System State

### Platform and architecture

- .NET 9 MAUI Blazor Hybrid application with a WinUI 3 desktop host.
- EF Core 9 SQLite access is isolated behind repository/service interfaces and
  `IDbContextFactory<AppDbContext>`.
- Business entities inherit `SyncEntity` and use Guid keys plus `IsSynced`,
  `IsDeleted`, `CreatedAt`, `UpdatedAt`, and `ServerId`.
- UI remains repository-driven and does not access `AppDbContext` directly.
- No build, application run, publish, or EF migration command was executed in
  this phase, as explicitly required.

### Localization and regional behavior

- English, Persian, Turkish, and Arabic remain active.
- `EnterpriseTranslationCatalog` contains complete EN/FA/TR/AR labels for the
  procurement, pricing, barcode, reorder alert, analytics, pagination, CRM,
  and notification UI introduced in this phase.
- Existing regional currency, digit, Jalali/Gregorian date, direction, and font
  behavior remains centralized in `RegionService` and `LanguageService`.

### Procurement and inventory

- `PurchaseInvoice` and `PurchaseInvoiceItem` implement the purchase document
  aggregate.
- `SqlitePurchaseInvoiceRepository` uses a serializable local transaction to:
  - Validate the open fiscal year and destination warehouse.
  - Save the purchase invoice and items.
  - Increment `WarehouseStock.CurrentStock`.
  - Update the product's latest purchase cost.
  - Optionally apply the confirmed retail price from the purchase UI.
  - Create persistent purchase `InventoryMovement` rows.
  - Create balanced Inventory Asset / Supplier Payable ledger entries.
  - Append the audit record before the shared commit.
- `/purchases` provides product selection, supplier input, warehouse selection,
  quantity/cost/discount/tax editing, live totals, default markup control,
  suggested retail price, and manual retail price override.
- `WarehouseStock.ReorderPoint` is the per-warehouse low-stock threshold.
- Sales and warehouse transfers publish a global low-stock notification after
  their database transaction commits.
- Opening stock, purchases, sales, sale voids, and transfers are recorded in
  the persistent `InventoryMovements` ledger.

### Smart pricing and barcodes

- `PricingService.SuggestPrice` calculates a rounded price from purchase cost
  and markup percentage.
- The default markup percentage is persisted in MAUI Preferences.
- Product creation/editing and purchase invoice entry show live suggested
  retail prices while allowing explicit manual override.
- `BarcodeService` generates cryptographically random EAN-13-compatible values
  and checks all active and soft-deleted barcode rows before returning.
- The product form includes a one-click unique barcode generator.

### Fiscal governance and accounting

- `FiscalYear` defines named start/end bounds and closed state.
- `FiscalYearService` permits transactions only inside the active open period.
  A new Gregorian year is created only when no other open fiscal year exists.
- Sales, purchases, invoice reversals, and operational expenses run fiscal-year
  validation inside their database transaction.
- `GeneralLedgerEntry` now supports sales, purchase, expense, optional contact,
  fiscal-year, and account-category references.
- `OperationalExpenseService` creates the expense and balanced Expense / Cash
  entries atomically.
- Customer loyalty updates and sales invoice creation share the same database
  transaction.

### Financial analytics

- `FinancialAnalyticsService` supports:
  - Profit/loss using FIFO or moving weighted-average COGS.
  - Operational expense deduction.
  - Gross profit, net profit, and net margin.
  - Inflation-index adjusted valuation.
  - Trial balance grouped by account and Asset/Liability/Equity/Revenue/Expense.
- Voided sales are excluded from movement-based COGS.
- Historical invoices created before the movement ledger are covered through
  `InvoiceItem.PurchasePriceAtSale`.
- SQLite decimal aggregation limitations are handled by materializing decimal
  values before summation where required.
- Reports expose costing strategy selection and server-side invoice pagination.

### Reporting, filtering, and sharing

- `ReportFilterParams` is the shared matrix for dates, warehouse, contact,
  amount range, and text search.
- `ReportQueryExtensions` applies filters to sales invoices, purchase invoices,
  general ledger entries, and inventory movements.
- `PagedResult<T>` is used with database `Skip`/`Take` in product, sales,
  purchase, ledger, and inventory-movement queries.
- Inventory and Reports pages now use server-side pagination.
- `FastReportEngine` parses JSON definitions and compiles:
  - Header/subtitle/footer layout.
  - Data bands.
  - Formatted columns and grand totals.
  - Cross-tab reports with sum/average/count/min/max.
  - Localized HTML and UTF-8 CSV output.
- `ShareService` writes PDF/CSV byte arrays to the MAUI cache and opens the
  native OS share sheet through `IShare`.

### CRM and communication

- `CustomerClubCard` stores customer name, normalized phone identity, loyalty
  points, total spend, and Bronze/Silver/Gold tier.
- A phone number on a sales invoice creates or updates the club card inside the
  invoice transaction.
- Invoice voiding reverses the corresponding loyalty spend and points.
- `LoyaltyService` centralizes point and tier rules.
- `ISmsService` exposes `ApiKey`; `DebugSmsService` records transactional SMS
  requests in app-local debug storage until a live provider is configured.

### Reminders, notifications, and cloud resiliency

- `Reminder` supports interval, repeat count, remaining repeats, completion,
  and series tracking.
- Completing a recurring reminder atomically creates the next reminder node.
- `NotificationService` is a bounded global in-memory notification bus.
- `NotificationCenter` renders localized warning/info/error toasts in the main
  layout.
- `CloudBackupService`:
  - Uses the consistent SQLite snapshot produced by `IBackupService`.
  - Compresses database plus regional metadata into ZIP content.
  - Encrypts the compressed payload with AES-256-GCM.
  - Derives keys with PBKDF2-SHA256 and a random salt.
  - Returns an upload-ready `.aabackup` memory package.
- `ICloudBackupTarget` isolates providers; `HttpCloudBackupTarget` implements a
  bearer-token multipart upload suitable for REST wrappers such as Google
  Drive adapters.

## 2. Physical Directory Map

```text
AdvancedAccounting/
|-- Components/
|   |-- Layout/
|   |   |-- LanguageDropdown.razor
|   |   |-- MainLayout.razor
|   |   |-- NavMenu.razor
|   |   `-- WindowChrome.razor
|   |-- Pages/
|   |   |-- Inventory/
|   |   |   |-- InventoryList.razor
|   |   |   `-- PurchaseInvoices.razor
|   |   |-- Reports/
|   |   |   `-- Reports.razor
|   |   |-- Sales/
|   |   |   `-- InvoiceCreator.razor
|   |   |-- Settings/
|   |   |   `-- Settings.razor
|   |   `-- Home.razor
|   `-- Shared/
|       |-- CommandPalette.razor
|       `-- NotificationCenter.razor
|-- Data/
|   |-- AppDbContext.cs
|   |-- AppDbContextFactory.cs
|   `-- Migrations/                 (unchanged in this phase)
|-- Modules/
|   |-- Core/
|   |   |-- Models/
|   |   |   |-- PagedResult.cs
|   |   |   |-- Reminder.cs
|   |   |   `-- SystemNotification.cs
|   |   `-- Services/
|   |       |-- CloudBackupModels.cs
|   |       |-- CloudBackupService.cs
|   |       |-- EnterpriseTranslationCatalog.cs
|   |       |-- HttpCloudBackupTarget.cs
|   |       |-- INotificationService.cs
|   |       |-- IReminderService.cs
|   |       |-- IShareService.cs
|   |       |-- NotificationService.cs
|   |       |-- ReminderService.cs
|   |       `-- ShareService.cs
|   |-- CRM/
|   |   |-- Models/
|   |   |   |-- CustomerClubCard.cs
|   |   |   `-- CustomerTier.cs
|   |   `-- Services/
|   |       |-- DebugSmsService.cs
|   |       |-- ISmsService.cs
|   |       `-- LoyaltyService.cs
|   |-- Financial/
|   |   |-- Models/
|   |   |   |-- CostingStrategy.cs
|   |   |   |-- FinancialAnalyticsModels.cs
|   |   |   |-- FiscalYear.cs
|   |   |   |-- GeneralLedgerEntry.cs
|   |   |   |-- LedgerAccountCategory.cs
|   |   |   `-- OperationalExpense.cs
|   |   |-- Repositories/
|   |   |   |-- IFinancialRepository.cs
|   |   |   `-- SqliteFinancialRepository.cs
|   |   `-- Services/
|   |       |-- FinancialAnalyticsService.cs
|   |       |-- FiscalYearService.cs
|   |       |-- IFinancialAnalyticsService.cs
|   |       |-- IFiscalYearService.cs
|   |       |-- IOperationalExpenseService.cs
|   |       `-- OperationalExpenseService.cs
|   |-- Inventory/
|   |   |-- Models/
|   |   |   |-- InventoryMovement.cs
|   |   |   |-- InventoryMovementType.cs
|   |   |   |-- PurchaseInvoice.cs
|   |   |   |-- PurchaseInvoiceItem.cs
|   |   |   `-- WarehouseStock.cs
|   |   |-- Repositories/
|   |   |   |-- IProductRepository.cs
|   |   |   |-- IPurchaseInvoiceRepository.cs
|   |   |   |-- IWarehouseRepository.cs
|   |   |   |-- SqliteProductRepository.cs
|   |   |   |-- SqlitePurchaseInvoiceRepository.cs
|   |   |   `-- SqliteWarehouseRepository.cs
|   |   `-- Services/
|   |       |-- BarcodeService.cs
|   |       `-- PricingService.cs
|   |-- Reports/
|   |   |-- Extensions/
|   |   |   `-- ReportQueryExtensions.cs
|   |   |-- Models/
|   |   |   |-- ReportFilterParams.cs
|   |   |   `-- ReportTemplateDefinition.cs
|   |   |-- FastReportEngine.cs
|   |   |-- IReportQueryService.cs
|   |   `-- ReportQueryService.cs
|   `-- Sales/
|       |-- Models/
|       |   |-- Invoice.cs
|       |   |-- InvoiceItem.cs
|       |   |-- InvoiceStatus.cs
|       |   |-- PaymentType.cs
|       |   `-- PriceTier.cs
|       `-- Repositories/
|           |-- IInvoiceRepository.cs
|           `-- SqliteInvoiceRepository.cs
|-- Shared/Domain/
|   `-- SyncEntity.cs
|-- wwwroot/css/
|   `-- erp-tailwind.css
|-- MauiProgram.cs
`-- PROJECT_STATE.md
```

## 3. Pending Actions

The exact next step is database migration preparation. The model now contains
schema changes that are not present in the existing SQLite database:

1. Generate one EF Core migration for:
   - Purchase invoices/items.
   - Inventory movements.
   - Fiscal years and operational expenses.
   - Customer club cards.
   - Reminders.
   - `WarehouseStocks.ReorderPoint`.
   - New invoice fiscal/customer fields.
   - General ledger purchase/fiscal/contact/category changes.
2. Review migration SQL before applying it. It must:
   - Create a fiscal year covering existing invoices.
   - Backfill existing `Invoices.FiscalYearId`.
   - Set old ledger categories by account code, especially revenue accounts.
   - Convert `GeneralLedgerEntries.InvoiceId` from required to nullable without
     losing existing journals.
   - Preserve all stock and invoice history.
3. Only after migration review, build and run the Windows target and test:
   - Purchase stock increments and rollback behavior.
   - Sales stock decrements, loyalty points, and reorder notifications.
   - FIFO and weighted-average reports.
   - Product/report pagination and all four languages.
   - Reminder recurrence, native sharing, SMS debug log, and encrypted backup
     creation/upload adapter.

## 4. Technical Decisions Made

- Purchase logic has its own `IPurchaseInvoiceRepository`; the existing
  product and warehouse repositories retain their original ownership.
- `InventoryMovement` is the permanent costing source. `WarehouseStock` stays
  the fast current-balance snapshot.
- Product cost and an approved purchase retail price update inside the same
  purchase transaction as stock and accounting entries.
- Low-stock notifications are emitted only after commit, preventing alerts for
  rolled-back stock changes.
- Barcode generation uses a separate barcode table because products support
  multiple barcodes; the database unique index remains the final race guard.
- Fiscal-year checks receive the active `AppDbContext`, keeping validation and
  transaction writes on one connection.
- Only one fiscal year may remain open. A transaction outside it fails until
  the prior period is closed.
- Transfer movements are retained for warehouse traceability but ignored by
  global COGS because they do not change enterprise inventory value.
- FIFO and weighted-average calculations use movements; historical sales
  without movement rows fall back to stored sale-time purchase cost.
- Supplier identity is currently a deterministic Guid derived from normalized
  supplier name. This keeps filtering stable until a dedicated Supplier/Contact
  master module is introduced.
- Loyalty identity uses normalized phone number because no separate customer
  master entity exists yet.
- Cloud backup is ZIP-compressed then AES-GCM encrypted. The encrypted package
  intentionally uses `.aabackup`, not `.zip`, because standard ZIP readers
  cannot open the protected payload without decryption.
- Provider-specific cloud APIs are outside business services and implement
  `ICloudBackupTarget`.
- No migration files or model snapshot were modified because this phase
  explicitly prohibited migration execution or generation.
