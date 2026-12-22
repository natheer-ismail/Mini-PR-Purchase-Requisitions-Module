# Mini PR — Purchase Requisitions Module

A focused ERP Purchase Requisitions (Master-Detail) module built with **ASP.NET Core 8 Web API**, **PostgreSQL (EF Core + Npgsql)**, **Angular Standalone Components**, and **xUnit**.

---

## Technology Stack

| Layer | Technology |
|---|---|
| **Backend** | .NET 8 (`net8.0`), ASP.NET Core Web API, Entity Framework Core 8, Npgsql, FluentValidation, Swashbuckle (Swagger) |
| **Database** | PostgreSQL 15+ (`numeric(18,2)` monetary/quantity precision, `TIMESTAMPTZ`, `CHECK`/`UNIQUE` constraints, `ILIKE`, `SEQUENCE`) |
| **Frontend** | Angular Standalone Components, Strict TypeScript, Reactive Forms (`FormArray`), Lazy-Loaded Routes, Signals, RxJS, SCSS (Arabic RTL + Light/Dark theme) |
| **Testing** | xUnit, `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`), EF Core SQLite in-memory relational harness (**26 passing tests**) |

---

## Repository Structure

```text
.
├── api/
│   ├── MiniPR.sln
│   ├── dotnet-tools.json                   # Local dotnet-ef 8.0.11 tool manifest
│   ├── src/
│   │   ├── MiniPR.Domain/                  # Entities (Department, Item, PurchaseRequest, PurchaseRequestLine) & PurchaseRequestStatus enum
│   │   ├── MiniPR.Application/             # DTOs, FluentValidation validators, Exceptions, Interfaces, PurchaseRequestService, LookupService
│   │   ├── MiniPR.Infrastructure/          # ApplicationDbContext, Fluent API configs, Migrations, DatabaseSeeder, PostgresRequestNumberGenerator
│   │   └── MiniPR.Api/                     # Thin Controllers, GlobalExceptionMiddleware, Swagger, CORS, Program.cs
│   └── tests/
│       └── MiniPR.Tests/                   # Unit & HTTP integration tests (26 tests)
├── web/                                    # Angular standalone frontend (Arabic RTL)
├── README.md
└── .gitignore
```

---

## Implemented Features & API Endpoints

### Lookups
- `GET /api/lookups/departments` — List all departments.
- `GET /api/lookups/items?search=` — List/search catalog items using PostgreSQL `ILIKE`.

### Purchase Requests
- `GET /api/purchase-requests?search=&status=&departmentId=&page=1&size=10` — Server-side search (`ILIKE` on `request_no` and `requested_by`), status/department filtering, `created_at DESC` ordering, and pagination (`PagedResponse<T>`).
- `GET /api/purchase-requests/{id}` — Full Master-Detail view (lines ordered deterministically by `id`).
- `POST /api/purchase-requests` — Create a `Draft` PR (`201 Created`).
- `PUT /api/purchase-requests/{id}` — Update header and replace lines for `Draft` PRs only (`409 Conflict` otherwise).
- `DELETE /api/purchase-requests/{id}` — Delete `Draft` PRs only (`204 No Content`, lines cascade-deleted; `409 Conflict` otherwise).
- `POST /api/purchase-requests/{id}/submit` — `Draft → Submitted` (`409 Conflict` otherwise).
- `POST /api/purchase-requests/{id}/approve` — `Submitted → Approved` (`409 Conflict` otherwise).
- `POST /api/purchase-requests/{id}/reject` — `Submitted → Rejected` with mandatory `{ "note": "..." }` reason (`400` if blank, `409` if invalid status).

---

## Key Architecture & Design Decisions

1. **Server-Side Calculations (`decimal` + `MidpointRounding.AwayFromZero`):**
   - Input DTOs intentionally omit `LineTotal` and `TotalAmount`, so any client-sent totals are ignored.
   - `PurchaseRequestService` always computes `LineTotal = Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero)` and `TotalAmount = Math.Round(SUM(LineTotal), 2, MidpointRounding.AwayFromZero)`.
2. **Atomic Master-Detail Operations:**
   - Both `CreateAsync` and `UpdateAsync` execute inside an explicit EF Core database transaction (`BeginTransactionAsync` / `CommitAsync` / `RollbackAsync`), guaranteeing no partial headers or lines are persisted on validation or database failure.
3. **Safe Request Numbering (`PR-YYYY-NNNN`):**
   - Uses a dedicated PostgreSQL sequence (`pr_request_no_seq`, starting at `3` to avoid colliding with the two seeded sample PRs `PR-2026-0001` and `PR-2026-0002`) queried via `SELECT nextval('pr_request_no_seq')`.
   - PostgreSQL sequences are lock-free and concurrency-safe across simultaneous requests. Rolled-back transactions may leave gaps in sequence numbers, which is expected and standard PostgreSQL behavior.
4. **Concurrency-Safe Workflow Transitions:**
   - `SubmitAsync`, `ApproveAsync`, and `RejectAsync` use an atomic conditional SQL `UPDATE` via EF Core `ExecuteUpdateAsync` (`WHERE id = @id AND status = @expectedStatus`).
   - If two concurrent requests attempt conflicting transitions on the same PR, PostgreSQL's row lock guarantees only one succeeds (`affectedRows == 1`) while the other fails cleanly with `409 Conflict`.
   - Rejection atomically updates both `status` and `note` in the same SQL statement, preserving any existing note by appending `Rejection reason: <reason>`.
5. **Centralized Error Handling:**
   - `GlobalExceptionMiddleware` maps exceptions to RFC 7807 `ProblemDetails` / `ValidationProblemDetails` (`400` Validation, `404` NotFound, `409` BusinessRule/Conflict, `500` unexpected errors with internal details hidden outside Development).
6. **Duplicate Items & Line Order:**
   - No unique constraint is placed on `(request_id, item_id)` so the same item can appear on multiple lines with independent quantities, prices, and totals. Lines are inserted in submitted order and retrieved ordered by `id`.

---

## Assumptions & Deferred Items

- **Authentication & Authorization:** Deferred (out of scope for this assessment); the frontend header displays a mock user profile and language toggle for UI completeness.
- **Sequence Year Reset:** `pr_request_no_seq` is a global monotonic sequence prefixed with the current UTC year (`PR-YYYY-NNNN`); automatic yearly sequence reset is intentionally not assumed.
- **Auto-Migration & Seeding:** Enabled on startup **only in `Development`** (`Program.cs`) for fast local evaluation. Production deployments should apply migrations explicitly (`dotnet ef database update`).
- **Database Credentials:** `appsettings.json` and `.gitignore` keep local credentials out of Git (`appsettings.Development.json` is git-ignored). Configure local PostgreSQL credentials in `api/src/MiniPR.Api/appsettings.Development.json` or via environment variables (`ConnectionStrings__DefaultConnection`).

---

## Local Setup & Running Instructions

### Prerequisites
- .NET 8 Runtime (and .NET 8+ SDK)
- PostgreSQL 15+
- Node.js & npm

### 1. Backend (`api/`)

Create `api/src/MiniPR.Api/appsettings.Development.json` (git-ignored) with your local PostgreSQL credentials:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=minipr_db;Username=postgres;Password=YOUR_PASSWORD"
  }
}
```

Then run:
```powershell
cd api
dotnet restore MiniPR.sln
dotnet build MiniPR.sln
dotnet test MiniPR.sln
dotnet run --project src/MiniPR.Api/MiniPR.Api.csproj --launch-profile http
```

- API base URL: `http://localhost:5000`
- Swagger UI: `http://localhost:5000/swagger`
- In `Development`, pending migrations (`InitialCreate`, `AddPurchaseRequestNumberSequence`) and idempotent seed data (4 departments, 8 catalog items, 1 `Draft` PR, 1 `Submitted` PR) are applied automatically on startup.

To apply migrations manually:
```powershell
cd api
dotnet tool restore
dotnet ef database update --project src/MiniPR.Infrastructure --startup-project src/MiniPR.Api
```

### 2. Frontend (`web/`)

```powershell
cd web
npm install
npm start
```

- Frontend URL: `http://localhost:4200`
- Production build: `npm run build`
