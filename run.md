# Final Validation, Database Update, And Windows Publish

The consolidated migration
`20260611164522_ProductionHardeningRbacSeedingAndProductMedia` already exists.
Do not create it again. The final UI/performance polish was intentionally not
built inside the Codex thread, so the following commands are the authoritative
local validation and deployment sequence.

Open PowerShell in the project directory:

```powershell
cd "C:\Users\WebVajhegan\Desktop\vs code\AdvancedAccounting"
```

Restore the repository-pinned EF Core 9 tool and NuGet dependencies:

```powershell
dotnet tool restore
dotnet restore .\AdvancedAccounting.csproj
```

Confirm the EF migration state:

```powershell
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

The current phase changes no EF model. If the second command reports no pending
changes, continue directly. Only if it explicitly reports pending model changes,
create one additional migration:

```powershell
dotnet ef migrations add FinalProductionClosure_20260611 `
  --project .\AdvancedAccounting.csproj `
  --startup-project .\AdvancedAccounting.csproj `
  --framework net9.0-windows10.0.19041.0 `
  --configuration Release `
  --output-dir Data\Migrations
```

Review any newly generated migration before continuing. It must never drop
operational invoice, stock, user, attendance, or ledger data.

Apply the reviewed migrations to the design-time local SQLite database:

```powershell
dotnet ef database update `
  --project .\AdvancedAccounting.csproj `
  --startup-project .\AdvancedAccounting.csproj `
  --framework net9.0-windows10.0.19041.0 `
  --configuration Release
```

Compile the optimized Windows Release target:

```powershell
dotnet build .\AdvancedAccounting.csproj `
  -f net9.0-windows10.0.19041.0 `
  -c Release
```

Create the unpackaged, self-contained Windows x64 release:

```powershell
dotnet publish .\AdvancedAccounting.csproj `
  -f net9.0-windows10.0.19041.0 `
  -c Release `
  -p:RuntimeIdentifierOverride=win10-x64 `
  -p:WindowsPackageType=None `
  -p:WindowsAppSDKSelfContained=true `
  --self-contained true
```

After publishing, run:

```text
bin\Release\net9.0-windows10.0.19041.0\win10-x64\publish\AdvancedAccounting.exe
```

Keep and distribute the complete `publish` directory. The `.exe` depends on
the other files in that directory.

The application applies pending EF Core migrations to its own local SQLite
database during startup. `dotnet ef database update` is not required for the
published application.

If database initialization fails, the application now opens in recovery mode
instead of closing silently. Diagnostics are written to:

```text
%LOCALAPPDATA%\Packages\<application-package>\LocalState\app-error.log
```

For the current unpackaged build, the exact application-data directory can
vary by Windows App SDK identity. The recovery dialog displays the resolved
absolute log path.
