# Final Windows Migration, Licensing, Build, And Publish

Validated on June 12, 2026:

- Windows Release build: zero warnings and zero errors.
- iOS Debug build: zero warnings and zero errors.
- MacCatalyst Debug build: zero warnings and zero errors.
- License issuer Release build: zero warnings and zero errors.
- EF Core: no pending model changes.
- Latest migration:
  `20260612090746_AddPublicSignupAndLicenseConfiguration`.
- Signed Free/Premium activation and live WebView checks passed.

Do not create another migration for the current source. Apply the existing
pending migration before publishing.

## 1. Restore And Validate

```powershell
cd "C:\Users\WebVajhegan\Desktop\vs code\AdvancedAccounting"

dotnet workload restore .\AdvancedAccounting.csproj
dotnet tool restore
dotnet restore .\AdvancedAccounting.csproj

dotnet ef migrations list `
  --project .\AdvancedAccounting.csproj `
  --startup-project .\AdvancedAccounting.csproj `
  --framework net9.0-windows10.0.19041.0 `
  --configuration Release

dotnet ef migrations has-pending-model-changes `
  --project .\AdvancedAccounting.csproj `
  --startup-project .\AdvancedAccounting.csproj `
  --framework net9.0-windows10.0.19041.0 `
  --configuration Release
```

The final EF command must report:

```text
No changes have been made to the model since the last migration.
```

Apply all existing migrations:

```powershell
dotnet ef database update `
  --project .\AdvancedAccounting.csproj `
  --startup-project .\AdvancedAccounting.csproj `
  --framework net9.0-windows10.0.19041.0 `
  --configuration Release
```

## 2. Production Or QA Startup

Production installations must leave QA seeding disabled:

```powershell
Remove-Item Env:ADVANCED_ACCOUNTING_ENABLE_QA_SEED `
  -ErrorAction SilentlyContinue
```

Only for a new disposable QA database:

```powershell
$env:ADVANCED_ACCOUNTING_ENABLE_QA_SEED = "true"
```

With production seeding disabled, a clean licensed database displays the
one-time administrator registration form. After the first manager exists,
standard staff may register from the sign-in screen. Public registration always
creates the lower-privileged Salesperson role.

## 3. Build Application And Issuer

```powershell
dotnet build .\AdvancedAccounting.csproj `
  -f net9.0-windows10.0.19041.0 `
  -c Release `
  --no-restore

dotnet build .\Tools\LicenseIssuer\LicenseIssuer.csproj `
  -c Release `
  --no-restore
```

## 4. Issue An Offline License

The private RSA key is outside the repository:

```text
C:\Users\WebVajhegan\Desktop\AdvancedAccounting-LicenseSigningKey.pem
```

Back it up in an encrypted administrative vault. Never distribute it with the
application.

Launch the application once and copy its 64-character device fingerprint.
Then issue a license:

```powershell
$fingerprint = "PASTE_TARGET_DEVICE_FINGERPRINT"
$expirationUtc = "2027-12-31T23:59:59Z"
$privateKey = `
  "C:\Users\WebVajhegan\Desktop\AdvancedAccounting-LicenseSigningKey.pem"

dotnet run `
  --project .\Tools\LicenseIssuer\LicenseIssuer.csproj `
  -c Release `
  --no-build `
  -- $fingerprint Premium $expirationUtc $privateKey
```

Replace `Premium` with `Free` when required. Paste the generated `AA1...` value
into the target application's activation page. Existing managers can also apply
a renewed key from Settings. The renewal workflow creates a consistent SQLite
snapshot under `AppData\Backups` before changing the active license.

## 5. Publish The Windows EXE

```powershell
dotnet publish .\AdvancedAccounting.csproj `
  -f net9.0-windows10.0.19041.0 `
  -c Release `
  -p:RuntimeIdentifierOverride=win10-x64 `
  -p:WindowsPackageType=None `
  -p:WindowsAppSDKSelfContained=true `
  -p:PublishSingleFile=false `
  --self-contained true `
  --no-restore `
  -o .\artifacts\publish\win10-x64
```

Run:

```powershell
.\artifacts\publish\win10-x64\AdvancedAccounting.exe
```

Distribute the complete `artifacts\publish\win10-x64` directory, not only the
`.exe`. The application applies existing migrations to its AppData database
during startup and enters recovery mode if initialization fails.
