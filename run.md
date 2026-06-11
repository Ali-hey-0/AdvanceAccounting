# Windows Publish

> Current blocker: generate and review the pending EF Core 9 migration for
> `GeneralLedgerEntries` before publishing. The publish command below should
> not be run while the model snapshot is behind the current model.

Open PowerShell in the project directory:

```powershell
cd "C:\Users\WebVajhegan\Desktop\vs code\AdvancedAccounting"
```

Create the unpackaged Windows x64 release:

```powershell
dotnet publish .\AdvancedAccounting.csproj -f net9.0-windows10.0.19041.0 -c Release -p:RuntimeIdentifierOverride=win10-x64 -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true
```

After publishing, run:

```text
bin\Release\net9.0-windows10.0.19041.0\win10-x64\publish\AdvancedAccounting.exe
```

Keep and distribute the complete `publish` directory. The `.exe` depends on
the other files in that directory.

The application applies pending EF Core migrations to its local SQLite
database during startup. Do not run `dotnet ef database update` for normal
installation.

dotnet publish .\AdvancedAccounting.csproj -f net9.0-windows10.0.19041.0 -c Release -p:RuntimeIdentifierOverride=win10-x64 -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true
