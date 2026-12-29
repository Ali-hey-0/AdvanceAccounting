<div align="center">

# 🪐 Orbit Accounting

### Offline-first accounting, sales and inventory for Windows
Your data stays on your computer. No server, no monthly cloud account.

[![Download](https://img.shields.io/badge/⬇_Download-orbit.exe-2563eb?style=for-the-badge)](../../releases/latest)

![.NET](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)
![MAUI Blazor](https://img.shields.io/badge/MAUI-Blazor_Hybrid-512BD4?logo=blazor&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-local-003B57?logo=sqlite&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078D6?logo=windows&logoColor=white)
![Languages](https://img.shields.io/badge/UI-EN_·_FA_·_TR_·_AR-16a34a)

**English** · [فارسی](README.fa.md)

</div>

<!-- Add screenshots here, then remove this comment:
<img src="docs/images/dashboard.png" alt="Dashboard" width="100%">
<img src="docs/images/sales.png" alt="Sales invoice" width="49%"> <img src="docs/images/inventory.png" alt="Inventory" width="49%">
-->

---

## 💡 Why Orbit?

Small shops need to sell, track stock and know their profit, even when the internet is down. Orbit does that in one desktop app, with a right-to-left interface as a first-class citizen.

## ✨ Features

### 🧾 Sales
- Invoice screen with cash, card and credit payments
- Retail, wholesale and partner price tiers
- Discounts, tax and shipping
- Customer club with Bronze, Silver and Gold tiers
- Printing to 58 mm and 80 mm thermal, A5 and A4
- Automatic, balanced double-entry journal for each invoice

### 📦 Inventory and purchasing
- Product catalog with images and barcode generation
- Stock tracked per warehouse
- Purchase invoices
- Low-stock alerts and reorder points
- Fuzzy product search that tolerates typos

### 📊 Dashboard and reports
- Today's sales and profit, top products and payment breakdown
- Upcoming cheques for the next 30 days
- Profit and loss with **FIFO** or **weighted average** costing
- Export to CSV, Excel-compatible files and print-to-PDF

### 👥 Team and security
- Administrator, Sales Manager and Salesperson roles
- PBKDF2 password hashing
- Attendance log based on sign-in and sign-out
- Audit log for key operations

### 🌍 Built for the region
- English, Persian, Turkish and Arabic, with RTL layouts
- Gregorian, Persian (Jalali) and Hijri calendars
- Toman base currency, with USD, TRY and SAR display at your exchange rate

### 🎨 Experience
- `Ctrl` + `K` command palette
- Light and Dark themes, plus Midnight, Emerald and Sunset with Premium
- Database backup and restore from Settings
- Recovery screen if startup fails

## 🚀 Install

**Requirements:** Windows 10 (1809 or later) or Windows 11, x64, with the Microsoft Edge WebView2 Runtime.

1. Download `orbit.exe` from [**Releases**](../../releases/latest).
2. Run it. If Windows SmartScreen appears, check that the file came from this repository before continuing.
3. On first launch, create the administrator account.

No license key is needed to start: a local **Free** license bound to your device is created automatically.

## 🔑 Licensing

| | Free | Premium |
|---|---|---|
| Core accounting, sales and inventory | ✅ | ✅ |
| Light and Dark themes | ✅ | ✅ |
| Midnight, Emerald and Sunset themes | ❌ | ✅ |

Premium keys are verified **offline** (RSA-3072 signature) and bound to one device. To get or renew one, copy your device fingerprint from **Settings** and contact the maintainer.

## 🏗 Architecture

A modular monolith inside a .NET MAUI Blazor Hybrid shell.

```mermaid
flowchart TD
    UI[Blazor UI<br/>pages and components] --> S[Services]
    S --> R[Repositories]
    R --> EF[EF Core 9]
    EF --> DB[(Local SQLite)]
    S --> P[Windows printing]
    S --> B[Backup and licensing]
```

```text
Components/     Blazor pages, layout and shared UI
Modules/
  Core/         Auth, licensing, backup, localization, themes
  Sales/        Invoices and printing
  Inventory/    Products, warehouses, purchases, barcodes
  Financial/    Ledger, fiscal years, cheques, analytics
  CRM/          Customer club and loyalty
  Reports/      Queries and exports
Data/           DbContext and migrations
Tools/          License issuer
```

## 🛠 Build from source

You need Windows, the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and the MAUI workload.

```powershell
git clone https://github.com/Ali-hey-0/Orbit-Accounting.git
cd Orbit-Accounting
dotnet workload restore .\AdvancedAccounting.csproj
dotnet restore .\AdvancedAccounting.csproj
dotnet build .\AdvancedAccounting.csproj -f net9.0-windows10.0.19041.0 -c Release
```

Database migrations are applied automatically when the app starts.

## 🗺 Status and roadmap

Orbit is an **MVP**. Some foundations exist in code but have no screen yet:

- [ ] Cheque entry and status management
- [ ] Operational expense entry
- [ ] Invoice voiding with reversal journal
- [ ] Stock transfer between warehouses
- [ ] Reminders
- [ ] Encrypted cloud backup
- [ ] Real SMS provider (only a debug logger today)
- [ ] Automated tests and CI

## 🔐 Data and security

- The database and manual backups are **not encrypted**. Protect the Windows account and store backups safely.
- Anyone at the sign-in screen can register a Salesperson account.
- Please report vulnerabilities privately to the maintainer.

## 🤝 Contributing

Issues and pull requests are welcome. The roadmap above is a good place to start.

---

<div align="center">

**If Orbit is useful to you, a ⭐ helps others find it.**

Built by [Ali Heydari](https://github.com/Ali-hey-0) · [Blog](https://abedini.me/fa)

</div>
