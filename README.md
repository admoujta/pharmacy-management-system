<div align="center">

# Pharmacy Management System

**A UML-driven web application for pharmacy inventory, procurement and sales management.**

![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?style=for-the-badge)
![SQL Server](https://img.shields.io/badge/SQL_Server-Express-CC2927?style=for-the-badge)
![EF Core](https://img.shields.io/badge/EF_Core-10.0.15-512BD4?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-In_Development-0D9488?style=for-the-badge)

[Overview](#overview) · [Architecture](#architecture) · [Database](#database-design) · [Getting started](#getting-started) · [Roadmap](#roadmap)

</div>

---

## Overview

Pharmacy Management System is an academic full-stack web application designed to centralize pharmacy operations, track medication batches and expiration dates, and maintain consistent procurement, sales and payment records.

The project follows a UML-first approach, translating domain entities and relationships into a relational SQL Server schema through Entity Framework Core Code First migrations.

> **Current milestone:** the domain model and database foundation have been implemented and migrations have been successfully applied in the local development environment. Business workflows and user interfaces are under development.

## Project scope

| Module | Intended capabilities | Status |
|---|---|---|
| Catalog | Medication and category management | Domain model |
| Inventory | Batch-level stock, expiration dates and stock alerts | Domain model |
| Procurement | Suppliers, purchase records and line items | Domain model |
| Sales | Sales, line items, totals and optional customers | Domain model |
| Payments | Payment records linked to sales | Domain model |
| Users | User profiles and role relationships | Domain model |
| Authentication | Secure sign-in and role-based authorization | Planned |
| Reporting | Dashboard and operational indicators | Planned |

## Technology stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 |
| Language | C# |
| Web framework | ASP.NET Core MVC |
| Presentation | Razor views, HTML, CSS, JavaScript |
| ORM | Entity Framework Core 10.0.15 |
| Database | Microsoft SQL Server Express |
| Development environment | Visual Studio 2026 |
| Version control | Git / GitHub |

## Architecture

```mermaid
flowchart TD
    A["Browser / Razor Views"] --> B["ASP.NET Core MVC Controllers"]
    B --> C["Business Services (planned)"]
    C --> D["ApplicationDbContext"]
    B -. "Initial CRUD access" .-> D
    D --> E["Entity Framework Core"]
    E --> F[("SQL Server · PharmacyDB")]
```

The application separates presentation, domain models and persistence. A dedicated service layer is planned for transactional stock updates, sale validation and payment rules.

### Project structure

```text
pharmacy-management-system/
├── Controllers/          # MVC request handling
├── Data/
│   └── ApplicationDbContext.cs
├── Models/               # 12 domain entities
├── Migrations/           # Database schema evolution
├── Views/                # Razor templates
├── wwwroot/              # Static assets
├── appsettings.json      # Application configuration
└── Program.cs           # Application startup
```

*Logical structure of the local ASP.NET Core project; the project may be nested inside the solution directory. Services will be introduced as workflows are implemented.*

## Database design

The database consists of 12 business entities. French entity names are retained to stay consistent with the project's UML design.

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

The diagram represents the database relationships. At least one line is required for a valid sale or procurement operation; this rule is enforced at the business-logic level rather than by foreign keys alone.

| Entity | Responsibility |
|---|---|
| `Categorie` | Medication classification |
| `Medicament` | Product catalog, barcode, selling price and alert threshold |
| `Lot` | Batch number, stock quantity and expiration date |
| `Role` | User role definitions |
| `Utilisateur` | User profiles |
| `Fournisseur` | Supplier records |
| `Approvisionnement` | Procurement header |
| `LigneApprovisionnement` | Purchased batch, quantity and unit cost |
| `Client` | Customer records |
| `Vente` | Sale header and total |
| `LigneVente` | Sold batch, quantity and unit price |
| `Paiement` | Payment amount, method and date |

### Database migrations

- `InitialCreate` — creates the initial relational schema.
- `CorrectionClient` — aligns the customer model with the French UML naming convention.

The database also includes the EF Core technical table `__EFMigrationsHistory`.

## Getting started

### Prerequisites

- .NET 10 SDK
- Visual Studio 2026 with the ASP.NET and web development workload
- SQL Server Express running locally
- Git

### 1. Clone the repository

```bash
git clone https://github.com/admoujta/pharmacy-management-system.git
cd pharmacy-management-system
```

Open the solution or ASP.NET Core project in Visual Studio. If the source has not yet been pushed, these instructions become usable once the project files are available in the repository.

### 2. Configure the database

Set the development connection string in the project's `appsettings.json` or local user secrets:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=PharmacyDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Adjust the instance name to match your SQL Server installation. The example uses Windows authentication and a development-only certificate trust setting. Never commit production credentials.

### 3. Restore dependencies and apply migrations

In Visual Studio, open **Tools → NuGet Package Manager → Package Manager Console**, select the ASP.NET Core project as the default project, and run:

```powershell
Update-Database
```

Visual Studio restores NuGet dependencies automatically; alternatively run `dotnet restore` in the directory containing the project file.

### 4. Run the application

Press **F5** in Visual Studio or run the following from the directory containing the project file:

```bash
dotnet run
```

Open the local URL displayed by the application.

## Engineering decisions

- Batch-level inventory rather than a single stock quantity on each medication.
- Relational integrity through primary keys and foreign keys.
- Decimal precision for monetary values.
- Optional customer association for anonymous sales.
- Explicit delete behavior for dependent records.
- Transactional inventory and payment workflows planned for the service layer.

## Roadmap

- [x] UML domain design
- [x] ASP.NET Core MVC project initialization
- [x] EF Core and SQL Server configuration
- [x] Implementation of the 12 domain models
- [x] Database context and relationship mapping
- [x] Initial database migration and customer schema correction
- [ ] Catalog and supplier CRUD interfaces
- [ ] Batch management and stock alerts
- [ ] Procurement and sales transactions
- [ ] Payment validation
- [ ] Secure authentication and role-based authorization
- [ ] Responsive dashboard and reporting
- [ ] Automated tests and deployment documentation

## Contributing

Use descriptive feature branches and focused commits. Review database migrations before applying them to environments containing existing data. Avoid committing build artifacts, local IDE settings or secrets.

## Author

**Adam Moujtahid** — [GitHub](https://github.com/admoujta)

Academic software engineering project · 2026–2027

---

<div align="center">

Built with C#, ASP.NET Core and SQL Server.

</div>
