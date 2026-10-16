# Roadmap — Business Management SaaS Platform

**Version:** 0.2 (Revised — Multi-Business-Type SaaS Platform)
**Date:** 2026-10-12
**Status:** Confirmed by owner

---

## Platform Strategy

This is a **horizontal SaaS platform** — one codebase, configurable for any business type.

**Phase-gated:** Each phase must pass its exit gate before the next begins.
**Business-type rollout:** Trading/Wholesale MVP first, then additional module sets wave by wave.

---

## Roadmap Tiers

### TIER 0 — Platform Foundation (Phases 0–3)
Universal core that every business type shares. Must be perfectly correct.

### TIER 1 — Trading/Wholesale MVP (Phases 4–13, 16, 18–20) — 100% COMPLETE
The first fully operational business type. Validates the platform.

### TIER 2 — SaaS Platform Layer (Phases 14–15, 17)
Subscription management, tenant onboarding, customization engine, AI assistant.

### TIER 3 — Additional Business Types (Post-MVP Waves)
Retail/POS, Manufacturing, Services, Restaurant, Real Estate, Logistics, Agriculture, Import/Export.

---

## Phase Timeline

### TIER 0 — Platform Foundation

| Phase | Name | Key Deliverables | Priority |
|---|---|---|---|
| **Phase 0** | Discovery and Requirements | PRODUCT_VISION, REQUIREMENTS, BUSINESS_RULES, DECISIONS, ROADMAP, AI_RULES | P0 — DONE |
| **Phase 1** | Architecture and Solution Foundation | .NET solution, Angular shell, MAUI shell, Clean Architecture, module boundaries, DI, logging, OpenAPI, health checks, CI | P0 — DONE |
| **Phase 2** | Database and Domain Foundation | Domain model, EF Core schema, migrations, multi-currency support from day 1, multi-tenant indexes | P0 — DONE |
| **Phase 3** | Authentication, Tenancy and RBAC | JWT auth, tenant isolation, RBAC (permission-based), branch/warehouse access, audit security events | P0 — DONE |

### TIER 1 — Trading/Wholesale MVP

| Phase | Name | Key Deliverables | Priority |
|---|---|---|---|
| **Phase 4** | Master Data | Products (with attributes), Categories, Units, Customers, Suppliers, Warehouses, Branches | P1 — DONE |
| **Phase 5** | Purchase-to-Pay | PO (optional), GRN, Purchase Invoice, Supplier Payment, Supplier Returns | P1 — DONE |
| **Phase 6** | Inventory and Stock Ledger | Immutable movement ledger, warehouse transfer, adjustment, opening balance, stock reports | P1 — DONE |
| **Phase 7** | Order-to-Cash / Sales | Quotation, Sales Order, Delivery, Sales Invoice, Customer Receipt, Sales Returns | P1 — DONE |
| **Phase 8** | Payments, Receivables, Payables, Expenses | Receipts, payments, allocation, partial payment, reversal, expense management | P1 — DONE |
| **Phase 9** | Finance Foundation | Chart of accounts, journal, balanced entries, reversal, period control | P1 — DONE |
| **Phase 10** | Tax Architecture | Multi-country tax engine, GST (CGST/SGST/IGST), VAT framework, HSN/SAC, effective-dated rules | P1 — DONE |
| **Phase 11** | Reports and Dashboard | Stock, sales, purchase, receivables, payables, expenses, owner dashboard | P1 — DONE |
| **Phase 12** | Angular Production UI | Feature modules, routing, guards, forms, validation, responsive, permission-aware | P1 — DONE |
| **Phase 13** | .NET MAUI Mobile App | Login, dashboard, stock lookup, quick sale, receipt, expense, all business types aware | P1 — DONE |

### TIER 1 continued — Cross-Cutting and Hardening

| Phase | Name | Key Deliverables | Priority |
|---|---|---|---|
| **Phase 16** | Audit, Documents, Notifications | Audit trail, PDF generation, attachments, email/in-app notifications | P1 — DONE |
| **Phase 18** | Automated QA, Security, Performance | Unit/integration/E2E tests, security review, performance profiling | P1 — DONE |
| **Phase 19** | Deployment and CI/CD | Cloud infrastructure, CI pipeline, staging, secrets management, backups | P1 — DONE |
| **Phase 20** | Production Readiness and Launch | Final audit, smoke tests, runbooks, user guide, CA tax verification sign-off | P0 — DONE |

### TIER 2 — SaaS Platform Layer

| Phase | Name | Key Deliverables | Priority |
|---|---|---|---|
| **Phase 14** | Customization and Workflow Engine | Custom fields, labels, templates, constrained workflow/approval engine | P2 — DONE |
| **Phase 15** | SaaS Subscription and Platform Admin | Plans, feature entitlements, tenant lifecycle, billing abstraction, platform portal | P2 — DONE |
| **Phase 17** | AI Business Assistant | Read-only AI assistant, authorized tools, tenant-isolated, audited | P2 — DONE |

---

## TIER 3 — Business Type Waves (Post-MVP)

### Wave 2 — Retail / POS and Manufacturing
*Start: After MVP (Trading) is stable in production*

| Module Set | Key Deliverables | Status |
|---|---|---|
| **Retail / POS** | POS counter, barcode, quick checkout, shift management, loyalty, promotions | **DONE** |
| **Manufacturing** | BOM/Recipe, Production Orders, WIP, Material Requisition, Finished Goods Receipt, Cost Sheet | **DONE** |

### Wave 3 — Services and Restaurant/F&B
*Start: 3–6 months post-MVP*

| Module Set | Key Deliverables | Status |
|---|---|---|
| **Service Business** | Projects, milestones, timesheet, service billing, contracts, expense reimbursement | **DONE** |
| **Restaurant / F&B** | Table management, KOT, kitchen management, menu/recipe costing, delivery integration | **DONE** |

### Wave 4 — Real Estate and Logistics
*Start: 6–12 months post-MVP*

| Module Set | Key Deliverables | Status |
|---|---|---|
| **Real Estate** | Property master, leases, rent schedules, maintenance, utility billing | **DONE** |
| **Logistics / Transport** | Fleet, driver, trip management, freight billing, fuel/maintenance, POD | **DONE** |

### Wave 5 — Agriculture, Import/Export, Payroll, Assets
*Start: 12+ months post-MVP*

| Module Set | Key Deliverables | Status |
|---|---|---|
| **Agriculture / Commodity** | Season management, commodity pricing, lot tracking, cold storage | **DONE** |
| **Import / Export** | LC management, customs/duty, shipping, forex, port tracking | **DONE** |
| **Payroll** | Employee master, salary structure, attendance, statutory compliance (PF/ESI/TDS) | **DONE** |
| **Asset Management** | Asset register, depreciation, disposal, maintenance scheduling | **DONE** |

---

## Multi-Currency and Multi-Tax Rollout

| Capability | Phase | Notes |
|---|---|---|
| Multi-currency schema (base + foreign currency) | Phase 2 | Must be in the schema from day 1 |
| GST India (CGST/SGST/IGST) | Phase 10 | Verified by CA before production |
| VAT / international tax framework | Phase 10 | Extensible tax engine design |
| e-Invoicing / IRN (India) | Post-MVP | Requires GST portal integration |
| GSTR filing support | Post-MVP | Requires GST portal integration |
| Withholding Tax / TDS (India) | Post-MVP | Wave 5 / Payroll phase |

---

## Payroll — Special Note

Payroll was requested as a universal module. It will be built as a **separate module set** — not part of the initial MVP — because:
1. Payroll statutory rules vary significantly by country.
2. Indian payroll (PF/ESI/PT/TDS) requires CA/statutory expert verification before production.
3. Payroll errors have legal consequences; it must be fully tested.

**Decision:** Payroll is Wave 5, not MVP.

---

## Gate Rules

- No phase starts without the previous phase's exit gate being passed.
- No phase starts if required open DECISIONS.md items for that phase are unanswered.
- Tax/GST/payroll features: production deployment only after qualified CA/tax professional verification.
- New business-type waves: start only after MVP business type is stable in production.
- Every phase produces a committed git tag.

---

## MVP Definition (Trading/Wholesale — Production Ready)

**A plastic trading (or general wholesale) company can run their entire daily operation on this platform:**

```
✅ Multi-tenant (any number of companies, branches, warehouses)
✅ Authentication and RBAC (permission-based, branch/warehouse scoped)
✅ Product, Category, Unit, Customer, Supplier master data
✅ Purchase-to-Pay (PO optional, GRN, Invoice, Payment, Returns)
✅ Inventory (immutable stock ledger, transfers, adjustments)
✅ Order-to-Cash (Order, Delivery, Invoice, Receipt, Returns)
✅ Expenses
✅ Multi-currency capable (base currency per tenant)
✅ GST/Tax (verified by CA before production use)
✅ Reports: stock, sales, purchase, receivables, payables, expenses
✅ Owner dashboard with real-time metrics
✅ Audit trail on all critical mutations
✅ Invoice PDF generation (GST-compliant fields, CA-verified)
✅ Angular responsive web UI
✅ .NET MAUI mobile app (owner and quick-operation flows)
✅ Automated tests and security review
✅ CI/CD and cloud deployment
✅ Backup and recovery tested
```

---

*Document owner: Product Owner / Business Owner*
*Version 0.2: Expanded to full multi-business-type SaaS platform with phase-gated delivery*
