# Mini PR — Purchase Requisitions Module

A lightweight ERP Purchase Requisitions module foundation built with ASP.NET Core Web API, Angular standalone components, and PostgreSQL.

> **Current Status:** Phase 01 — Project foundation and repository structure only. Domain entities, database tables/migrations, API endpoints, and Purchase Requisition UI screens have not been implemented yet.

## Technology Stack

### Backend (`api/`)
- .NET 8 (`net8.0`) with nullable reference types enabled
- ASP.NET Core Web API
- Entity Framework Core 8 (`Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`)
- PostgreSQL provider (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- OpenAPI metadata (`Microsoft.AspNetCore.OpenApi`)
- xUnit & `Microsoft.AspNetCore.Mvc.Testing` for testing

### Frontend (`web/`)
- Angular (standalone components, routing enabled, SCSS, strict TypeScript)
- TypeScript

### Database
- PostgreSQL 15 (configured via placeholder connection string; schema and migrations will be added in a later phase)

## Repository Structure

```text
.
├── api/
│   ├── MiniPR.sln
│   ├── src/
│   │   ├── MiniPR.Api/             # HTTP API entry point, startup, DI, configuration
│   │   ├── MiniPR.Application/     # Application services, DTOs, interfaces, validation (future)
│   │   ├── MiniPR.Domain/          # Domain entities, enums, core concepts (future)
│   │   └── MiniPR.Infrastructure/  # EF Core, PostgreSQL persistence implementations (future)
│   └── tests/
│       └── MiniPR.Tests/           # Unit and integration tests (xUnit)
├── web/                            # Angular standalone frontend application
├── README.md
└── .gitignore
```

## Prerequisites

- .NET 8 Runtime (and .NET 8 SDK or newer SDK capable of targeting `net8.0`)
- Node.js (LTS or compatible version for the installed Angular CLI) and npm
- PostgreSQL 15 (needed in later phases for database persistence)

## Initial Setup

### Backend
```bash
cd api
dotnet restore
dotnet build
dotnet test
dotnet run --project src/MiniPR.Api
```

> Configure your local PostgreSQL connection string using **User Secrets** or environment variables instead of committing credentials to `appsettings.json`.
> ```bash
> cd api/src/MiniPR.Api
> dotnet user-secrets init
> dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=minipr_db;Username=<user>;Password=<password>"
> ```

### Frontend
```bash
cd web
npm install
npm start
```

To build the Angular application:
```bash
cd web
npm run build
```
