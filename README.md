<div align="center">

<img src="pharmacy-management-system/wwwroot/images/branding/nova-logo.svg" alt="Pharmacie Nova" width="280" />

# Pharmacie Nova

**Pharmacy operations, inventory and financial management — in one unified workspace.**

A full-stack academic software engineering project built with **ASP.NET Core MVC**, **.NET 10** and **SQL Server**.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![CSharp](https://img.shields.io/badge/C%23-239120?style=flat-square)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL_Server-Express-CC2927?style=flat-square)
![EF Core](https://img.shields.io/badge/EF_Core-10.0.15-512BD4?style=flat-square)
![Tests](https://img.shields.io/badge/Testing-xUnit-059669?style=flat-square)
![Academic project](https://img.shields.io/badge/Project-Academic-064E3B?style=flat-square)
![Interface](https://img.shields.io/badge/UI-Français-64748B?style=flat-square)

[Overview](#overview) · [Product tour](#product-tour) · [Features](#features) · [Architecture](#architecture) · [Quick start](#quick-start) · [Testing](#testing)

</div>

---

## Overview

Pharmacie Nova models the day-to-day operations of a pharmacy: medicine procurement, batch-level inventory, sales at the counter, payments, billing, stock control and management reporting. It combines an original visual identity with transactional business services and a relational SQL Server database.

Designed as an academic engineering project, Nova demonstrates the complete development lifecycle, from UML domain modeling and database design to MVC implementation, security, automated testing and a reproducible demonstration environment.

**Key differentiators:** FEFO stock allocation, expiration-aware sales, partial payments, historical invoice snapshots, controlled refunds, physical inventory reconciliation and an append-only activity journal.

## Product tour

The screenshots below are actual application captures from the documented visual audit, using synthetic test data.

### Operational dashboard

![Nova dashboard](docs/screenshots/nova-tableau-de-bord.png)

### Point of sale

![Nova point of sale](docs/screenshots/nova-point-de-vente.png)

### Authentication and dark mode

<table>
<tr>
<td width="50%"><img src="docs/screenshots/nova-connexion-bureau.png" alt="Nova login page" /></td>
<td width="50%"><img src="docs/screenshots/nova-tableau-de-bord-sombre.png" alt="Nova dashboard in dark mode" /></td>
</tr>
</table>

### Responsive experience

<p align="center">
<img src="docs/screenshots/nova-connexion-mobile.png" alt="Mobile login" width="250" />
&nbsp;&nbsp;
<img src="docs/screenshots/nova-tableau-de-bord-mobile.png" alt="Mobile dashboard" width="250" />
</p>

The French-language interface features original SVG branding, persistent light/dark themes, responsive navigation, keyboard-accessible controls and global search with `Ctrl+K`.

See the [visual quality audit](docs/audit-visuel.md) for detailed coverage.

## Features

| Domain | Implemented capabilities |
| :--- | :--- |
| **Dashboard** | Financial and inventory KPIs, six charts, date filters, recent operations and stock alerts |
| **Medicine catalogue** | Categories, unique product identifiers, barcodes, selling prices and alert thresholds |
| **Inventory** | Batch tracking, expiration checks, FEFO allocation, movement history and physical stock counts |
| **Procurement** | Supplier management, purchase lines, validation and transactional stock replenishment |
| **Point of sale** | Barcode search, category filters, dynamic cart, live availability and server-side validation |
| **Sales & payments** | Sale lifecycle, optional customer association, partial payments and outstanding balances |
| **Billing** | Downloadable A4 invoices, 80 mm PDF receipts, invoice history and billing snapshots |
| **Returns** | Controlled returns, credit and refund calculation, non-sellable quarantine |
| **Finance** | Date-filtered reports, expense recording and cancellation, Excel/CSV/PDF exports |
| **Customers** | Customer records and purchase history; walk-in sales without registration |
| **Notifications** | Inventory alerts, per-user read/unread status and unread counts |
| **Administration** | User and role management, pharmacy settings, append-only audit journal and verified database backups |

### Core business workflow

```mermaid
flowchart LR
    A[Supplier] --> B[Procurement]
    B --> C[Validation]
    C --> D[Batch inventory]
    D --> E[FEFO allocation]
    E --> F[Validated sale]
    F --> G[Payments]
    F --> H[Invoice / receipt]
    F --> I[Controlled return]
    I --> J[Non-sellable quarantine]
    C --> K[Stock movement journal]
    F --> K
    I --> K
```

### Business invariants

- Expired or unavailable batches cannot be allocated to a sale.
- Validating a procurement increases inventory; validating a sale deducts inventory. Transactional checks prevent repeated application and invalid quantities.
- FEFO prioritizes eligible batches with the earliest expiration dates.
- Monetary calculations use decimal values; payments cannot exceed the permitted balance.
- Refunds are limited by eligible returned quantities and refundable amounts.
- Returned medicines do not automatically re-enter sellable stock.
- Physical inventory approval rejects stale counts when the stock has changed since counting began.
- Issued invoices preserve their recorded billing details rather than changing with later edits.

## Architecture

Nova follows **Model–View–Controller (MVC)** with a dedicated business-service layer. Controllers orchestrate requests, Razor renders views, services enforce operational rules, and EF Core persists the domain model in SQL Server.

```mermaid
flowchart TD
    UI["Browser · Razor views · CSS · JavaScript"] --> C["MVC controllers"]
    C --> V["View models & validation"]
    C --> S["Business services"]
    C --> DB["ApplicationDbContext"]
    S --> DB
    C -.-> AUTH["Authentication · RBAC · session validation"]
    S --> DOC["PDF / Excel / CSV generation"]
    DB --> EF["Entity Framework Core"]
    EF --> SQL[("SQL Server")]
```

### Service layer

| Service / component | Responsibility |
| :--- | :--- |
| `VenteService` · `FefoAllocator` | Sale lifecycle and batch allocation |
| `ApprovisionnementService` | Procurement validation and stock replenishment |
| `PaiementService` · `SaleAccounting` | Payment rules and balance calculations |
| `InventoryService` · `PhysicalInventoryService` | Availability, alerts and physical reconciliation |
| `ReturnsService` | Controlled returns and refund handling |
| `BillingDocuments` · `FinancialReports` | Invoices, receipts and financial exports |
| `DashboardService` | Operational and financial indicators |
| `AuthService` · `CurrentUserService` | Authentication and authenticated-user context |
| `OperationsLog` · `DatabaseBackups` | Activity traceability and verified SQL Server backups |
| `DemoDataSeeder` · `DemoHistory` · `DemoCatalog` | Repeatable synthetic demonstration data |

### Repository structure

```text
pharmacy-management-system/
├── docs/
│   ├── audit-visuel.md
│   └── screenshots/
├── pharmacy-management-system.slnx
├── pharmacy-management-system/
│   ├── Controllers/           HTTP request handling
│   ├── Data/                  EF Core context
│   ├── Migrations/            Database schema evolution
│   ├── Models/                Domain entities
│   ├── Security/              Authorization and session policies
│   ├── Services/              Business logic and document generation
│   ├── ViewModels/            Presentation and input models
│   ├── Views/                 Razor UI
│   ├── wwwroot/               CSS, JavaScript and branding
│   ├── Properties/            Launch profiles
│   └── Program.cs             Dependency injection and HTTP pipeline
├── pharmacy-management-system.Tests/
│   ├── BusinessRulesTests.cs
│   ├── AdvancedOperationsTests.cs
│   ├── SqlOperationsTests.cs
│   └── DemoDataSeederTests.cs
└── README.md
```

### Technology stack

| Layer | Technology |
| :--- | :--- |
| Runtime | C# / .NET 10 |
| Web application | ASP.NET Core MVC, Razor |
| Interface | Bootstrap, CSS, JavaScript, Chart.js, SVG |
| Persistence | EF Core 10.0.15, SQL Server Express |
| PDF generation | PDFsharp 6.2.4 |
| Spreadsheet exports | ClosedXML 0.105.1 |
| Security | Cookie authentication, password hashing, RBAC, antiforgery |
| Quality assurance | xUnit, EF Core InMemory and SQL Server integration tests |
| Tooling | Visual Studio Community 2026, VS Code, Git, .NET CLI |

## Database design

The core UML model consists of 12 entities, extended by 10 operational entities for billing, inventory, returns, finance, notifications, settings, audit and backups.

```mermaid
erDiagram
    Role ||--o{ Utilisateur : assigns
    Categorie ||--o{ Medicament : classifies
    Medicament ||--o{ Lot : contains
    Fournisseur ||--o{ Approvisionnement : supplies
    Utilisateur ||--o{ Approvisionnement : records
    Approvisionnement ||--o{ LigneApprovisionnement : contains
    Lot ||--o{ LigneApprovisionnement : references
    Utilisateur ||--o{ Vente : records
    Client o|--o{ Vente : optional_customer
    Vente ||--o{ LigneVente : contains
    Lot ||--o{ LigneVente : references
    Vente ||--o{ Paiement : receives
```

*Core entity relationships only; the extended schema is defined in* [ApplicationDbContext.cs](pharmacy-management-system/Data/ApplicationDbContext.cs) *and the* [EF Core migrations](pharmacy-management-system/Migrations/).

The optional customer relationship supports anonymous counter sales without requiring a customer account.

## Security and access control

| Role | Primary responsibilities |
| :--- | :--- |
| **Administrateur** | System administration, stock and commercial management, financial oversight, audit and backup |
| **Pharmacien** | Medicine catalogue, stock, procurement and commercial operations |
| **Caissier** | Counter sales, customer records and payments; restricted stock and administration access |

Authorization policies are enforced server-side, rather than relying on hidden navigation elements.

Security mechanisms include:

- Password hashing using ASP.NET Core's password hasher.
- Secure, HTTP-only, SameSite authentication cookies and HTTPS.
- Login rate limiting, account status checks and security-stamp session validation.
- Mandatory password changes and administrative password management.
- Antiforgery validation for state-changing MVC requests.
- Transaction attribution to authenticated employees.
- SQL Server-enforced append-only audit journal.
- Password-confirmed administrator backups using SQL Server checksums and `RESTORE VERIFYONLY`.

These controls support an academic demonstration; they are not a certification of production security or regulatory compliance.

## Quick start

### Prerequisites

- Windows with the **.NET 10 SDK**.
- A running SQL Server Express instance, normally `.\SQLEXPRESS`, with sufficient local database permissions.
- Git.
- Visual Studio Community 2026 with the ASP.NET and web development workload, or VS Code with C# tooling.

### 1. Clone and build

Run the following commands in PowerShell from the repository root after cloning:

```powershell
git clone https://github.com/admoujta/pharmacy-management-system.git
cd pharmacy-management-system
dotnet restore
dotnet build
dotnet dev-certs https --trust
```

### 2. Configure the development database

The committed Development configuration uses the isolated database `PharmacyNovaDemo` on local SQL Server Express with Windows authentication.

If your local instance differs, set a development-only connection string:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=PharmacyNovaDemo;Trusted_Connection=True;TrustServerCertificate=True;" --project .\pharmacy-management-system
```

The certificate trust option is intended only for local development. Do not commit credentials or use a real pharmacy database for demonstration imports.

### 3. Generate demonstration data

```powershell
dotnet run --project .\pharmacy-management-system --launch-profile https -- --seed-demo
```

The development-only seeder checks the target database, applies EF Core migrations, verifies the advanced schema and imports synthetic records. It refuses to seed the original `PharmacyDB` database.

For a fresh setup, follow the hidden-input prompts for any missing account passwords. Re-running the command does not duplicate the imported dataset.

If you need to inspect or apply migrations manually, install the matching EF Core CLI if necessary:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef migrations list --project .\pharmacy-management-system
```

For an empty, explicitly selected development database, use `dotnet ef database update --project .\pharmacy-management-system`. Back up any existing database and review pending migrations before applying them. Seeding already handles migrations for the demo target.

### 4. Launch

**VS Code / .NET CLI**

```powershell
dotnet run --project .\pharmacy-management-system --launch-profile https
```

**Visual Studio Community 2026**

Open `pharmacy-management-system.slnx`, choose the web application as the startup project, select the **https** profile and press **F5**.

Both editors use the same source code and configured SQL Server database.

Open **[https://localhost:7255](https://localhost:7255)**.

### 5. Demonstration accounts

For an isolated, local academic demonstration, the following public example credentials may be configured:

| Role | Email | Local demo password |
| :--- | :--- | :--- |
| **Administrateur** | `admin@nova.example` | `admin12345678` |
| **Pharmacien** | `pharmacien@nova.example` | `test123456789` |
| **Caissier** | `caissier@nova.example` | `test123456789` |

> **Local demonstration only.** These public passwords must never be reused for personal accounts, real pharmacy data, or a publicly accessible deployment. Use unique, strong passwords in every non-demo environment.

On a fresh installation, enter the corresponding example values during the seed password prompts if you want to reproduce this setup, or choose your own unique passwords. They are not hardcoded application defaults.

Initial demo accounts require a password change. After changing a password, use the new value. Previously seeded accounts keep their existing passwords; rerunning the seeder does not reset them.

For passwords configured locally, use **Manage User Secrets** in Visual Studio. The seed configuration keys are `DemoAccounts:Administrateur:Password`, `DemoAccounts:Pharmacien:Password` and `DemoAccounts:Caissier:Password`. Seed values may differ from current passwords after a change.

Keep User Secrets, database backups and all non-demo credentials outside version control. A separate existing administrator can be initialized using the development-only `--init-admin` workflow when its prerequisites are met.

## Demonstration dataset

The first documented local import generated six months of synthetic activity, from **9 June to 9 December 2026**. These figures describe that import, not a bundled database or fixed dashboard values.

| Area | Demonstration records |
| :--- | :--- |
| Accounts | 3 roles · 3 designated users |
| Catalogue | 15 categories · 150 medicines · 300 batches |
| Contacts | 20 suppliers · 200 customers |
| Procurement | 100 procurements · 500 procurement lines |
| Commercial operations | 1,500 sales · 4,511 sale lines · 1,800 payments |
| Billing | 1,000 invoices |
| Advanced operations | 80 expenses · 30 returns · 10 inventory sessions · 20 stock counts |
| Traceability | 4,985 stock movements · 15 notification read marks · 6,123 audit events |

All identities and transactions are demonstration data. Prices in MAD are illustrative and do not represent official regulated medicine prices. The application computes dashboard figures from stored transactions; no database statistics are hardcoded into the interface.

## Testing

The test suite covers core business rules, advanced operations and SQL Server integration, including stock consistency, expiration rejection, payment balances, FEFO allocation, invoice snapshots, quarantine, notification states, audit protection and repeatable seeding.

Run from the repository root:

```powershell
dotnet build
$env:NOVA_SQL_TEST_SERVER = '.\SQLEXPRESS'
dotnet test
```

Set `NOVA_SQL_TEST_SERVER` to an appropriate test-capable SQL Server instance. Without it, SQL Server-specific tests are skipped. Integration tests use disposable databases; do not point test tooling at a production environment.

### Reported local verification

| Check | Reported result |
| :--- | :--- |
| Build | 0 errors · 0 warnings |
| Automated tests | 19 passed, including SQL Server integration |
| Visual audit | 38 routes |
| Responsive widths | 360 · 390 · 768 · 1024 · 1440 · 1920 px |
| Document verification | A4 invoice · 80 mm receipt · financial report |
| IDE compatibility | CLI build, Visual Studio MSBuild and HTTPS F5 launch |

These results are from the developer's documented local implementation reports and [visual audit](docs/audit-visuel.md); they are not live CI results. Run the commands above to reproduce the checks on your environment.

## Operational notes & limitations

- The database backup feature requires an administrator password and a private, writable `Backup__Directory` configuration (or `Backup:Directory` in local User Secrets). Grant the SQL Server service the necessary filesystem access. Backup verification is not a substitute for a restore drill.
- Refunds are recorded by Nova; external payment settlement is performed by the operator, not by an integrated payment gateway.
- Custom logo upload and customer loyalty are not implemented.
- Full screen-reader/WCAG review, physical thermal printing and production deployment hardening remain outside the verified scope.
- The application is an academic demonstration, not a certified dispensing or clinical decision-support system.

## Author

**Adam Moujtahid**

Academic software engineering project · 2026–2027

[GitHub — admoujta](https://github.com/admoujta)

---

<div align="center">

<img src="pharmacy-management-system/wwwroot/images/branding/nova-icon.svg" alt="Nova mark" width="44" />

**NOVA — La gestion pharmaceutique, réinventée.**

</div>
