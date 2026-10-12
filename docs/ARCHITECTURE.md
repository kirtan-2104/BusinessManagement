# Architecture — Business Management SaaS Platform

**Version:** 1.0 (Phase 1)
**Date:** 2026-10-12
**Status:** Approved — implementation follows this document

---

## 1. Architecture Overview

The platform uses **Clean Architecture** within a **Modular Monolith** structure.

```
┌──────────────────────────────────────────────────────────────────┐
│                        CLIENT TIER                               │
│  Angular (Web)                    .NET MAUI (Mobile)             │
│  Feature-based standalone modules  Cross-platform iOS/Android    │
└─────────────────────────┬────────────────────────────────────────┘
                          │ HTTPS / REST / OpenAPI
┌─────────────────────────▼────────────────────────────────────────┐
│                      API TIER                                    │
│  ASP.NET Core Web API (.NET 10)                                  │
│  Controllers │ Filters │ Middleware │ OpenAPI │ Auth middleware   │
└─────────────────────────┬────────────────────────────────────────┘
                          │
┌─────────────────────────▼────────────────────────────────────────┐
│                   APPLICATION TIER                               │
│  Module Application Services (per-module)                        │
│  Commands │ Queries │ Validators │ DTOs │ Interfaces             │
└─────────────────────────┬────────────────────────────────────────┘
                          │
┌─────────────────────────▼────────────────────────────────────────┐
│                     DOMAIN TIER                                  │
│  Entities │ Value Objects │ Domain Events │ Domain Services      │
│  Business Rules │ Invariants │ Enums                             │
└─────────────────────────┬────────────────────────────────────────┘
                          │
┌─────────────────────────▼────────────────────────────────────────┐
│                  INFRASTRUCTURE TIER                             │
│  EF Core │ SQL Server │ File Storage │ Email │ PDF │ Cache       │
│  Implements interfaces defined in Application/Domain             │
└──────────────────────────────────────────────────────────────────┘
```

**Dependency Rule:** Dependencies point inward only.
`Infrastructure → Application → Domain`
`API → Application` (never directly to Domain entities across module boundaries)

---

## 2. Solution Structure

```
BusinessManagement/
├── docs/                             # All documentation
├── src/
│   ├── Backend/
│   │   ├── BusinessManagement.sln
│   │   │
│   │   ├── Core/                     # Shared kernel — no business logic
│   │   │   ├── BusinessManagement.SharedKernel/
│   │   │   │   ├── Domain/           # Base entity, value object, domain event
│   │   │   │   ├── Application/      # Base interfaces, CQRS base, pagination
│   │   │   │   └── Infrastructure/   # Shared EF helpers, audit interceptor
│   │   │
│   │   ├── Platform/                 # Platform-level cross-cutting modules
│   │   │   ├── BusinessManagement.Platform.Tenancy/
│   │   │   ├── BusinessManagement.Platform.Identity/
│   │   │   ├── BusinessManagement.Platform.Audit/
│   │   │   ├── BusinessManagement.Platform.Documents/
│   │   │   └── BusinessManagement.Platform.Notifications/
│   │   │
│   │   ├── Finance/                  # Universal finance core
│   │   │   ├── BusinessManagement.Finance.Core/
│   │   │   └── BusinessManagement.Finance.Tax/
│   │   │
│   │   ├── Modules/                  # Business-type module sets
│   │   │   ├── Trading/
│   │   │   │   ├── BusinessManagement.Modules.MasterData/
│   │   │   │   ├── BusinessManagement.Modules.Purchase/
│   │   │   │   ├── BusinessManagement.Modules.Inventory/
│   │   │   │   ├── BusinessManagement.Modules.Sales/
│   │   │   │   └── BusinessManagement.Modules.Payment/
│   │   │   ├── Retail/               # Wave 2
│   │   │   ├── Manufacturing/        # Wave 2
│   │   │   ├── Services/             # Wave 3
│   │   │   ├── Restaurant/           # Wave 3
│   │   │   └── (future waves)
│   │   │
│   │   ├── Reporting/
│   │   │   └── BusinessManagement.Reporting/
│   │   │
│   │   └── Api/
│   │       └── BusinessManagement.Api/   # Single host; routes per module
│   │
│   ├── Web/
│   │   └── business-management-web/  # Angular standalone app
│   │
│   └── Mobile/
│       └── BusinessManagement.Mobile/ # .NET MAUI app
│
├── tests/
│   ├── BusinessManagement.UnitTests/
│   ├── BusinessManagement.IntegrationTests/
│   └── BusinessManagement.ApiTests/
│
├── database/
│   └── seeds/                        # Safe reference data scripts
│
└── infrastructure/
    ├── ci/                           # GitHub Actions / Azure DevOps
    └── deploy/                       # Deployment scripts
```

---

## 3. Module Architecture (Modular Monolith)

### Module Internal Structure

Each module follows Clean Architecture internally:

```
BusinessManagement.Modules.Purchase/
├── Domain/
│   ├── Entities/          (PurchaseOrder, GoodsReceipt, PurchaseInvoice)
│   ├── ValueObjects/      (Money, Quantity, DocumentNumber)
│   ├── Enums/             (PurchaseOrderStatus, GrnStatus)
│   ├── Events/            (GoodsReceived, InvoicePosted)
│   └── Services/          (PurchaseDomainService)
├── Application/
│   ├── Commands/          (CreatePurchaseOrder, PostPurchaseInvoice)
│   ├── Queries/           (GetPurchaseOrders, GetPurchaseInvoice)
│   ├── DTOs/              (PurchaseOrderDto, GoodsReceiptDto)
│   ├── Validators/        (CreatePurchaseOrderValidator)
│   └── Interfaces/        (IPurchaseRepository, IInventoryService)
├── Infrastructure/
│   ├── Persistence/       (PurchaseDbContext, PurchaseRepository)
│   └── Services/          (concrete implementations)
└── PurchaseModule.cs      (module registration)
```

### Cross-Module Communication

- Modules **never** directly reference each other's domain entities.
- Cross-module calls go through **Application Service interfaces** or **Domain Events**.
- Example: Purchase module calls `IInventoryService.RecordMovement(...)` — defined in Purchase.Application, implemented in Inventory.Infrastructure.

### Shared Kernel Rules

The `SharedKernel` project is the only project other modules may share:
- `Entity<TId>` base class
- `ValueObject` base class
- `DomainEvent` base class
- `IAuditableEntity` interface
- `ITenantScopedEntity` interface
- `Money` value object (amount + currency code)
- `Pagination` types
- `Result<T>` type
- Common exceptions

---

## 4. Multi-Tenancy Strategy

### Tenant Identification (Server-Side Only)
```
HTTP Request → JWT validation → Extract TenantId from claims
                                    ↓
                          ITenantContext (scoped DI service)
                                    ↓
                   All EF Core queries automatically filtered
                   via Global Query Filters per entity
```

### Tenant Data Isolation
- Every tenant-scoped entity has a `TenantId` column.
- **Global Query Filters** in EF Core apply `WHERE TenantId = @currentTenantId` automatically.
- Integration tests must verify cross-tenant isolation.
- `HasQueryFilter` is applied in `OnModelCreating` for every `ITenantScopedEntity`.

### Business-Type Configuration
```
Tenant record has:
  - BusinessType (enum: Trading, Retail, Manufacturing, Services, Restaurant, RealEstate, Logistics, Agriculture, ImportExport)
  - ActiveModules (bitmask or JSON set of enabled module codes)
  - SubscriptionPlanId (feature entitlement)
```

---

## 5. Authentication and Authorization

### Authentication
- **ASP.NET Core Identity** for user management (email/password, lockout, claims).
- **JWT Bearer tokens** for API authentication (short-lived access + refresh token).
- Tokens contain: `UserId`, `TenantId`, `BranchIds[]`, `Permissions[]`.

### Authorization
- Custom `IPermissionService` evaluates permissions server-side on every request.
- `[RequirePermission("purchase.invoices.post")]` attribute on controllers/endpoints.
- **No role-name checks in business logic** — only permission codes.
- UI reads allowed permissions from a `/auth/me` endpoint; never trusts client-side role names.

### Permission Model
```
Permission Code: "{module}.{resource}.{action}"
Examples:
  purchase.orders.create
  purchase.invoices.post
  inventory.movements.adjust
  sales.invoices.view
  finance.journals.reverse
  admin.users.manage
  reports.stock.view
```

---

## 6. API Conventions

### Endpoint Patterns
```
GET    /api/v1/{module}/{resource}           — list with pagination/filter
GET    /api/v1/{module}/{resource}/{id}      — get by ID
POST   /api/v1/{module}/{resource}           — create
PUT    /api/v1/{module}/{resource}/{id}      — full update (draft only)
PATCH  /api/v1/{module}/{resource}/{id}/{action}  — state transition
DELETE /api/v1/{module}/{resource}/{id}      — soft delete (masters only)

Examples:
GET    /api/v1/purchase/orders
POST   /api/v1/purchase/orders
PATCH  /api/v1/purchase/orders/{id}/confirm
PATCH  /api/v1/purchase/invoices/{id}/post
GET    /api/v1/inventory/stock-position?warehouseId=&productId=
POST   /api/v1/reports/stock-movement
```

### Response Envelope
```json
{
  "success": true,
  "data": { ... },
  "errors": [],
  "meta": {
    "page": 1,
    "pageSize": 20,
    "totalCount": 150
  }
}
```

### Error Response
```json
{
  "success": false,
  "data": null,
  "errors": [
    { "code": "INVOICE_ALREADY_POSTED", "message": "Invoice INV-001 is already posted and cannot be edited." }
  ],
  "meta": null
}
```

### Validation Errors (422)
```json
{
  "success": false,
  "errors": [
    { "field": "quantity", "code": "REQUIRED", "message": "Quantity is required." }
  ]
}
```

---

## 7. Database Strategy

### EF Core Configuration
- **Code-first migrations** — no manual DDL.
- One `DbContext` per module (bounded context isolation).
- Shared `ApplicationDbContext` for cross-cutting tables (Tenants, Users, Audit).
- **UTC everywhere** — `DateTime.UtcNow` only; `DateTimeOffset` for tenant-aware timestamps.
- **Decimal precision:** `decimal(18,4)` for quantities; `decimal(18,2)` for monetary amounts.
- **Concurrency:** `RowVersion` / `xmin` on documents subject to concurrent editing.
- **Soft delete:** `IsDeleted` + `DeletedAt` + `DeletedBy` on master data entities.

### Multi-Currency Schema
Every monetary amount column pair:
```sql
Amount         decimal(18,2)   NOT NULL
CurrencyCode   char(3)         NOT NULL DEFAULT 'INR'
```
Exchange rates stored in `ExchangeRates` table (date, from, to, rate).

### Tenant-Aware Index Pattern
```sql
CREATE UNIQUE INDEX IX_Products_TenantId_Code 
ON Products (TenantId, Code) 
WHERE IsDeleted = 0;
```

---

## 8. Error Handling and Validation

### Backend Layers
1. **FluentValidation** — input validation at Application layer (commands/queries).
2. **Domain exceptions** — business rule violations from Domain layer.
3. **Global Exception Handler** — catches all unhandled exceptions; maps to standard error response; never leaks stack traces.
4. **Result pattern** — `Result<T>` for expected failure paths (avoids exception-for-control-flow).

### Validation Strategy
- Input validation (format, required, range): FluentValidation in Application commands.
- Business validation (state, rules, constraints): Domain entities and domain services.
- Database constraints: EF Core + SQL Server constraints as last-line defense.

---

## 9. Logging and Observability

- **Serilog** with structured logging (JSON in production, console in development).
- **Correlation ID** added to every request log and propagated in responses.
- **Sensitive data filtering** — never log passwords, tokens, full payment details.
- **Log levels:** Debug (dev only), Information (normal ops), Warning (retried operations), Error (failures), Critical (system-threatening issues).
- **Health checks:** `/health` (liveness), `/health/ready` (readiness with DB check).

---

## 10. Caching Strategy

- **No premature caching** — add cache only after measuring.
- **In-memory cache** for: tenant configuration, permission lists, tax rate lookups (short TTL).
- **No caching** of financial balances or inventory positions — always computed from source.
- `IMemoryCache` (MVP); Redis (post-MVP, multi-instance).

---

## 11. Background Jobs

- **Hangfire** for background job processing (MVP — embedded SQL Server storage).
- Initial jobs: PDF generation (async), notification sending, report pre-computation.
- No long-running blocking operations in API request thread.

---

## 12. File and Document Storage

- `IFileStorageService` interface abstracts all file operations.
- Local disk implementation for development/MVP.
- Cloud storage (Azure Blob / AWS S3) implementation for production — swapped via DI configuration.
- Files accessed only through authorized application endpoints — never via direct URL.

---

## 13. Testing Architecture

| Layer | Framework | Scope |
|---|---|---|
| Unit Tests | xUnit + FluentAssertions + NSubstitute | Domain logic, application services, validators, calculators |
| Integration Tests | xUnit + EF Core InMemory / TestContainers (SQL Server) | Repositories, module integration, API endpoints |
| API Tests | xUnit + HttpClient (WebApplicationFactory) | Full HTTP stack, auth, tenant isolation |
| Angular Tests | Jest + Angular Testing Library | Components, services, guards |
| E2E Tests | Playwright | Critical user workflows (post-MVP) |

### Test Naming Convention
```
{MethodOrScenario}_When{Condition}_Should{ExpectedResult}
PostPurchaseInvoice_WhenAlreadyPosted_ShouldReturnError
RecordStockMovement_WhenNegativeStock_ShouldWarnAndAllow
```

---

## 14. Angular Architecture

```
business-management-web/
├── src/
│   ├── app/
│   │   ├── core/               # Auth, interceptors, guards, services
│   │   │   ├── auth/
│   │   │   ├── api/            # Generated API clients (OpenAPI)
│   │   │   ├── interceptors/   # JWT, error, loading
│   │   │   └── guards/         # Auth, permission
│   │   │
│   │   ├── shared/             # Reusable components, pipes, directives
│   │   │   ├── components/     # Table, form, modal, pagination, loading
│   │   │   ├── pipes/
│   │   │   └── directives/
│   │   │
│   │   ├── layout/             # Shell, sidebar, header, nav
│   │   │
│   │   ├── modules/            # Feature modules (lazy-loaded)
│   │   │   ├── dashboard/
│   │   │   ├── master-data/
│   │   │   ├── purchase/
│   │   │   ├── inventory/
│   │   │   ├── sales/
│   │   │   ├── payment/
│   │   │   ├── finance/
│   │   │   ├── reports/
│   │   │   └── admin/
│   │   │
│   │   └── app.routes.ts       # Root routing
│   │
│   ├── environments/
│   └── styles/                 # Design system CSS
```

### Angular Principles
- Standalone components (Angular 17+ style).
- Reactive forms with server-mirrored validation messages.
- Permission directive: `*appHasPermission="'purchase.invoices.post'"` (UI hint only — backend always authoritative).
- No business logic / calculations in Angular — display only.
- OpenAPI-generated typed API client (using `@openapitools/openapi-generator-cli`).

---

## 15. .NET MAUI Architecture

```
BusinessManagement.Mobile/
├── Core/
│   ├── Auth/         # Token storage, refresh
│   ├── Api/          # Typed API clients (shared with Angular via OpenAPI)
│   └── Services/     # Navigation, notification, connectivity
├── Pages/            # XAML pages per feature
│   ├── Auth/
│   ├── Dashboard/
│   ├── MasterData/
│   ├── Purchase/
│   ├── Inventory/
│   ├── Sales/
│   ├── Payment/
│   └── Reports/
└── ViewModels/       # MVVM ViewModels per page
```

### MAUI Principles
- MVVM with CommunityToolkit.MVVM.
- No business logic or calculations — all API-driven.
- Secure credential storage: `SecureStorage` (MAUI built-in).
- Handles offline detection gracefully (shows error, no crash).

---

## 16. Deployment Architecture (Initial)

```
Internet → Load Balancer / Reverse Proxy (Nginx / Azure Front Door)
                ↓
         ASP.NET Core API (Docker container / App Service)
                ↓
         SQL Server (Azure SQL / RDS / Self-hosted)
                ↓
         File Storage (Azure Blob / AWS S3 / Local)

Monitoring: Application Insights / Seq / Grafana
CI/CD: GitHub Actions / Azure DevOps
```

Environment separation: Development → Staging → Production
Secrets: Environment variables / Azure Key Vault / AWS Secrets Manager (never in source)

---

## 17. Dependency Rules Summary

| Layer | May Depend On | Must NOT Depend On |
|---|---|---|
| Domain | SharedKernel only | Application, Infrastructure, API, EF Core, HTTP |
| Application | Domain, SharedKernel | Infrastructure, API, EF Core (directly) |
| Infrastructure | Application, Domain, SharedKernel | API |
| API | Application, SharedKernel | Domain (directly, across modules), Infrastructure |
| Angular/MAUI | API (via HTTP) | Any backend layer |

---

*This document is the technical authority for Phase 1 implementation.*
*Any deviation requires a DECISIONS.md entry and explicit approval.*
