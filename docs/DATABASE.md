# Database Architecture & Domain Foundation
**Phase 2: Database and Domain Foundation Specification**

## 1. Overview & Principles

The Business Management SaaS persistence layer is designed to support **multi-tenant**, **multi-currency**, and **multi-business-model** operations using **SQL Server** and **Entity Framework Core (.NET 10)**.

### Non-Negotiable Database Rules
1. **Schema Separation by Boundary:**
   - `[platform]`: Tenancy, branches, warehouses, currency exchange rates.
   - `[identity]`: Users, roles, permissions, RBAC associations, branch access assignments.
   - `[audit]`: Immutable compliance audit trail logs.
   - `[masterdata]`: Categories, units of measure, products/items, and parties (customers/suppliers).
2. **Strict Multi-Tenant Isolation:**
   - Every tenant-scoped entity implements `ITenantScopedEntity` (`TenantId UNIQUEIDENTIFIER`).
   - EF Core automatically applies global query filters dynamically per scoped request via `BaseDbContext`.
   - All unique indexes include `TenantId` to prevent cross-tenant key collision.
3. **Audit & Soft-Delete Interception:**
   - All mutable tables implement `IAuditableEntity` (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`) and `ISoftDeletable` (`IsDeleted`, `DeletedAt`, `DeletedBy`).
   - EF Core interceptors (`AuditInterceptor`, `SoftDeleteInterceptor`) enforce UTC timestamps and block client overrides.
   - Hard deletes are strictly prevented; deleted records are automatically filtered out via filtered indexes (`WHERE IsDeleted = 0`) and query filters.
4. **Standard Precision Types:**
   - **Monetary amounts:** `DECIMAL(18,2)` paired with `NVARCHAR(3)` ISO currency code.
   - **Quantities & weights:** `DECIMAL(18,4)` paired with standard UoM codes.
   - **Exchange rates:** `DECIMAL(18,6)` for financial conversion fidelity.
   - **Tax percentages:** `DECIMAL(5,2)` for statutory tax calculation.

---

## 2. Schemas & Table Catalog

```mermaid
erDiagram
    TENANTS ||--o{ BRANCHES : owns
    BRANCHES ||--o{ WAREHOUSES : contains
    TENANTS ||--o{ USERS : employs
    USERS ||--o{ USER_ROLES : has
    ROLES ||--o{ USER_ROLES : assigned_to
    ROLES ||--o{ ROLE_PERMISSIONS : grants
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : belongs_to
    TENANTS ||--o{ CATEGORIES : organizes
    CATEGORIES ||--o{ PRODUCTS : classifies
    TENANTS ||--o{ PRODUCTS : stocks
    TENANTS ||--o{ PARTIES : trades_with
    TENANTS ||--o{ AUDIT_LOGS : records
```

### Schema: `platform`

#### `platform.Tenants`
| Column | Type | Nullable | Default | Description |
|---|---|---|---|---|
| `Id` | `UNIQUEIDENTIFIER` | NO | PK | Tenant unique identifier |
| `Code` | `NVARCHAR(32)` | NO | | Unique slug / company identifier |
| `Name` | `NVARCHAR(256)` | NO | | Legal company name |
| `BusinessType` | `INT` | NO | 1 | 1: Trading, 2: Manufacturing, 3: Retail/POS, 4: Services |
| `BaseCurrencyCode` | `NVARCHAR(3)` | NO | 'INR' | Default tenant accounting currency |
| `IsActive` | `BIT` | NO | 1 | Tenant active status |
| `ActiveModulesJson` | `NVARCHAR(MAX)`| NO | '[]' | JSON list of enabled module codes |
| *Audit & Soft-Delete* | `DATETIME2`, `NVARCHAR`, `BIT` | | | `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `IsDeleted`, `DeletedAt`, `DeletedBy` |

*Indexes:*
- `UX_Tenants_Code`: Unique on `(Code)` WHERE `IsDeleted = 0`.

#### `platform.Branches`
| Column | Type | Nullable | Default | Description |
|---|---|---|---|---|
| `Id` | `UNIQUEIDENTIFIER` | NO | PK | Branch identifier |
| `TenantId` | `UNIQUEIDENTIFIER` | NO | FK | Tenant scope |
| `Code` | `NVARCHAR(32)` | NO | | Branch code (e.g. `HQ-MUMBAI`) |
| `Name` | `NVARCHAR(256)` | NO | | Branch / office name |
| `GstNumber` | `NVARCHAR(15)` | YES | | State-specific GSTIN (India) |
| `StateCode` | `NVARCHAR(2)` | YES | | 2-digit state code |
| `Country` | `NVARCHAR(3)` | NO | 'IND' | ISO 3-letter country code |
| `IsActive` | `BIT` | NO | 1 | Status |

*Indexes:*
- `UX_Branches_TenantId_Code`: Unique on `(TenantId, Code)` WHERE `IsDeleted = 0`.
- `IX_Branches_TenantId`: Index on `(TenantId)`.

#### `platform.Warehouses`
| Column | Type | Nullable | Default | Description |
|---|---|---|---|---|
| `Id` | `UNIQUEIDENTIFIER` | NO | PK | Warehouse identifier |
| `TenantId` | `UNIQUEIDENTIFIER` | NO | | Tenant scope |
| `BranchId` | `UNIQUEIDENTIFIER` | NO | FK | Associated operating branch |
| `Code` | `NVARCHAR(32)` | NO | | Warehouse code (e.g. `WH-BHIWANDI`) |
| `Name` | `NVARCHAR(256)` | NO | | Facility / storage location name |
| `Location` | `NVARCHAR(512)` | YES | | Physical address |
| `IsActive` | `BIT` | NO | 1 | Status |

*Indexes:*
- `UX_Warehouses_TenantId_BranchId_Code`: Unique on `(TenantId, BranchId, Code)` WHERE `IsDeleted = 0`.

#### `platform.ExchangeRates`
| Column | Type | Nullable | Description |
|---|---|---|---|
| `Id` | `UNIQUEIDENTIFIER` | NO | Rate identifier |
| `TenantId` | `UNIQUEIDENTIFIER` | NO | Tenant scope |
| `FromCurrency` | `NVARCHAR(3)` | NO | Source currency (e.g. `USD`) |
| `ToCurrency` | `NVARCHAR(3)` | NO | Target currency (e.g. `INR`) |
| `Rate` | `DECIMAL(18,6)` | NO | Conversion multiplier |
| `EffectiveDate` | `DATETIME2` | NO | Timestamp effective from |

---

### Schema: `identity`

#### `identity.Permissions`
Reference catalog of all system permissions (e.g., `PRODUCT_VIEW`, `SALESORDER_CREATE`, `SALESORDER_APPROVE`).
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `Code`: `NVARCHAR(128)` (Unique)
- `Module`: `NVARCHAR(64)`
- `Description`: `NVARCHAR(256)`

#### `identity.Roles`
Tenant-scoped roles (e.g., `TenantAdmin`, `SalesManager`, `Accountant`).
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `TenantId`: `UNIQUEIDENTIFIER`
- `Name`: `NVARCHAR(64)`
- `Description`: `NVARCHAR(256)`
- `IsSystemRole`: `BIT`

#### `identity.Users`
Tenant-scoped user identities.
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `TenantId`: `UNIQUEIDENTIFIER`
- `Email`: `NVARCHAR(256)`
- `PasswordHash`: `NVARCHAR(512)`
- `FullName`: `NVARCHAR(128)`
- `PhoneNumber`: `NVARCHAR(32)`
- `IsActive`: `BIT`

#### Relation Tables
- `identity.RolePermissions`: `(RoleId, PermissionId)`
- `identity.UserRoles`: `(UserId, RoleId)`
- `identity.UserBranches`: `(UserId, BranchId)` (determines branch-level isolation)

---

### Schema: `audit`

#### `audit.AuditLogs`
Immutable record of all business and security actions.
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `TenantId`: `UNIQUEIDENTIFIER`
- `UserId`: `UNIQUEIDENTIFIER`
- `UserEmail`: `NVARCHAR(256)`
- `Action`: `NVARCHAR(64)` (`Create`, `Update`, `Delete`, `Login`, `Export`, `Approve`)
- `EntityName`: `NVARCHAR(128)`
- `EntityId`: `NVARCHAR(128)`
- `OldValuesJson`: `NVARCHAR(MAX)`
- `NewValuesJson`: `NVARCHAR(MAX)`
- `IpAddress`: `NVARCHAR(45)`
- `CorrelationId`: `NVARCHAR(64)`
- `TimestampUtc`: `DATETIME2`

---

### Schema: `masterdata`

#### `masterdata.Categories`
Hierarchical product categorization supporting infinite subcategories (e.g., Polymers → Polyethylene → HDPE).
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `TenantId`: `UNIQUEIDENTIFIER`
- `Code`: `NVARCHAR(32)`
- `Name`: `NVARCHAR(128)`
- `ParentId`: `UNIQUEIDENTIFIER` (Self-referencing FK)

#### `masterdata.UnitsOfMeasure`
Units of measure for inventory and billing (KG, MT, BAG, PCS, LTR, BOX, MTR).
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `TenantId`: `UNIQUEIDENTIFIER`
- `Code`: `NVARCHAR(16)`
- `Name`: `NVARCHAR(64)`
- `Symbol`: `NVARCHAR(16)`
- `IsBaseUnit`: `BIT`

#### `masterdata.Products`
Core product/item catalog. Features:
1. **Dual-Unit Support:** Base unit (e.g., `KG`) and secondary unit (e.g., `BAG`) with `ConversionFactor` (`DECIMAL(18,4)`, e.g., 25.0000 KG/BAG).
2. **Multi-Currency Pricing:** `PurchasePrice` + `PurchaseCurrency`, `SellingPrice` + `SellingCurrency`.
3. **Dynamic Attributes:** `AttributesJson` stores industry-specific properties (e.g., MFI, Density, Grade, Color) without altering database schema.
4. **GST Tax Classification:** `HsnCode` (e.g., `39012000`) and `GstRatePercent` (`DECIMAL(5,2)`).

#### `masterdata.Parties`
Unified party directory for **Customers**, **Suppliers**, or **Both**.
- `Id`: `UNIQUEIDENTIFIER` (PK)
- `TenantId`: `UNIQUEIDENTIFIER`
- `Code`: `NVARCHAR(64)`
- `Name`: `NVARCHAR(256)`
- `PartyType`: `INT` (1: Customer, 2: Supplier, 3: Both)
- `GstNumber`: `NVARCHAR(15)`
- `PanNumber`: `NVARCHAR(10)`
- `StateCode`: `NVARCHAR(2)`
- `CreditLimit`: `DECIMAL(18,2)` with `CreditLimitCurrency`
- `PaymentTermsDays`: `INT`

---

## 3. Query Filters & Runtime Interceptors

### Dynamic Query Filter Implementation
In `BaseDbContext`, query filters are resolved dynamically against the instance's `CurrentTenantId` property:

```csharp
modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted && e.TenantId == CurrentTenantId);
```

EF Core translates `CurrentTenantId` into a parameterized SQL filter on every query execution:
```sql
SELECT ... FROM masterdata.Products AS p
WHERE (p.IsDeleted = 0) AND (p.TenantId = @__ef_filter__CurrentTenantId_0)
```

To run administrative or cross-tenant reports, bypass via `.IgnoreQueryFilters()`.

---

## 4. Migration & Seeding Scripts

The database scripts are organized in:
- `database/scripts/01_Initial_Schema.sql`: Complete DDL schema creation.
- `database/seeds/01_System_Seeds.sql`: Permissions catalog and standard master data.
- `database/seeds/02_PlasticTrading_Demo_Seed.sql`: Flagship demo tenant ("Polymer Enterprises Ltd.") with polymer catalog, dual units, multi-currency rates, and customer/supplier profiles.
