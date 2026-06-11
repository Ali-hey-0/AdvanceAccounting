# AdvancedAccounting Project State

Last updated: June 11, 2026

## 1. Current System State

### Platform and architecture

- .NET 9 MAUI Blazor Hybrid desktop application with a WinUI 3 host.
- EF Core 9 SQLite access remains behind repositories/services and
  `IDbContextFactory<AppDbContext>`.
- Business records use Guid keys and sync metadata through `SyncEntity`.
- English, Persian, Turkish, and Arabic UI remains connected to the regional
  currency, direction, font, digit, and calendar services.
- Critical-fix verification previously executed Windows Debug/Release builds
  and EF design-time diagnostics. The later consolidated migration now exists,
  but it has not been applied by this polish phase and no publish command or
  application launch was executed here.

### Compilation hardening

- Windows Debug build succeeds with zero warnings and zero errors.
- Windows Release build succeeds with zero warnings and zero errors.
- EF Core design-time `dbcontext info` and `migrations list` both succeed.
- EF correctly reports pending model changes because the final consolidated
  migration has intentionally not been generated yet.
- Razor compilation blockers were resolved:
  - `InteractiveAreaChart` no longer uses Razor's reserved `<text>` pseudo-tag
    for SVG labels; axis labels use SVG `foreignObject` nodes.
  - `CommandPalette` uses a typed C# collection expression instead of invalid
    collection-initializer syntax.
- `App.xaml.cs` guards a nullable `Window.Page` before displaying the recovery
  alert, removing the final nullable warning.
- Nullable and non-nullable `DateTime`/`DateOnly` properties now use separate,
  strongly typed EF value converters. All remain stored as invariant TEXT.
- DI registrations were audited:
  - `IUserService` / `UserService`: transient.
  - Attendance login/logout lifecycle: singleton
    `IAuthenticationService` / `AuthenticationService`.
  - Attendance reporting: transient
    `ISalesAnalyticsService` / `SalesAnalyticsService`.
  - `IFinancialAnalyticsService` / `FinancialAnalyticsService`: transient.
  - `ISmsService` / `DebugSmsService`: singleton.
  - `ICloudBackupService` / `CloudBackupService`: singleton.
  - `ThemeService`: scoped to the Blazor UI scope.
- There is intentionally no duplicate standalone `AttendanceService`; its two
  responsibilities are separated between authentication lifecycle and manager
  analytics services.

### Final visual and navigation closure

- Native WinUI content now extends into the title-bar area and the custom
  window chrome is a transparent interaction layer rather than a separate
  visible header strip.
- Minimize, maximize/restore, and close controls remain physically fixed at the
  top-right in EN/FA/TR/AR. The MAUI page and BlazorWebView use a matching
  startup background to prevent a black flash or padding band.
- The global application header uses dedicated identity/tools groups with
  no-wrap, truncation, and responsive visibility rules for account, date,
  language, logout, and theme controls. Its localized local date/time refreshes
  once per minute without a page-level data reload.
- `LocalizedDateInput` replaces raw HTML date controls in Reports and User
  Management:
  - Persian/Jalali profiles display and parse `yyyy/MM/dd` Solar Hijri text.
  - Persian and Arabic digits are normalized before parsing.
  - EN/TR/AR Gregorian profiles continue using the native date control.
  - Invalid dates remain unchanged and receive a visible invalid state without
    throwing a parsing exception.
- Report filters share one baseline across LTR and RTL and the empty ledger
  state now includes an SVG visualization plus zero-value summary cards.
- `InteractiveAreaChart` now uses full-height nearest-point trackpad zones,
  a vertical crosshair, one active node, cursor-positioned regional tooltip,
  and a maximum of five X-axis labels to prevent date collisions.
- `UiStateCache` provides keyed, type-safe, short-lived local UI caching with
  per-key concurrency gates and prefix invalidation.
- Dashboard, reports, inventory pages, POS catalog, purchase catalog, and the
  command palette use short-lived cached snapshots. Refresh/filter actions can
  force a reload.
- Inventory search is debounced by 250 ms. Product, purchase, and sales writes
  invalidate dashboard/report/inventory/catalog cache groups immediately.
- Financial and quantity inputs now expose explicit decimal `inputmode` and
  numeric patterns. A MutationObserver-backed browser guard applies the same
  invariant to dynamically rendered number inputs and blocks exponent/sign
  characters.
- The global Ctrl+K command palette supports cached product lookup, dashboard,
  sales, purchases, inventory, reports, settings, and direct EN/FA/TR/AR
  language switching.
- Static validation completed without building:
  - `node --check` passed for `wwwroot/js/erp-shell.js`.
  - MAUI/WinUI XAML files parsed successfully as XML.
  - `git diff --check` passed.
  - No raw `type="date"` controls, mojibake strings, TODO placeholders, or
    incomplete numeric HTML input attributes were found.
- The current polish changes have not been compiled because the phase
  explicitly prohibits build/run/migration execution. The earlier successful
  build does not replace the final user-side Release validation.

### Interactive dashboard and visual system

- The dashboard now uses a consistent 8-point spacing rhythm for its primary
  layout, card gaps, panel padding, and loading states.
- Sidebar, sticky header, metric cards, panels, and chart tooltips use
  theme-adaptive glass surfaces derived from CSS variables rather than fixed
  light/dark colors.
- Action buttons, navigation targets, product rows, theme/region cards, and
  data-table rows have 200 ms press/hover micro-interactions.
- `SkeletonTable` provides a reusable, accessible wave loader with configurable
  row and column counts.
- Dashboard empty states now include lightweight native SVG illustrations and
  localized EN/FA/TR/AR micro-copy.
- `InteractiveAreaChart` provides:
  - Responsive native SVG rendering without a JavaScript chart dependency.
  - Theme-variable gradients and an SVG Gaussian glow filter.
  - One-second stroke-draw entrance animation.
  - Pointer and keyboard-accessible data nodes.
  - Cursor-positioned glass tooltips with localized dates, digits, currency,
    direction, and typography.
  - Reduced-motion support through the operating-system accessibility setting.
- `DashboardCharts` composes the chart engine for:
  - Fourteen-day revenue trend.
  - Cash/card/credit payment distribution.
  - Current stock distribution across leading products.
- `IFinancialRepository.GetDailyFinancialTrendAsync` returns zero-filled daily
  revenue/profit points so chart intervals stay continuous even on days without
  invoices.
- No database schema or migration is required for this dashboard phase.

### Automated QA database seeding

- `DatabaseSeeder.SeedDatabaseAsync` now runs from the protected database
  initialization pipeline after migration, legacy stock migration, and schema
  validation.
- Seeding is idempotent at the dataset level: if any product exists, the
  complete QA seed pipeline exits without modifying operational records.
- A first empty database is populated inside one Serializable SQLite
  transaction. Any failure rolls back users, products, inventory, invoices,
  attendance, and ledger records together.
- The seed graph contains:
  - Two PBKDF2-SHA256 operational identities.
  - Three warehouses.
  - One 2026 fiscal year.
  - Fifteen categorized products with two unique barcodes each.
  - Fifteen offline SVG product assets.
  - Multi-warehouse stock rows with exactly three low-stock alerts.
  - Forty-eight sales invoices from January 5 through June 10, 2026.
  - Twelve purchase invoices from January 2 through June 5, 2026.
  - One hundred twenty balanced general-ledger entries.
  - Opening/reconciliation inventory movements.
  - Historical attendance rows for both seeded users.
- Exactly half of seeded sales are attributed to `seller1`.
- Transaction values are region-neutral decimals ranging from 50,000 to
  115,000,000. `RegionService` applies the active Toman/USD/TRY/SAR symbol and
  localized formatting at render time.
- All seeded instants are UTC and persist through the invariant ISO 8601 EF
  converters.
- QA bootstrap credentials:
  - `admin` / `Admin#2026!ERP`
  - `seller1` / `Seller#2026!ERP`
- These fixed QA credentials must be rotated or the automatic seeder must be
  disabled before distributing a customer production installer.

### Product media schema

- `Product.Category` is a required indexed string.
- `Product.ImagePath` stores an optional Blazor web-root asset URL.
- Product image paths are normalized to `/images/...`; external URLs and path
  traversal are rejected by the repository.
- Inventory and POS product avatars display local SVG assets with an initial
  fallback.
- Startup schema validation now detects missing `Products.Category` and
  `Products.ImagePath` columns before running the Seeder.

### Startup resilience and EXE behavior

- The previous silent EXE termination was caused by `MauiProgram` rethrowing a
  database initialization exception before the first window was displayed.
- Database initialization exceptions are now:
  - Caught before process termination.
  - Written with an invariant UTC timestamp to `app-error.log`.
  - Stored in the singleton `StartupState`.
  - Presented after window creation through a native MAUI alert.
  - Reflected as a read-only recovery warning in the Blazor shell.
- `DatabaseInitializationService` verifies required business tables after
  applying known migrations. An outdated schema now opens recovery mode instead
  of closing the process silently.
- Windows targets set `WindowsAppSDKSelfContained=true` in the project file so
  published unpackaged output does not require a separate Windows App Runtime
  installation.
- `App.xaml.cs` closes the active attendance session during normal window
  destruction.
- The EXE currently present under `bin/` is an old artifact. The fixes become
  part of the executable only after the pending migration is reviewed and the
  project is republished.

### Culture-invariant persistence

- `AppDbContext.OnModelCreating` applies global EF value converters to every
  `DateTime`, nullable `DateTime`, `DateOnly`, and nullable `DateOnly` property.
- `DateTime` values are stored as ISO 8601 UTC strings using invariant culture.
- `DateOnly` values are stored as invariant `yyyy-MM-dd` strings.
- Existing standard SQLite date strings are read with invariant parsing, so OS
  Persian/Arabic/custom calendars cannot change EF date interpretation.
- The next migration must normalize legacy date strings to one canonical ISO
  representation so text-based SQLite range comparisons stay consistent.

### RBAC and user security

- `AppUser` supports unique case-insensitive username, full name, password hash,
  Sales Manager/Salesperson role, active state, and sync metadata.
- Passwords use PBKDF2-SHA256 with:
  - Random 128-bit salt.
  - 210,000 iterations.
  - 256-bit derived hash.
  - Constant-time verification.
- The one-time initial-manager flow is enabled only while the user table is
  empty.
- Only an authenticated Sales Manager may:
  - Create salesperson accounts.
  - Deactivate salesperson accounts.
  - Create, edit, or delete products.
  - Change product prices through `Product.UpdatePrice`.
  - Register purchase invoices that update product costs/prices.
  - Transfer stock between warehouses.
  - Void sales invoices.
  - Open the manager user-management navigation item.
- Sales invoices require an authenticated active user.
- Manager-only navigation hides inventory management, purchases, reports,
  user management, and settings from Salesperson accounts.
- Repository/service guards remain authoritative even if a restricted method is
  invoked outside the visible UI.

### Authentication and attendance lifecycle

- `AuthenticationService` owns the in-memory authenticated session.
- Successful login atomically:
  - Validates the active user and PBKDF2 hash.
  - Closes stale open attendance rows for that user.
  - Creates a new `AttendanceLog`.
  - Stores the active attendance-log ID in session memory.
- Logout and normal app closure atomically set logout time and calculate exact
  elapsed working hours.
- `DateStamp` uses the local civil day represented by `DateOnly`; persistence is
  invariant and independent from the Windows calendar.
- Deactivating a salesperson also closes any open attendance row for that user.

### Salesperson performance analytics

- `Invoice.CreatedByUserId` records the authenticated invoice creator.
- The field is nullable so historical invoices remain valid.
- `ReportFilterParams.SalespersonId` and `ApplyReportFilter` support database
  filtering by creator.
- `SalesAnalyticsService` is manager-guarded and provides:
  - Total non-voided sales by salesperson and date range.
  - Attendance history by salesperson and date range.

### Security UI

- The unauthenticated shell displays `LoginPanel`.
- If no user exists, the panel creates the initial Sales Manager and signs in.
- The main header displays the active user, role, and logout action.
- `/users` provides:
  - Date-range salesperson performance totals.
  - Secure salesperson creation form.
  - Account deactivation.
  - Per-user attendance detail with localized dates/digits.
- The Reports page includes a manager-only attendance overview table.
- Security and recovery labels are complete for EN/FA/TR/AR in
  `SecurityTranslationCatalog`.

### Existing ERP modules retained

- Multi-warehouse stock, stock transfers, persistent inventory movements, and
  reorder notifications.
- Product multi-price tiers, multiple barcodes, suggested retail pricing, and
  server-side inventory pagination.
- Atomic purchase invoice processing with stock, costing, journal, and audit.
- Atomic sales invoice processing with stock decrement, fiscal validation,
  customer loyalty, journal entries, audit, and invoice reversal.
- Fiscal years, general ledger, operational expenses, FIFO/weighted-average
  analytics, trial balance, and profit/loss.
- Financial reports, report filters, JSON report engine, CSV/HTML output, native
  sharing, reminders, notifications, backup/restore, encrypted cloud backup,
  printing, regional settings, themes, custom window chrome, and command
  palette.

## 2. Physical Directory Map

```text
AdvancedAccounting/
|-- App.xaml.cs
|-- MauiProgram.cs
|-- run.md
|-- PROJECT_STATE.md
|-- Data/
|   |-- AppDbContext.cs
|   |-- AppDbContextFactory.cs
|   `-- Migrations/                         (unchanged in this phase)
|-- Components/
|   |-- Layout/
|   |   |-- MainLayout.razor
|   |   |-- NavMenu.razor
|   |   |-- LanguageDropdown.razor
|   |   `-- WindowChrome.razor
|   |-- Pages/
|   |   |-- Home.razor
|   |   |-- Inventory/
|   |   |   |-- InventoryList.razor
|   |   |   `-- PurchaseInvoices.razor
|   |   |-- Reports/
|   |   |   `-- Reports.razor
|   |   |-- Sales/
|   |   |   `-- InvoiceCreator.razor
|   |   |-- Settings/
|   |   |   `-- Settings.razor
|   |   `-- Users/
|   |       `-- UserManagement.razor
|   `-- Shared/
|       |-- AttendanceOverview.razor
|       |-- CommandPalette.razor
|       |-- DashboardCharts.razor
|       |-- InteractiveAreaChart.razor
|       |-- LocalizedDateInput.razor
|       |-- LoginPanel.razor
|       |-- NotificationCenter.razor
|       `-- SkeletonTable.razor
|-- Modules/
|   |-- Core/
|   |   |-- Models/
|   |   |   |-- AppUser.cs
|   |   |   |-- AttendanceLog.cs
|   |   |   |-- ChartPoint.cs
|   |   |   |-- UserRole.cs
|   |   |   |-- AuditLog.cs
|   |   |   |-- PagedResult.cs
|   |   |   |-- Reminder.cs
|   |   |   `-- SystemNotification.cs
|   |   |-- Data/
|   |   |   |-- DatabaseSeeder.cs
|   |   |   `-- DataMigrationHelper.cs
|   |   `-- Services/
|   |       |-- AuthenticationService.cs
|   |       |-- IAuthenticationService.cs
|   |       |-- IUserService.cs
|   |       |-- UserService.cs
|   |       |-- PasswordHasher.cs
|   |       |-- ISalesAnalyticsService.cs
|   |       |-- SalesAnalyticsService.cs
|   |       |-- StartupState.cs
|   |       |-- UiStateCache.cs
|   |       |-- DatabaseInitializationService.cs
|   |       |-- SecurityTranslationCatalog.cs
|   |       |-- VisualTranslationCatalog.cs
|   |       |-- LanguageService.cs
|   |       |-- RegionService.cs
|   |       |-- BackupService.cs
|   |       `-- CloudBackupService.cs
|   |-- CRM/
|   |   |-- Models/
|   |   |   `-- CustomerClubCard.cs
|   |   `-- Services/
|   |       `-- LoyaltyService.cs
|   |-- Financial/
|   |   |-- Models/
|   |   |   |-- DailyFinancialTrendPoint.cs
|   |   |   |-- FiscalYear.cs
|   |   |   |-- GeneralLedgerEntry.cs
|   |   |   `-- OperationalExpense.cs
|   |   |-- Repositories/
|   |   |   |-- IFinancialRepository.cs
|   |   |   `-- SqliteFinancialRepository.cs
|   |   `-- Services/
|   |       |-- FiscalYearService.cs
|   |       `-- FinancialAnalyticsService.cs
|   |-- Inventory/
|   |   |-- Models/
|   |   |   |-- Product.cs
|   |   |   |-- Warehouse.cs
|   |   |   |-- WarehouseStock.cs
|   |   |   |-- InventoryMovement.cs
|   |   |   `-- PurchaseInvoice.cs
|   |   `-- Repositories/
|   |       |-- SqliteProductRepository.cs
|   |       |-- SqliteWarehouseRepository.cs
|   |       `-- SqlitePurchaseInvoiceRepository.cs
|   |-- Reports/
|   |   |-- Models/
|   |   |   `-- ReportFilterParams.cs
|   |   `-- Extensions/
|   |       `-- ReportQueryExtensions.cs
|   `-- Sales/
|       |-- Models/
|       |   |-- Invoice.cs
|       |   `-- InvoiceItem.cs
|       `-- Repositories/
|           `-- SqliteInvoiceRepository.cs
`-- wwwroot/
    |-- css/
    |   `-- erp-tailwind.css
    |-- js/
    |   `-- erp-shell.js
    `-- images/
        `-- products/
            |-- item01.svg
            |-- item02.svg
            |-- item03.svg
            |-- item04.svg
            |-- item05.svg
            |-- item06.svg
            |-- item07.svg
            |-- item08.svg
            |-- item09.svg
            |-- item10.svg
            |-- item11.svg
            |-- item12.svg
            |-- item13.svg
            |-- item14.svg
            `-- item15.svg
```

## 3. Pending Actions

The consolidated migration
`20260611164522_ProductionHardeningRbacSeedingAndProductMedia` now exists.
This final polish phase contains no database model changes. The exact next
action is to run the reviewed validation, database-update, Release-build, and
publish sequence in `run.md`.

Before applying the existing migration, review that it contains the following
previously pending schema operations:

1. Existing pending procurement, movement, fiscal, expense, CRM, reminder,
   reorder-point, and ledger changes documented in the previous phase.
2. Create `AppUsers` with:
   - Unique NOCASE username index.
   - Password hash, role, active state, and sync columns.
3. Create `AttendanceLogs` with:
   - User foreign key.
   - Login/logout, working hours, `DateStamp`, and sync columns.
4. Add nullable `Invoices.CreatedByUserId` and its index/foreign key.
5. Preserve historical invoices with `CreatedByUserId = NULL`.
6. Normalize all existing DateTime database values to ISO 8601 UTC text.
7. Normalize DateOnly values to `yyyy-MM-dd`.
8. Preserve and backfill the previously pending fiscal-year and ledger fields
   without deleting historical stock, invoices, or journals.
9. Add required `Products.Category` with a safe empty-string default for
   existing rows.
10. Add nullable `Products.ImagePath` and an index on `Products.Category`.

After reviewing and applying the migration:

1. Start with an empty QA database to allow the transactional Seeder to run.
2. Log in with both documented QA accounts and immediately verify RBAC.
3. Verify exactly 15 products, 3 low-stock rows, 48 sales invoices, 12 purchase
   invoices, 120 ledger entries, and localized product images.
4. Test first-manager creation separately with automatic QA seeding disabled.
5. Test manager/salesperson login, attendance logout,
   product-price denial, salesperson creation/deactivation, invoice creator
   attribution, localized attendance, and recovery alert behavior.
6. Verify direct EXE launch under Persian, English, Turkish, and Arabic Windows
   regional settings.
7. Verify revenue charts with zero, one, and fourteen days of invoice data.
8. Verify tooltip positioning and localized values under EN/FA/TR/AR.
9. Verify Light, Dark, Midnight, Emerald, and Sunset theme contrast.
10. Verify RTL layout while preserving left-to-right chronological chart order.
11. Verify reduced-motion behavior and keyboard focus on chart data points.
12. Before producing the customer installer, rotate/remove the fixed QA
    credentials or disable automatic seeding.
13. Publish the unpackaged Windows x64 release using the command in `run.md`.
14. Keep and distribute the entire `publish` directory, not the EXE alone.

## 4. Technical Decisions Made

- User and attendance records inherit `SyncEntity` to retain the project-wide
  cloud migration contract.
- Password hashing is isolated in `PasswordHasher`; no plaintext password is
  stored or logged.
- Initial manager creation is a separate one-time operation because normal user
  mutations require an already authenticated manager.
- Authentication session state is in memory; credentials are required after an
  application restart.
- Attendance rows use UTC instants for elapsed-time correctness and local
  `DateOnly` for payroll grouping.
- Open attendance rows are closed on the next successful login to recover from
  power loss or forced process termination.
- Invoice creator is nullable for backward compatibility but mandatory for all
  newly created invoices through the repository.
- Authorization is enforced inside repositories/services. Navigation hiding is
  only a usability layer.
- Global invariant date converters are centralized in `AppDbContext` so every
  current and future mapped date receives the same storage rule.
- Startup initialization failure no longer throws out of `CreateMauiApp`.
  Recovery state is visible and diagnostic data is retained.
- Schema validation explicitly detects the common case where the model changed
  but no migration was generated, which EF `Migrate()` alone cannot detect.
- Build, run, migration, database-update, and publish commands were
  intentionally not run during the current polish phase.
- The SVG chart engine is implemented in Razor/CSS to keep the offline desktop
  application independent from CDN assets and third-party JavaScript chart
  packages.
- Financial trend points are grouped by the user's local civil date after
  querying a normalized UTC range, preserving database consistency and expected
  dashboard dates.
- Missing dates are emitted as zero-value points so the X-axis remains
  continuous and comparisons do not visually compress quiet periods.
- Chart IDs are generated per component instance to prevent SVG gradient and
  filter collisions when multiple charts render on the same page.
- Timeline SVGs keep `dir="ltr"` for chronological integrity; labels, tooltips,
  fonts, digits, dates, and currency still follow the active regional service.
- Theme adaptation is based on `--app-*` and derived `--glass-*` variables, so
  marketplace themes automatically affect charts and glass surfaces without
  component-specific color branches.
- Motion is implemented with transform/opacity/stroke properties to minimize
  layout work and is disabled for users requesting reduced motion.
- Seeding is guarded by `Products.IgnoreQueryFilters().AnyAsync()` so soft-
  deleted products also prevent destructive reseeding.
- The seed transaction uses a single `SaveChangesAsync` and Serializable
  transaction to prevent partially initialized QA databases.
- Password plaintext is never written to SQLite; the two seed accounts use
  precomputed 210,000-iteration PBKDF2-SHA256 hashes compatible with
  `PasswordHasher`.
- Retail prices are derived from purchase cost with an exact 25 percent markup;
  wholesale and partner tiers use 15 and 10 percent.
- Seed validation rejects incomplete product/document counts, out-of-range
  transaction values, unbalanced journals, missing seller attribution, and a
  low-stock count other than three before persistence.
- Static SVG is used instead of raster/CDN media to keep installer size small,
  preserve sharp rendering, and maintain full offline operation.
- Opening and reconciliation inventory movements make the seeded movement
  ledger converge to each stored `WarehouseStock.CurrentStock` value.
- Debug and Release compilation plus read-only EF design-time diagnostics were
  successful before this final polish. The current source requires the manual
  Release validation sequence in `run.md`; database update, application launch,
  and publish remain pending.
- UI caching is intentionally short-lived and stores detached read snapshots.
  Every operation that changes product, stock, invoice, or purchase data
  invalidates all dependent cache prefixes before reloading the screen.
- Jalali input is implemented as a validated text representation because native
  HTML date controls are Gregorian-only. Domain and repository layers continue
  receiving Gregorian `DateTime` values after safe conversion.
