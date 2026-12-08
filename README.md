<div align="center">

# Pharmacy Management System

**A full-stack pharmacy operations platform built with ASP.NET Core MVC and SQL Server.**

Manage medicines, inventory, procurement, sales and payments through a unified, role-aware web interface.

![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=dotnet&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge)
![Bootstrap](https://img.shields.io/badge/Bootstrap-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white)
![xUnit](https://img.shields.io/badge/Tests-xUnit-16803C?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-In_Development-0D9488?style=for-the-badge)

[Features](#features) · [Architecture](#architecture) · [Database](#database-design) · [Installation](#getting-started) · [Testing](#testing)

</div>

---

## Overview

Pharmacies need accurate stock visibility, reliable transaction records and effective monitoring of medicine expiration dates. This academic software engineering project addresses these needs with a centralized web application designed around a UML domain model and a relational database.

The application brings together inventory management, commercial workflows, operational analytics and role-based access control. Its source includes a French-language interface, dedicated business services, database migrations and automated business-rule tests.

## Features

| Module | Capabilities present in the source |
| :--- | :--- |
| **Dashboard & analytics** | Daily, weekly and monthly sales indicators, period filters, sales trends, top medicines, category breakdowns and payment statistics |
| **Medicine catalog** | Medicine and category management, barcodes, prices and stock alert thresholds |
| **Inventory** | Batch tracking, available quantities, expiration dates and low-stock alerts |
| **Procurement** | Suppliers, purchase records, line items and stock replenishment upon validation |
| **Sales** | Sale creation, line items, totals, validation and batch-level stock updates |
| **Payments** | Payment recording, partial payments, outstanding balances and overpayment validation |
| **Customers** | Customer records and optional customer association with sales |
| **User administration** | User and role management, account status and password management |
| **Authentication** | Cookie-based sign-in, password hashing, role policies and session validation |
| **User interface** | French-language Razor views, Bootstrap styling, light/dark theme, global search and notifications |

> **Project status:** These modules are represented in the current source code. Integration and end-to-end verification remain in progress; see [Known limitations](#known-limitations).

## Technology stack

| Layer | Technology |
| :--- | :--- |
| Language & runtime | C#, .NET 10 |
| Web framework | ASP.NET Core MVC |
| Frontend | Razor, HTML, CSS, JavaScript, Bootstrap, Bootstrap Icons |
| ORM | Entity Framework Core 10.0.15 |
| Database | Microsoft SQL Server / SQL Server Express |
| Security | Cookie authentication, password hashing, RBAC |
| Testing | xUnit, EF Core InMemory |
| Development tools | Visual Studio, VS Code, .NET CLI, Git |

## Architecture

The project follows MVC with a dedicated business-service layer. Controllers handle HTTP requests, view models carry presentation data, and EF Core maps domain entities to SQL Server.

```mermaid
flowchart TD
    U["Browser / Razor UI"] --> C["MVC Controllers"]
    C --> S["Business Services"]
    C --> D["ApplicationDbContext"]
    S --> D
    D --> E["Entity Framework Core"]
    E --> DB[("SQL Server")]
    C -.-> A["Authentication & Authorization"]
```

### Business services

| Service | Responsibility |
| :--- | :--- |
| `VenteService` | Sales lifecycle, transaction validation and stock updates |
| `ApprovisionnementService` | Procurement lifecycle and inventory replenishment |
| `PaiementService` | Payment validation and balance calculations |
| `InventoryService` | Available stock and inventory alerts |
| `DashboardService` | Aggregated operational metrics |
| `AuthService` | User authentication |
| `CurrentUserService` | Current-user context |

### Project structure

```text
pharmacy-management-system/
├── README.md
├── pharmacy-management-system.slnx
├── pharmacy-management-system/
│   ├── Controllers/
│   ├── Data/
│   │   └── ApplicationDbContext.cs
│   ├── Migrations/
│   ├── Models/
│   ├── Security/
│   ├── Services/
│   ├── ViewModels/
│   ├── Views/
│   ├── wwwroot/
│   ├── Properties/
│   ├── Program.cs
│   ├── appsettings.json
│   └── pharmacy-management-system.csproj
└── pharmacy-management-system.Tests/
    ├── BusinessRulesTests.cs
    └── pharmacy-management-system.Tests.csproj
```

This is the primary solution structure; generated artifacts and the redundant nested project copy are omitted.

## Database design

The domain model contains 12 business entities. French entity names preserve consistency with the original UML design.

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
    Client o|--o{ Vente : purchases
    Vente ||--o{ LigneVente : contains
    Lot ||--o{ LigneVente : references
    Vente ||--o{ Paiement : receives
```

The schema uses foreign keys, explicit deletion behavior and EF Core Code First migrations. Batch-level tracking allows stock quantities and expiration dates to be managed individually.

### Business rules

- Expired batches are excluded from available stock.
- Sale validation rejects insufficient stock.
- Procurement validation replenishes stock.
- Sales and procurement validation use database transactions.
- Payments track outstanding balances and reject overpayment.
- Monetary values use decimal types.

## Security & access control

| Role | Access under the configured policies |
| :--- | :--- |
| `Administrateur` | Administration, stock and commercial operations |
| `Pharmacien` | Stock and commercial operations |
| `Caissier` | Commercial operations |

The source configures password hashing, HTTPS-only HTTP-only authentication cookies, login rate limiting, account status checks, security stamps and forced password changes. These mechanisms are not a substitute for a production security audit.

## Getting started

### Prerequisites

- .NET 10 SDK
- A running SQL Server instance (SQL Server Express is suitable for Windows development)
- Git
- Visual Studio with the ASP.NET workload, or VS Code with C# tooling
- EF Core CLI for command-line migrations

### 1. Clone the repository

```bash
git clone https://github.com/admoujta/pharmacy-management-system.git
cd pharmacy-management-system
```

Open the root `pharmacy-management-system.slnx` solution in Visual Studio, or open the repository folder in VS Code.

For CLI commands, select the primary web project:

```bash
cd pharmacy-management-system
dotnet restore
```

See [Known limitations](#known-limitations) if the build reports duplicate source files.

### 2. Configure SQL Server

Set `ConnectionStrings:DefaultConnection` for your own SQL Server instance. For example, with Windows authentication and SQL Server Express, run from the web project directory:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\\SQLEXPRESS;Database=PharmacyDB;Trusted_Connection=True;TrustServerCertificate=True;"
```

On macOS or Linux, use an accessible SQL Server instance and adapt the connection string to its authentication settings. Keep passwords and production credentials outside version control. The certificate trust setting above is for local development only.

### 3. Apply database migrations

Install the EF Core CLI if it is not already available:

```bash
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef database update
```

Alternatively, use `Update-Database` in the Visual Studio Package Manager Console with the primary web project selected.

### 4. Initialize an administrator

The development-only initializer sets a password for an **existing active administrator**. It does not create a user automatically. Prepare an active user with the exact role name `Administrateur`, a unique email address and no password hash in the local development database.

```bash
dotnet run --launch-profile https -- --init-admin
```

Follow the interactive prompts to set the administrator password (12–128 characters). No default credentials are published.

### 5. Launch the application

```bash
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

Open [https://localhost:7255](https://localhost:7255), or use the HTTPS URL displayed in the terminal. HTTPS is required by the authentication cookie configuration.

In Visual Studio, select the HTTPS launch profile and press **F5**.

## Testing

The repository includes an xUnit test project covering:

- Expired batch availability and insufficient stock.
- Inclusive low-stock thresholds.
- Sale total calculation and empty-sale validation.
- Rejection of inactive user accounts during authentication.

From the repository root:

```bash
dotnet test pharmacy-management-system.slnx
```

The current tests use EF Core InMemory where needed; SQL Server integration tests are a separate next step. Test results have not been independently verified for this README update.

## Known limitations

- The repository currently contains a redundant nested copy of the application; it should be removed or excluded from compilation if it causes duplicate source or assembly errors.
- The primary `HomeController` depends on `DashboardService` and `InventoryService`, but the current `Program.cs` does not register them with dependency injection. Register both as scoped services before exercising the dashboard.
- Fresh-database role and administrator provisioning requires additional setup.
- Build, migration and complete workflow verification are still required before deployment.

## Roadmap

- [x] UML domain model and relational schema
- [x] MVC controllers and Razor views
- [x] EF Core migrations
- [x] Inventory, procurement, sales and payment service code
- [x] Authentication and role authorization code
- [x] Dashboard and notification source code
- [x] Initial automated business-rule tests
- [ ] Repository cleanup and build verification
- [ ] SQL Server integration tests and end-to-end validation
- [ ] Repeatable development data seeding
- [ ] CI pipeline and deployment documentation
- [ ] Application screenshots and demonstration

## Author

**Adam Moujtahid** — [GitHub](https://github.com/admoujta)

Academic software engineering project · 2026–2027

---

<div align="center">

Built with C#, ASP.NET Core MVC and SQL Server.

</div>
