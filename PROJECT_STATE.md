# AdvancedAccounting Project State

Last updated: June 12, 2026

## 1. Current System State

### Platform and architecture

- .NET 9 MAUI Blazor Hybrid desktop application with a WinUI 3 host.
- EF Core 9 SQLite access remains behind repositories/services and
  `IDbContextFactory<AppDbContext>`.
- Business records use Guid keys and sync metadata through `SyncEntity`.
- English, Persian, Turkish, and Arabic UI language is independent from the
  selected commercial region. Language controls translations, direction,
  typography, and localized digits; region controls currency, exchange rate,
  calendar metadata, and financial display conversion.
- Startup database initialization is coordinated by
  `ApplicationStartupService` and runs outside the WinUI render thread.
- The Blazor shell remains in a localized loading/recovery state until database
  initialization completes; repositories are not rendered against a partially
  initialized schema.
- The Windows application was launched against the real local SQLite database
  on June 12, 2026. The window remained responsive, the dashboard rendered, and
  the Blazor error overlay remained hidden.
- Windows startup redirects WebView2 user data to
  `%LocalAppData%\Orbic\WebView2` before the MAUI builder creates the
  Blazor WebView. Advanced Installer deployments under `Program Files`
  therefore no longer require write access beside the executable.
- Sidebar foreground colors now use dedicated high-contrast theme tokens while
  the sidebar background remains dark across Light, Emerald, Sunset, Dark, and
  Midnight themes.
- In RTL layouts, the sidebar brand row reserves the native window-control
  height, preventing the logo, product name, and dock button from overlapping
  Minimize, Maximize, or Close.
- The desktop title-bar drag surface now excludes the active 260px or 80px
  sidebar width in both LTR and RTL layouts. The sidebar dock button therefore
  receives pointer input instead of the transparent native drag layer.
- `NavMenu` subscribes directly to `LayoutService.LayoutChanged`, refreshes its
  collapse/expand icon and accessibility labels immediately, and releases the
  event subscription when disposed.
- Settings now uses compact dropdowns for region and theme selection. Each
  region persists its own manual base-units-per-currency-unit exchange rate.
- Region/currency settings use a responsive two-card exchange layout:
  regional currency selection is isolated from the manual target-rate equation,
  and a live conversion preview updates while the rate is edited.
- The exchange-rate workflow now identifies Toman/IRT as the immutable
  accounting base currency. Selecting USD, TRY, or SAR defines the Toman value
  of one display-currency unit, for example `1 USD = 200,000 Toman`.
- Exchange-rate input accepts Latin, Persian, and Arabic digits, normalizes
  localized separators, and adds thousands grouping while the user types.
  Direct and reverse previews plus a compact thousand/million/billion reading
  make long values easier to verify before saving.
- Selecting Iran fixes the rate at `1 IRT = 1 Toman`, preventing stale or
  accidental preference values from changing the accounting base currency.
- All displayed financial values pass through `LanguageService.FormatCurrency`;
  monetary editors convert display currency back to base database values before
  save, so changing region never rewrites historical financial records.
- The application shell clips to the Windows monitor work area. Native
  `WM_GETMINMAXINFO` handling prevents a borderless maximized window from
  extending under the taskbar, while only `.page-content` scrolls.
- Header account, language, appearance, settings, and logout actions are
  consolidated into `ProfileMenu.razor`.
- Inventory/POS/command-palette product lookup uses normalized token and
  Levenshtein scoring through `FuzzySearch`.
- Reports expose CSV, Excel-compatible, and print-to-PDF export actions for the
  currently filtered invoice range.

### Compilation hardening

- Windows Debug build succeeds with zero warnings and zero errors.
- Windows Release build succeeds with zero warnings and zero errors.
- The current clean self-contained Windows x64 publish was regenerated under
  `artifacts/publish/win10-x64-sidebar-fix`; its EXE passed a launch smoke test
  and remained responsive.
- The June 12 visual regression check measured light-theme sidebar contrast
  above 6.4:1 and zero overlap between RTL brand content and window controls.
- EF Core design-time `dbcontext info` and `migrations list` both succeed.
- EF Core reports no pending model changes after
  `20260611164522_ProductionHardeningRbacSeedingAndProductMedia`.
- No `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls remain in C#,
  Razor, or XAML code-behind.
- Razor compilation blockers were resolved:
  - `InteractiveAreaChart` no longer uses Razor's reserved `<text>` pseudo-tag
    for SVG labels; axis labels use SVG `foreignObject` nodes.
  - `CommandPalette` uses a typed C# collection expression instead of invalid
    collection-initializer syntax.
- `App.xaml.cs` guards a nullable `Window.Page` before displaying the recovery
  alert, removing the final nullable warning.
- `ApplicationStartupService` owns a single idempotent initialization task,
  captures failures in `StartupState`, and writes diagnostics without blocking
  application creation.
- `StartupState` is thread-safe and publishes state changes without holding its
  synchronization lock while subscribers execute.
- Layout and localization event handlers coalesce queued renders and unsubscribe
  during disposal, preventing render cascades after navigation.
- Nullable and non-nullable `DateTime`/`DateOnly` properties now use separate,
  strongly typed EF value converters. All remain stored as invariant TEXT.
- DI registrations were audited:
  - `IDeviceFingerprintService` / `DeviceFingerprintService`: singleton.
  - `ILicenseValidator` / `LicenseValidator`: singleton.
  - `FirstRunState`: singleton.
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

### Hardware-bound licensing and onboarding

- Windows hardware identity is composed from available system UUID, motherboard
  serial, processor ID, and Windows MachineGuid values, normalized and hashed
  with SHA-256.
- A clean installation no longer stops at a manual license gate. When neither
  the singleton `LicenseConfigurations` row nor a legacy `license.dat` token
  exists, startup creates a device-bound local Free entitlement and continues
  directly to first-run administrator registration or login.
- The local entitlement uses a reserved `LOCAL1` integrity marker, is always
  evaluated as Free, and is accepted only from the SQLite singleton record.
  It cannot be pasted into the manual activation flow or elevated to Premium.
- Existing local or RSA license records are checked against the live hardware
  fingerprint. A mismatch routes to the localized Recovery and Renewal view
  with an explicit database-license/device mismatch message.
- Offline keys use an `AA1.payload.signature` format with RSA-3072 PSS/SHA-256.
  The application contains only the public key; the private signing key is not
  part of the project or publish output.
- Invalid, expired, or device-mismatched stored licenses are intercepted in
  `MainLayout` before login or application routes are rendered. Missing state
  on a clean database is provisioned automatically instead of blocking startup.
- Free licenses allow included themes. Midnight, Emerald, and Sunset are
  disabled until a valid Premium license is active.
- `FirstRunState` checks the migrated database asynchronously. A licensed
  installation with zero users renders `Register.razor`, which creates the
  initial PBKDF2 Administrator and signs in.
- The standalone issuer under `Tools/LicenseIssuer` was compiled and used to
  validate real Premium and Free licenses against the current device.
- The signing key generated for this installation is stored outside the
  workspace at
  `C:\Users\WebVajhegan\Desktop\AdvancedAccounting-LicenseSigningKey.pem`
  with an ACL granting only the current Windows user access.
- Active signed-license metadata is mirrored into the singleton
  `LicenseConfigurations` SQLite row. The signed `license.dat` file remains a
  backward-compatible local mirror.
- Managers can renew the license in Settings without restarting. A validated
  SQLite snapshot is written to `AppData\Backups` before the new key is
  persisted.
- Managers receive a dismissible warning at 14 days and a persistent critical
  alert at 3 days before expiration.
- License activation and renewal explicitly distinguish the 64-character
  hardware fingerprint from an RSA-signed `AA1.payload.signature` license.
  Pasting a fingerprint or malformed key returns a specific localized
  structural error before signature validation; whitespace/BOM sanitization
  and RSA-PSS verification remain unchanged.

### Final visual and navigation closure

- Native WinUI title-bar chrome and borders are disabled while the MAUI root is
  aligned over the title-bar reservation. The Blazor surface now reaches the
  physical top edge without the former black strip.
- Minimize, maximize/restore, and close controls remain physically fixed at the
  top-right in EN/FA/TR/AR. The MAUI page and BlazorWebView use a matching
  startup background to prevent a black flash or padding band.
- The global application header uses dedicated identity/tools groups with
  no-wrap, truncation, and responsive visibility rules for account, date,
  language, logout, and theme controls. Its localized local date/time refreshes
  once per minute without a page-level data reload.
- `LocalizedDateInput` replaces raw text entry in Reports and User Management
  with the native interactive date picker. The selected Gregorian domain value
  remains stable while localized date text is exposed as the control tooltip.
- Report filters share one baseline across LTR and RTL and the empty ledger
  state now includes an SVG visualization plus zero-value summary cards.
- Attendance tables in Reports and User Management show a high-contrast
  localized total-working-hours metric computed from the currently loaded date
  range, including elapsed time for an open session.
- `InteractiveAreaChart` now uses full-height nearest-point trackpad zones,
  a vertical crosshair, one active node, cursor-positioned regional tooltip,
  and a maximum of five X-axis labels to prevent date collisions.
- SVG dimensions and coordinates are serialized with invariant culture, so
  Persian/Arabic regional settings cannot produce invalid decimal attributes.
- Chart nodes, labels, and trackpad rectangles use separate render keys,
  eliminating the duplicate-key exception found during the live WebView test.
- `UiStateCache` provides keyed, type-safe, short-lived local UI caching with
  per-key concurrency gates and prefix invalidation.
- Dashboard, reports, inventory pages, POS catalog, purchase catalog, and the
  command palette use short-lived cached snapshots. Refresh/filter actions can
  force a reload.
- Inventory search is debounced by 250 ms. Product, purchase, and sales writes
  invalidate dashboard/report/inventory/catalog cache groups immediately.
- Inventory pagination now accepts `InventoryFilterParams` and applies name,
  SKU, barcode, created/modified date, aggregate warehouse stock range, and
  active/inactive filters inside the EF query before `Count`, `Skip`, and
  `Take`.
- Financial and quantity inputs now expose explicit decimal `inputmode` and
  numeric patterns. A MutationObserver-backed browser guard applies the same
  invariant to dynamically rendered number inputs and blocks exponent/sign
  characters.
- The global Ctrl+K command palette supports cached product lookup, dashboard,
  sales, purchases, inventory, reports, settings, and direct EN/FA/TR/AR
  language switching.
- Final validation completed on June 12, 2026:
  - Windows Release build: zero warnings and zero errors.
  - iOS Debug build: zero warnings and zero errors.
  - MacCatalyst Debug build: zero warnings and zero errors.
  - Android source validation is blocked on this machine only by missing
    Android SDK error `XA5300`.
  - License issuer Release build: zero warnings and zero errors.
  - EF pending-model check: no changes since
    `20260612090746_AddPublicSignupAndLicenseConfiguration`.
  - The complete migration chain, including the new public-signup/license
    migration, applied successfully to an isolated temporary SQLite database.
  - `node --check` passed for `wwwroot/js/erp-shell.js`.
  - MAUI/WinUI XAML files parsed successfully as XML.
  - `git diff --check` passed.
  - Live WebView diagnostics reported zero Blazor error events.
  - The Windows process remained responsive after startup.
  - Signed Premium activation, Free feature gating, manager login, inventory
    stock/date queries, and Premium theme application passed live tests.
  - Midnight contrast measured 14.48:1 for primary text on surface, 7.92:1
    for muted text, and 4.96:1 for text on the primary color.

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

- QA seeding is disabled by default so a new commercial installation reaches
  first-run manager registration.
- `DatabaseSeeder.SeedDatabaseAsync` runs only when
  `ADVANCED_ACCOUNTING_ENABLE_QA_SEED=true`, after migration, legacy stock
  migration, and schema validation.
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
- These fixed QA credentials must never be enabled in a customer production
  installer.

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
- Database initialization now starts after window creation through an
  idempotent background coordinator. Exceptions are:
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
- `App.xaml.cs` observes attendance-session shutdown asynchronously. The custom
  close command awaits logout before closing the native window.
- Backup export and restore use asynchronous gates and worker-thread file/SQLite
  operations rather than blocking the UI synchronization context.
- The latest Release binaries and the self-contained Windows x64 publish output
  include the startup, licensing, WebView2, UI, and database hardening fixes.

### Culture-invariant persistence

- `AppDbContext.OnModelCreating` applies global EF value converters to every
  `DateTime`, nullable `DateTime`, `DateOnly`, and nullable `DateOnly` property.
- `DateTime` values are stored as ISO 8601 UTC strings using invariant culture.
- `DateOnly` values are stored as invariant `yyyy-MM-dd` strings.
- Existing standard SQLite date strings are read with invariant parsing, so OS
  Persian/Arabic/custom calendars cannot change EF date interpretation.
- The current EF model is synchronized with
  `20260612090746_AddPublicSignupAndLicenseConfiguration`; that existing
  migration must be applied to operational databases before publishing.

### RBAC and user security

- `AppUser` supports unique case-insensitive username and optional
  case-insensitive email, full name, password hash, Sales Manager/Salesperson
  role, active state, and sync metadata.
- Passwords use PBKDF2-SHA256 with:
  - Random 128-bit salt.
  - 210,000 iterations.
  - 256-bit derived hash.
  - Constant-time verification.
- The one-time initial-manager flow is enabled only while the user table is
  empty.
- The public sign-up form is available only after an active manager exists.
  Email is mandatory for this flow, username/email duplicates include
  soft-deleted rows, and the service always assigns `Salesperson` regardless of
  client input.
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
- Existing installations expose `SignUp.razor` from the login card. Successful
  registration hashes the password with the existing PBKDF2 provider and signs
  the new Salesperson in.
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
|   `-- Migrations/
|       `-- 20260612090746_AddPublicSignupAndLicenseConfiguration.cs
|-- Components/
|   |-- Layout/
|   |   |-- MainLayout.razor
|   |   |-- NavMenu.razor
|   |   |-- LanguageDropdown.razor
|   |   |-- ProfileMenu.razor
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
|       |-- LicenseActivation.razor
|       |-- LicenseSettings.razor
|       |-- LocalizedDateInput.razor
|       |-- LoginPanel.razor
|       |-- NotificationCenter.razor
|       |-- Register.razor
|       |-- SignUp.razor
|       `-- SkeletonTable.razor
|-- Modules/
|   |-- Core/
|   |   |-- Models/
|   |   |   |-- AppUser.cs
|   |   |   |-- AttendanceLog.cs
|   |   |   |-- ChartPoint.cs
|   |   |   |-- UserRole.cs
|   |   |   |-- AuditLog.cs
|   |   |   |-- LicenseActivationResult.cs
|   |   |   |-- LicenseConfiguration.cs
|   |   |   |-- LicenseModel.cs
|   |   |   |-- LicenseRenewalResult.cs
|   |   |   |-- LicenseStatus.cs
|   |   |   |-- LicenseType.cs
|   |   |   |-- PagedResult.cs
|   |   |   |-- RegionalSettings.cs
|   |   |   |-- Reminder.cs
|   |   |   `-- SystemNotification.cs
|   |   |-- Data/
|   |   |   |-- DatabaseSeeder.cs
|   |   |   `-- DataMigrationHelper.cs
|   |   |-- Services/
|   |   |   |-- ApplicationStartupService.cs
|   |   |   |-- AuthenticationService.cs
|   |   |   |-- DeviceFingerprintService.cs
|   |   |   |-- FirstRunState.cs
|   |   |   |-- IAuthenticationService.cs
|   |   |   |-- IDeviceFingerprintService.cs
|   |   |   |-- ILicenseValidator.cs
|   |   |   |-- IUserService.cs
|   |   |   |-- LicenseRenewalService.cs
|   |   |   |-- LicenseKeyNormalizer.cs
|   |   |   |-- LicenseValidator.cs
|   |   |   |-- UserService.cs
|   |   |   |-- PasswordHasher.cs
|   |   |   |-- ISalesAnalyticsService.cs
|   |   |   |-- SalesAnalyticsService.cs
|   |   |   |-- StartupState.cs
|   |   |   |-- UiStateCache.cs
|   |   |   |-- DatabaseInitializationService.cs
|   |   |   |-- IBackupService.cs
|   |   |   |-- ProductionTranslationCatalog.cs
|   |   |   |-- RefactoringTranslationCatalog.cs
|   |   |   |-- CommercializationTranslationCatalog.cs
|   |   |   |-- SecurityTranslationCatalog.cs
|   |   |   |-- VisualTranslationCatalog.cs
|   |   |   |-- LanguageService.cs
|   |   |   |-- RegionService.cs
|   |   |   |-- BackupService.cs
|   |   |   |-- CloudBackupService.cs
|   |   |   `-- WindowService.cs
|   |   `-- Utils/
|   |       `-- FuzzySearch.cs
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
|   |   |   |-- InventoryDateField.cs
|   |   |   |-- InventoryFilterParams.cs
|   |   |   |-- InventoryOperationalStatus.cs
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
|   |   |-- ReportExportService.cs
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
|-- Tools/
|   `-- LicenseIssuer/
|       |-- LicenseIssuer.csproj
|       `-- Program.cs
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

There are no pending EF model changes and no new migration should be generated.
Migration `20260612090746_AddPublicSignupAndLicenseConfiguration` is applied by
the startup migration pipeline when an older operational database is opened.
The current Windows x64 output is already available under
`artifacts/publish/win10-x64-sidebar-fix`; no new migration is required for local
auto-provisioning.

The Administrator enum value does not require a schema migration because
`AppUser.Role` is stored as an integer. Startup performs an idempotent data
upgrade: when an older database has no active Administrator, its oldest active
Sales Manager is promoted once.

After publishing:

1. Back up the external RSA private key in an encrypted administrative vault.
   Never place it in the project, installer, or customer publish directory.
2. Launch the customer build. A clean database silently receives a local,
   device-bound Free entitlement, then opens the one-time administrator
   registration form without a manual license step.
3. Issue an RSA-signed Premium or replacement key with `Tools/LicenseIssuer`
   only when upgrading, renewing, or recovering after a hardware change.
4. Verify public staff registration creates only a Salesperson, rejects
   duplicate username/email values, and records attendance after automatic
   sign-in.
5. Issue a short-lived QA license to verify the 14-day dismissible and 3-day
   persistent alerts, then renew it from Settings and confirm a timestamped
   snapshot appears under `AppData\Backups`.
6. For QA only, set `ADVANCED_ACCOUNTING_ENABLE_QA_SEED=true` before the first
   launch and log in with both documented QA accounts.
7. Verify exactly 15 products, 3 low-stock rows, 48 sales invoices, 12 purchase
   invoices, 120 ledger entries, and localized product images.
8. Test manager/salesperson login, attendance logout,
   product-price denial, salesperson creation/deactivation, invoice creator
   attribution, localized attendance, and recovery alert behavior.
9. Verify direct EXE launch under Persian, English, Turkish, and Arabic Windows
   regional settings.
10. Keep and distribute the entire `publish` directory, not the EXE alone.

## 4. Technical Decisions Made

- User and attendance records inherit `SyncEntity` to retain the project-wide
  cloud migration contract.
- Password hashing is isolated in `PasswordHasher`; no plaintext password is
  stored or logged.
- Initial administrator creation is a separate one-time operation because
  normal user mutations require an already authenticated manager.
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
- Administrators may assign every defined role. Sales Managers may create or
  deactivate Salespersons only and cannot enumerate unrelated manager or
  administrator accounts.
- Region exchange rates are presentation/input conversion settings. Persisted
  invoice, ledger, inventory, and product values remain in one stable base unit
  to avoid cumulative conversion drift.
- Report CSV uses UTF-8 BOM for Persian/Arabic compatibility. Excel export uses
  a self-contained Excel-compatible HTML workbook, and PDF export opens the
  native print pipeline so the user can select Microsoft Print to PDF.
- Global invariant date converters are centralized in `AppDbContext` so every
  current and future mapped date receives the same storage rule.
- Startup initialization does not execute synchronously inside
  `CreateMauiApp`. A single background task publishes loading, ready, or
  recovery state while the native window remains responsive.
- Database initialization and license validation share one detached startup
  pipeline; first-run user detection executes only after migrations complete.
- Asymmetric signatures were selected instead of an embedded symmetric secret,
  so customers cannot derive a signing key from the published application.
- First-run auto-provisioning does not embed or emulate the RSA private key.
  It creates a reserved, integrity-checked local Free entitlement bound to the
  current fingerprint; only externally signed `AA1` keys can activate Premium
  or recover a database moved to different hardware.
- The signed license key is persisted in the singleton SQLite
  `LicenseConfigurations` row. `license.dat` remains a compatibility mirror;
  editing either payload cannot forge a valid RSA signature.
- Public registration is a separate service operation from manager-created
  staff. It requires an existing active manager but never trusts a client role
  and always assigns `Salesperson`.
- Pre-renewal backup is enforced in `LicenseRenewalService` after RSA/device
  validation and before SQLite license persistence, so invalid keys do not
  create backups and failed backups do not alter the active license.
- QA seed data is opt-in by environment variable to keep production onboarding
  and deterministic test fixtures compatible.
- Schema validation explicitly detects the common case where the model changed
  but no migration was generated, which EF `Migrate()` alone cannot detect.
- Build and live application validation were executed after the hardening
  changes. Database-update and publish remain explicit user deployment steps.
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
- Theme injection derives readable foreground, muted, accent, border, and
  on-primary colors at runtime and enforces WCAG-oriented contrast fallbacks.
- Sidebar colors are derived separately from page surfaces because a
  translucent light-theme sidebar cannot safely reuse page-muted text colors.
  RTL collision avoidance uses vertical chrome clearance instead of consuming
  the narrow sidebar's horizontal brand space.
- Inventory filters remain query objects outside the UI so future HTTP
  repositories can map the same contract to API query parameters.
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
- Debug and Release compilation, EF design-time diagnostics, and a live Windows
  startup/WebView check are successful on the current source. Only the final
  deployment database-update and publish sequence remains.
- UI caching is intentionally short-lived and stores detached read snapshots.
  Every operation that changes product, stock, invoice, or purchase data
  invalidates all dependent cache prefixes before reloading the screen.
- Date entry uses the native browser date picker for reliable interaction.
  Domain and repository layers continue receiving Gregorian `DateTime` values;
  Jalali conversion remains a display-formatting concern.
- `WEBVIEW2_USER_DATA_FOLDER` is assigned at the first executable statement of
  `MauiProgram.CreateMauiApp()` under `#if WINDOWS`. Keeping the WebView profile
  in per-user LocalAppData respects normal Windows ACL boundaries while leaving
  licensing, SQLite, signup, and theme initialization unchanged.
- License syntax classification runs only as a preflight UX check. A
  structurally valid key must still pass RSA-PSS/SHA-256 signature, expiration,
  and fixed-time device matching checks before any configuration is persisted.
- Attendance totals are calculated from the same row-level duration function
  used by the grid, preventing disagreement between summary and detail values.
