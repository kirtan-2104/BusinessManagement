# Product Vision — Business Management SaaS

**Version:** 0.1 (Phase 0 — Discovery)
**Date:** 2026-10-12
**Status:** Draft — awaiting owner review and business-rule decisions

---

## 1. Vision Statement

Build a **production-grade, multi-tenant Business Management SaaS** that solves the real operational needs of a plastic trading company today, and can be extended — through configuration rather than code forks — to serve retail, wholesale, distribution, services, and other SME business types in the future.

The platform must be trustworthy, auditable, and financially correct from day one. Impressive-looking screens with incorrect numbers are not acceptable.

---

## 2. Problem Statement

Plastic trading businesses (and similar SMEs) typically suffer from:

- **No single source of truth** — stock figures on whiteboards, invoices in Excel, payments tracked in notebooks.
- **No audit trail** — no way to know who changed what and when.
- **Error-prone calculations** — GST, discounts and totals manually computed and inconsistently applied.
- **Disconnected workflows** — purchase, inventory, sales, and payment are tracked in separate tools with no linkage.
- **Ownership blind spots** — business owners have no real-time view of outstanding receivables, payables, or stock position.
- **No mobile access** — owners cannot check business health while away.

---

## 3. Target Market

### Initial (MVP)
- Plastic trading companies: raw material importers/traders, plastic granule distributors, plastic product wholesalers.
- Company size: 1–50 employees, 1–5 warehouses, INR-denominated operations.
- Jurisdiction: India (GST applicable).

### Future (SaaS expansion)
- General wholesale/distribution SMEs.
- Retail businesses.
- Service businesses.
- Manufacturing (light).
- Any SME requiring purchase → inventory → sales → payment → finance operations.

---

## 4. User Personas

### P1 — Business Owner / Managing Director
- **Goal:** Real-time visibility into sales, stock, outstanding, and cash position.
- **Access:** Full read, selective write. Uses mobile dashboard daily.
- **Pain point:** Doesn't know which customers owe money or what stock is available without calling staff.

### P2 — Operations Manager / Branch Manager
- **Goal:** Oversee daily purchase, inventory, and sales operations.
- **Access:** Full operational access for their branch/warehouse.
- **Pain point:** Cannot produce reliable reports quickly.

### P3 — Purchase Executive / Buyer
- **Goal:** Create purchase orders, record goods receipts, enter supplier invoices.
- **Access:** Purchase module only.
- **Pain point:** Duplicate invoice entry, no stock visibility when ordering.

### P4 — Sales Executive
- **Goal:** Create sales orders and invoices, check stock availability, record customer payments.
- **Access:** Sales and inventory lookup.
- **Pain point:** Prices are inconsistent; stock checking is manual.

### P5 — Accounts Executive / Bookkeeper
- **Goal:** Record payments, expenses, reconcile receivables/payables, generate reports.
- **Access:** Finance, payment, expense, reporting modules.
- **Pain point:** Payments not linked to invoices; outstanding balance not reliable.

### P6 — Warehouse Keeper / Store Person
- **Goal:** Record stock movements, transfers, adjustments.
- **Access:** Inventory module only.
- **Pain point:** Paper-based stock records; discrepancies discovered only during physical count.

### P7 — Platform Administrator (SaaS)
- **Goal:** Manage tenants, plans, billing, onboarding.
- **Access:** Platform admin only — completely separated from tenant business data.
- **Note:** This role must never overlap with tenant roles.

---

## 5. Business Capabilities

| Capability | MVP | Post-MVP |
|---|---|---|
| Multi-tenant company/branch/warehouse | YES | YES |
| Authentication and RBAC | YES | YES |
| Product / category / unit masters | YES | YES |
| Customer / supplier masters | YES | YES |
| Purchase-to-Pay workflow | YES | YES |
| Inventory / stock ledger | YES | YES |
| Warehouse transfer and adjustment | YES | YES |
| Order-to-Cash / Sales workflow | YES | YES |
| Customer receipts | YES | YES |
| Supplier payments | YES | YES |
| Expense management | YES | YES |
| GST / tax abstraction | YES (basic) | YES (full) |
| Reports — stock, sales, purchase, outstanding | YES | YES |
| Owner dashboard | YES | YES |
| Audit trail | YES | YES |
| Invoice PDF generation | YES | YES |
| Angular responsive web UI | YES | YES |
| .NET MAUI mobile app | YES (owner/quick ops) | YES (full) |
| Chart of accounts / journal foundation | YES (basic) | YES (full) |
| Tenant custom fields / labels | NO | YES |
| Configurable workflow engine | NO | YES |
| SaaS subscription / plan management | NO | YES |
| Platform administration | NO | YES |
| AI business assistant | NO | YES |
| Automated QA / security hardening | YES | YES |
| CI/CD + deployment | YES | YES |

---

## 6. Core Workflows

### 6.1 Purchase-to-Pay
```
Supplier Master
    -> Purchase Order (optional; may be skipped for spot purchases)
    -> Goods Receipt Note (GRN) — triggers inventory IN movement
    -> Purchase Invoice (linked to GRN) — triggers supplier payable
    -> Supplier Payment — settles payable
    -> Optional: Supplier Credit Note / Return
```

### 6.2 Order-to-Cash / Sales
```
Customer Master
    -> Quotation (optional)
    -> Sales Order
    -> Delivery / Issue — triggers inventory OUT movement
    -> Sales Invoice (linked to delivery) — triggers customer receivable
    -> Customer Receipt (payment) — settles receivable
    -> Optional: Sales Return / Credit Note
```

### 6.3 Inventory
```
Opening Balance Entry
    -> Stock Inward (from GRN)
    -> Stock Outward (from Sales Delivery)
    -> Warehouse Transfer (IN/OUT pair)
    -> Stock Adjustment (with reason and authorization)
    -> Stock Ledger (immutable audit trail)
    -> Stock Position Report (calculated from ledger)
```

### 6.4 Payment and Receipt
```
Sales Invoice -> Customer Receipt -> Allocation -> Close Receivable
Purchase Invoice -> Supplier Payment -> Allocation -> Close Payable
Expense -> Payment Method -> Expense Record
```

---

## 7. Non-Functional Requirements

| Requirement | Target |
|---|---|
| Multi-tenancy | Full data isolation per tenant; server-enforced |
| Security | OWASP Top 10 mitigated; RBAC permission-based |
| Data integrity | Authoritative calculations on server; DB constraints; concurrency handling |
| Auditability | All critical mutations recorded with actor/timestamp |
| Performance | Report queries < 3s on 2 years realistic data; API < 500ms P95 |
| Availability | 99.5% uptime target (single-region to start) |
| Scalability | Modular monolith — no premature microservices |
| Maintainability | Clean Architecture; documented decisions |
| Mobile | .NET MAUI; Android and iOS; same backend APIs |
| Observability | Structured logging; health checks; error alerting |
| Backup | Daily automated backup; tested recovery |
| Compliance | GST/tax rules verified with qualified professional before production |

---

## 8. MVP Boundary (Explicit)

### IN SCOPE for MVP
All items marked YES in the capability table above.

### OUT OF SCOPE for MVP (Phase 14+)
- Tenant custom fields, custom labels, custom document templates
- Visual workflow designer / approval engine
- SaaS subscription billing integration (Stripe, Razorpay, etc.)
- Platform-level tenant administration portal
- AI business assistant
- Full double-entry accounting module
- Barcode / QR scanning (MAUI — depends on hardware availability)
- Offline sync (MAUI)
- Multi-currency (unless explicitly required before launch)
- Integrations (Tally, Zoho, GST portal, e-invoice API)

---

## 9. Success Metrics for MVP

- A complete Purchase -> GRN -> Invoice -> Payment cycle completes with correct stock and payable effects.
- A complete Sales -> Delivery -> Invoice -> Receipt cycle completes with correct stock and receivable effects.
- Stock position matches physical count within acceptable tolerance.
- GST-structured invoice PDF is generated (verified by accountant before production use).
- Owner can view real-time dashboard on mobile.
- All critical actions are audited.
- No cross-tenant data leakage in automated tests.

---

## 10. Assumptions (require owner confirmation)

- ASSUMPTION-001: The initial tenant is a single plastic trading company with one or more branches/warehouses in India.
- ASSUMPTION-002: The primary currency is INR. Multi-currency is not in MVP scope.
- ASSUMPTION-003: GST is applicable. The specific GST configuration (CGST/SGST/IGST applicability, HSN codes, tax slabs) must be verified with a qualified CA/tax professional before production use.
- ASSUMPTION-004: Product stock is tracked by quantity (units/kg/pcs — to be confirmed). Grade, type, and specification are tracked as product attributes.
- ASSUMPTION-005: The business operates with a standard financial year (April–March, India). This must be confirmed.
- ASSUMPTION-006: The initial deployment target is a single cloud region. DR strategy TBD.
- ASSUMPTION-007: Email is the initial notification channel. SMS/WhatsApp for payment reminders is post-MVP.

---

*Document owner: Business Owner / Product Owner*
*Next review: After Phase 0 business-rule interrogation (Phase 0B)*
