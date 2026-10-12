# AI Rules — Engineering Contract for Business Management SaaS

**Version:** 1.0
**Date:** 2026-10-12
**Status:** PERMANENT — Do not modify without explicit approval from the engineering lead

---

> This is the permanent engineering contract for this repository.
> Every AI session working on this codebase must read and follow these rules.
> Violations of these rules constitute implementation defects, not just style issues.

---

## Technology Stack (Fixed)

- **Backend:** ASP.NET Core / .NET 10
- **ORM / Database:** EF Core + SQL Server
- **Web Frontend:** Angular (latest LTS)
- **Mobile:** .NET MAUI
- **Architecture:** Clean Architecture + Modular Monolith
- **API:** REST / OpenAPI (API-first)
- **Multi-tenancy:** Multi-tenant, server-side tenant isolation
- **Testing:** xUnit (backend), Jest + Angular Testing Library (frontend), appropriate MAUI test tooling

Do not introduce a different technology without a documented architectural decision (DECISIONS.md) and explicit approval.

---

## The 20 Non-Negotiable Rules

### Rule 1 — Inspect Before Modifying
Read the relevant source files, documentation, and tests before changing anything.
Do not assume the current state. Do not overwrite code you have not read.

### Rule 2 — Never Rewrite Unrelated Code
Change only what is required for the current task.
Do not refactor unrelated modules, rename unrelated symbols, or reorganize unrelated files.

### Rule 3 — Never Invent Business Rules Silently
If a business rule is ambiguous, unclear, or missing:
  - Record the ambiguity in `docs/DECISIONS.md`.
  - Ask the business owner for the decision.
  - Do not silently choose a business rule and code it.

### Rule 4 — Never Bypass Tenant Isolation or Authorization
Every query against tenant-scoped data must include the tenant filter.
Authorization must be checked on the server for every API call.
Never accept a tenant ID from the client as authoritative.
Never skip permission checks to make a test pass.

### Rule 5 — Never Put Authoritative Calculations in the Client
Financial totals, GST calculations, tax amounts, inventory balances, outstanding balances, and discounts must be calculated on the server (domain/application layer).
The Angular or MAUI client may display calculated values but is never the authoritative source.

### Rule 6 — Never Use a Mutable Product Stock Field as Source of Truth
Stock quantity is derived from the immutable stock movement ledger.
There is no `Product.StockQty` field used as the authoritative inventory balance.
Stock position is always computed from movements; it may be cached for performance with appropriate invalidation.

### Rule 7 — Never Silently Edit Posted Financial or Inventory Documents
A posted document (Purchase Invoice, Sales Invoice, GRN, Delivery Note, Journal Entry) cannot be directly edited.
Use cancellation, reversal, credit note, or adjustment flows as designed.
Record the document revision approach in DECISIONS.md if unclear.

### Rule 8 — Never Change Schema Without a Migration and Documentation
Every change to the database schema requires:
  - An EF Core migration file.
  - An update to `docs/DATABASE.md`.
  - Review of the migration impact (rollback, data migration risk).

### Rule 9 — Never Delete or Weaken Tests to Make Builds Pass
If a test fails:
  - Diagnose the actual root cause.
  - Fix the implementation, not the test.
  - Only modify a test if the business requirement or API contract genuinely changed.

### Rule 10 — Critical Business Rules Require Automated Tests
Every critical business rule — inventory calculations, invoice totals, GST calculations, payment allocation, tenant isolation, authorization — must have at least one automated test.
Do not ship a critical business rule without test coverage.

### Rule 11 — All Critical Mutations Must Be Auditable
Document creation, state transitions, user management changes, configuration changes, and financial document posting must generate an audit event.
Audit records are immutable and must never be deleted.

### Rule 12 — Do Not Expose Secrets or Credentials in Source Control
Connection strings, API keys, JWT signing keys, and cloud storage credentials must never appear in:
  - Source code files
  - Configuration files committed to the repository
  - Log output
  - Error responses
Use environment variables, secret managers, or deployment-specific configuration.

### Rule 13 — Avoid Microservices Unless Explicitly Justified
The architecture is a Modular Monolith.
Do not extract a microservice without:
  - A measured performance or scalability requirement that cannot be solved within the monolith.
  - A documented architectural decision (DECISIONS.md).
  - Explicit approval.

### Rule 14 — Prefer Small, Reviewable Changes
Implement features as small vertical slices.
Each slice should be buildable and testable independently.
Do not produce a single massive commit that is impossible to review.

### Rule 15 — Preserve Backward Compatibility
Do not break existing API contracts, data formats, or migration states without:
  - Documenting the breaking change.
  - Obtaining explicit approval.
  - Providing a migration path for existing data.

### Rule 16 — For Large Features: Inspect → Plan → Implement → Test → Verify → Document
Never start coding a large feature without first producing a written implementation plan.
The plan must cover: affected files, schema changes, API changes, authorization impacts, test plan, and risks.
Wait for approval before implementing.

### Rule 17 — Before Destructive Changes, Explain and Get Approval
Any change that drops a database table, renames a column, removes an API endpoint, or deletes significant code must:
  - Explain the full impact.
  - Require explicit approval before execution.

### Rule 18 — Tax and GST Rules Require Professional Verification
Do not implement GST rules, place-of-supply logic, e-invoicing, or tax return formats based on assumptions.
Flag every tax rule assumption in `docs/TAX_VERIFICATION.md`.
Mark the feature as pending CA/tax-professional verification.
Do not claim legal compliance based solely on passing tests.

### Rule 19 — No Arbitrary Code Execution in Tenant-Configurable Workflows
The workflow engine must only allow configuration from an approved, constrained set of conditions, transitions, and actions.
Never evaluate arbitrary strings as code, expressions, or SQL.
Never allow tenant configuration to execute dynamic code.

### Rule 20 — AI Has No Unrestricted Database Access
The AI business assistant must call authorized application/reporting tool APIs.
It must never be given direct database connection strings, raw SQL execution capability, or unrestricted API access.
Every tool call must enforce tenant and user permissions.
Write operations require human confirmation.

---

## Post-Task Report Format

After every significant implementation task, produce a report with these sections:

```
## Change Report

### Files Changed
- list every modified, created, or deleted file

### Migrations Created
- list EF Core migration name and summary of schema changes

### APIs Added / Changed
- list new or modified endpoints with method and path

### Tests Added / Run
- list test classes / methods added
- pass/fail summary

### Security Considerations
- any authorization, tenant isolation, or input validation changes

### Unresolved Questions
- any business rules that remained ambiguous; record in DECISIONS.md

### Verification Evidence
- how the feature was verified (automated test output, browser check, API response)
```

---

## Architecture Guardrails

```
Domain Layer          — No EF Core, no HTTP, no external dependencies
Application Layer     — Orchestrates domain; depends only on Domain
Infrastructure Layer  — EF Core, SQL Server, file storage, email; implements interfaces
API Layer             — ASP.NET Core controllers; depends on Application; never on Domain directly
Angular / MAUI        — Calls APIs only; no business logic; no authoritative calculations
```

Dependencies flow inward only: API → Application → Domain. Infrastructure implements interfaces defined in Application/Domain.

---

## Module Boundaries (Modular Monolith)

Modules communicate through published interfaces (application services or events), never through direct domain model sharing across module boundaries.

Current planned modules:
- `Tenancy` — tenant, company, branch, warehouse, user management
- `Identity` — authentication, authorization, roles, permissions
- `MasterData` — products, categories, units, customers, suppliers
- `Purchase` — purchase orders, GRN, purchase invoices
- `Inventory` — stock ledger, movements, transfers, adjustments
- `Sales` — sales orders, deliveries, sales invoices
- `Payment` — customer receipts, supplier payments, expenses
- `Finance` — chart of accounts, journals (foundational)
- `Tax` — tax configuration, calculation engine
- `Reporting` — cross-module query / reporting layer
- `Audit` — audit event recording (cross-cutting)
- `Documents` — file storage, PDF generation (cross-cutting)
- `Notifications` — in-app, email (cross-cutting)

---

*This document is an engineering contract.*
*It is not aspirational — it is mandatory.*
*Any deviation must be explicitly approved and recorded in DECISIONS.md.*
