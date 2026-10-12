# Requirements — Business Management SaaS Platform

**Version:** 0.2 (Revised — Multi-Business-Type Platform)
**Date:** 2026-10-12
**Status:** Updated to reflect all-business-type SaaS platform vision

---

## 1. Platform Scope

This platform serves **any SME business type** through a single configurable codebase.
Business types confirmed for support: Plastic/Raw Material Trading, General Wholesale/Distribution,
Retail/POS, Manufacturing, Service Business, Restaurant/F&B, Real Estate,
Logistics/Transport, Agriculture/Commodity Trading, Import/Export.

**MVP:** Trading/Wholesale fully operational. All other types added in waves post-MVP.

---

## 2. Universal Platform Requirements (All Business Types)

---

### 2.1 Tenancy and Business-Type Configuration

| ID | Requirement | Priority |
|---|---|---|
| TENANT-01 | The platform supports unlimited tenants with full data isolation. | MVP |
| TENANT-02 | Each tenant selects a **business type** at signup. The platform adapts active modules and UI accordingly. | MVP (design), Wave 2+ (non-trading types) |
| TENANT-03 | A tenant represents one registered business entity (company). | MVP |
| TENANT-04 | A tenant can have multiple branches/locations. | MVP |
| TENANT-05 | Each branch/location can have one or more warehouses/stock locations. | MVP |
| TENANT-06 | Tenant identity is derived exclusively from authenticated server-side claims. Never client-supplied. | MVP |
| TENANT-07 | Business-type determines which module sets are available; the subscription plan further gates features within those sets. | MVP (design) |
| TENANT-08 | Platform administration is completely isolated from tenant business data. Platform admins cannot access tenant business records. | MVP |

---

### 2.2 Authentication and Authorization

| ID | Requirement | Priority |
|---|---|---|
| AUTH-01 | Email + password authentication with JWT tokens. | MVP |
| AUTH-02 | Token refresh mechanism. | MVP |
| AUTH-03 | Account lockout after repeated failures (configurable threshold). | MVP |
| AUTH-04 | Authorization is **permission-based** in all business code — not role-name-based. | MVP |
| AUTH-05 | Roles are tenant-scoped named groups of permissions. | MVP |
| AUTH-06 | Users can hold multiple roles. Permissions are unioned across roles. | MVP |
| AUTH-07 | Branch/warehouse access is restricted per user. | MVP |
| AUTH-08 | Inactive/suspended users cannot authenticate or call APIs. | MVP |
| AUTH-09 | All security events (login, logout, failed auth, role/permission change) are audited. | MVP |
| AUTH-10 | Two-factor authentication (2FA/TOTP) — post-MVP but design must allow it. | Post-MVP |

---

### 2.3 Multi-Currency (Universal — Required from Day 1)

| ID | Requirement | Priority |
|---|---|---|
| CURR-01 | Every tenant has a configured **base currency** (e.g., INR for India). | MVP |
| CURR-02 | All monetary database columns store a **currency code** alongside the amount. | MVP |
| CURR-03 | Foreign currency transactions record the **exchange rate** at time of transaction. | MVP |
| CURR-04 | Reports show amounts in base currency; original foreign currency amount is preserved. | MVP |
| CURR-05 | Exchange rate management (manual entry; automatic feed is post-MVP). | MVP |
| CURR-06 | Currency rounding rules are configurable per currency. | MVP |

---

### 2.4 Multi-Country Tax Engine (Universal)

| ID | Requirement | Priority |
|---|---|---|
| TAX-01 | The tax engine is pluggable — supports any country's tax model through configuration. | MVP (design) |
| TAX-02 | **GST India:** CGST, SGST, IGST, CESS; HSN/SAC codes; place-of-supply; configurable rates. | MVP |
| TAX-03 | **VAT/International:** Configurable tax types, rates, and applicability rules per country. | MVP (framework), Post-MVP (specific countries) |
| TAX-04 | Tax rules are **effective-dated** — rate changes do not retroactively affect posted documents. | MVP |
| TAX-05 | All tax calculations are **server-side**; clients only display results. | MVP |
| TAX-06 | Tax is configured at tenant level with product-level overrides (HSN-based). | MVP |
| TAX-07 | Tax reports are per tax period, per tax type. | MVP |
| TAX-08 | e-Invoicing (IRN/QR) integration — post-MVP. Requires GST portal API access. | Post-MVP |
| TAX-09 | GSTR filing support — post-MVP. | Post-MVP |
| TAX-10 | Withholding Tax / TDS — post-MVP (requires statutory expert verification). | Post-MVP |

---

### 2.5 Audit (Universal)

| ID | Requirement | Priority |
|---|---|---|
| AUD-01 | Every critical mutation creates an immutable audit event. | MVP |
| AUD-02 | Audit captures: tenant, actor, timestamp, action, entity, entity ID, source, before/after summary. | MVP |
| AUD-03 | Audit records are never deleted or modified by any user, including platform admins. | MVP |
| AUD-04 | Authorized users can search audit logs with filters (date, user, action, entity). | MVP |
| AUD-05 | Sensitive data (passwords, tokens, full card numbers) never appears in audit records. | MVP |

---

### 2.6 Documents and Notifications (Universal)

| ID | Requirement | Priority |
|---|---|---|
| DOC-01 | PDF generation for invoices, delivery notes, purchase orders (all business types). | MVP |
| DOC-02 | Document attachments with authorization — per-entity, per-tenant. | MVP |
| DOC-03 | Documents never accessible via predictable public URLs. | MVP |
| DOC-04 | Document storage provider is abstracted (local for MVP; cloud for production). | MVP |
| NOTIF-01 | In-app notifications. | MVP |
| NOTIF-02 | Email notifications (transactional). | MVP |
| NOTIF-03 | SMS/WhatsApp notifications. | Post-MVP |
| NOTIF-04 | Notification templates are tenant-configurable (content, language). | Post-MVP |

---

### 2.7 Reporting and Dashboard (Universal)

| ID | Requirement | Priority |
|---|---|---|
| RPT-01 | Reporting layer is separate from transactional layer (read-optimized queries). | MVP |
| RPT-02 | All reports respect tenant, branch, warehouse, and user permissions. | MVP |
| RPT-03 | Report values link to underlying source transactions. | MVP |
| RPT-04 | Business-type-aware dashboard — shows metrics relevant to the active business type. | MVP (Trading), Wave 2+ (others) |
| RPT-05 | Reports do not load entire datasets into application memory — server-side aggregation. | MVP |

---

### 2.8 Customization Engine (Platform-Level)

| ID | Requirement | Priority |
|---|---|---|
| CUST-01 | Tenants can add custom fields to entities (within safe limits). | Phase 14 |
| CUST-02 | Tenants can rename labels (field names, module names) without code changes. | Phase 14 |
| CUST-03 | Tenants can configure document templates (invoice layout, letterhead). | Phase 14 |
| CUST-04 | Tenants can configure approval workflows (constrained — no arbitrary code). | Phase 14 |
| CUST-05 | Core identity, security, inventory, accounting, and tax invariants cannot be disabled by customization. | Phase 14 |

---

### 2.9 AI Business Assistant (Platform-Level)

| ID | Requirement | Priority |
|---|---|---|
| AI-01 | AI assistant answers business questions using authorized application/reporting tools. | Phase 17 |
| AI-02 | AI has no direct database access. | Phase 17 |
| AI-03 | AI is read-only in initial release. Write operations require human confirmation in future. | Phase 17 |
| AI-04 | AI tool calls are audited and tenant-isolated. | Phase 17 |
| AI-05 | AI understands the active business type and adapts its queries accordingly. | Phase 17 |

---

### 2.10 SaaS Subscription and Platform Administration

| ID | Requirement | Priority |
|---|---|---|
| SAAS-01 | Subscription plans gate which business-type module sets and features are available. | Phase 15 |
| SAAS-02 | Tenant lifecycle: Trial → Active → Suspended → Cancelled. | Phase 15 |
| SAAS-03 | Platform admin portal is completely separate from tenant application. | Phase 15 |
| SAAS-04 | Billing integration is abstracted (Stripe, Razorpay, or other provider configurable). | Phase 15 |
| SAAS-05 | Usage limits (number of users, transactions, storage) are enforceable per plan. | Phase 15 |

---

## 3. Trading / Wholesale Module Requirements

*(The first complete business-type implementation — MVP)*

---

### 3.1 Master Data

See original REQUIREMENTS.md sections 2.3 (Products), 2.4 (Parties) — these now live under the Trading module set.

Additional confirmed decisions:
- Products tracked **by weight** (KG/MT) primarily — decimal quantities required.
- Financial year: **January to December** (calendar year).

---

### 3.2 Purchase-to-Pay
*(See REQUIREMENTS.md v0.1 section 2.5 — unchanged)*

### 3.3 Inventory / Stock Ledger
*(See REQUIREMENTS.md v0.1 section 2.6 — unchanged)*

### 3.4 Order-to-Cash / Sales
*(See REQUIREMENTS.md v0.1 section 2.7 — unchanged)*

### 3.5 Payments, Receivables, Payables, Expenses
*(See REQUIREMENTS.md v0.1 sections 2.8, 2.9 — unchanged)*

### 3.6 Finance Foundation
*(See REQUIREMENTS.md v0.1 section 2.10 — unchanged)*

---

## 4. Retail / POS Module Requirements (Wave 2)

| ID | Requirement |
|---|---|
| POS-01 | Counter-based Point of Sale for quick item scanning and billing. |
| POS-02 | Barcode/QR scan support for products. |
| POS-03 | Multiple payment methods per transaction (split payment). |
| POS-04 | Cash drawer management, shift open/close. |
| POS-05 | Real-time inventory deduction per POS sale. |
| POS-06 | Customer loyalty points (optional per tenant). |
| POS-07 | Promotions and discounts configurable per product/category/date. |
| POS-08 | Returns and exchanges at POS. |
| POS-09 | End-of-day / Z-report for the cashier. |
| POS-10 | Offline mode for POS (sync when reconnected) — to be designed. |

---

## 5. Manufacturing Module Requirements (Wave 2)

| ID | Requirement |
|---|---|
| MFG-01 | Bill of Materials (BOM) — multi-level, version-controlled. |
| MFG-02 | Production Orders linked to Sales Orders or independent. |
| MFG-03 | Material Requisition from warehouse to production floor. |
| MFG-04 | Work in Progress (WIP) tracking by production order. |
| MFG-05 | Finished Goods Receipt from production into warehouse. |
| MFG-06 | Scrap/by-product handling in production. |
| MFG-07 | Production Cost Sheet (material + labour + overhead). |
| MFG-08 | Quality Check (basic pass/fail per production batch). |
| MFG-09 | Machine/work center management (basic). |

---

## 6. Service Business Module Requirements (Wave 3)

| ID | Requirement |
|---|---|
| SVC-01 | Service Contracts / Agreements with billing terms. |
| SVC-02 | Project phases and milestones. |
| SVC-03 | Timesheet / time tracking per employee per project. |
| SVC-04 | Service invoicing: by time, by milestone, or fixed fee. |
| SVC-05 | Expense reimbursement linked to project. |
| SVC-06 | Resource utilization reports. |
| SVC-07 | Retainer billing (recurring invoices). |

---

## 7. Restaurant / F&B Module Requirements (Wave 3)

| ID | Requirement |
|---|---|
| RES-01 | Table management with floor plan and status (Free/Occupied/Reserved). |
| RES-02 | KOT (Kitchen Order Ticket) generation per table. |
| RES-03 | Menu management with categories, items, prices, variants. |
| RES-04 | Recipe/Ingredient costing per menu item. |
| RES-05 | Inventory deduction based on recipe when item is sold. |
| RES-06 | Counter/takeaway POS. |
| RES-07 | Shift open/close and cash management. |
| RES-08 | Swiggy/Zomato integration (post-Wave 3). |
| RES-09 | GST on restaurant bills (dine-in vs takeaway rates — CA verify). |

---

## 8. Real Estate Module Requirements (Wave 4)

| ID | Requirement |
|---|---|
| RE-01 | Property master (buildings, floors, units/flats/plots). |
| RE-02 | Tenant/Lessee master and lease agreements. |
| RE-03 | Rent schedules (monthly/quarterly/annual). |
| RE-04 | Rent collection and reminder automation. |
| RE-05 | Maintenance requests and work orders. |
| RE-06 | Society/HOA accounting (maintenance charges, sinking fund). |
| RE-07 | NOC and document management per unit. |
| RE-08 | Utility billing (electricity, water — meter-based). |

---

## 9. Logistics / Transport Module Requirements (Wave 4)

| ID | Requirement |
|---|---|
| LOG-01 | Vehicle/Fleet master (type, registration, capacity). |
| LOG-02 | Driver master. |
| LOG-03 | Trip/Consignment management. |
| LOG-04 | Freight billing (per trip, per KG, per KM, per unit). |
| LOG-05 | Fuel management (fill-up records, mileage). |
| LOG-06 | Vehicle maintenance scheduling and records. |
| LOG-07 | Proof of Delivery (POD) capture. |
| LOG-08 | Route planning (basic). |

---

## 10. Payroll Module Requirements (Wave 5)

| ID | Requirement |
|---|---|
| PAY-01 | Employee master (profile, designation, department, bank details). |
| PAY-02 | Salary structure with configurable components (Basic, HRA, DA, allowances). |
| PAY-03 | Statutory deductions: PF, ESI, PT, TDS — India (requires CA verification). |
| PAY-04 | Attendance and leave management (leave types, accrual, encashment). |
| PAY-05 | Monthly payroll processing with payslip generation. |
| PAY-06 | Bank payment file generation. |
| PAY-07 | Form 16 / statutory reports. |
| PAY-08 | Multi-country payroll (country-specific compliance modules). |

---

## 11. Asset Management Module Requirements (Wave 5)

| ID | Requirement |
|---|---|
| AST-01 | Asset master (type, category, location, purchase details). |
| AST-02 | Depreciation calculation (straight-line and WDV methods). |
| AST-03 | Asset register — auditable per branch. |
| AST-04 | Asset disposal and write-off with financial effect. |
| AST-05 | Preventive maintenance schedule and records. |
| AST-06 | Insurance policy tracking per asset. |

---

## 12. Non-Functional Requirements

| ID | Requirement | Target |
|---|---|---|
| NFR-01 | API response P95 < 500ms under normal load | MVP |
| NFR-02 | Report queries < 3s on 2 years of realistic data | MVP |
| NFR-03 | System supports 100+ concurrent users per tenant | MVP |
| NFR-04 | All API endpoints are authenticated unless explicitly public | MVP |
| NFR-05 | HTTPS enforced everywhere | MVP |
| NFR-06 | Automated database backups, tested recovery | MVP |
| NFR-07 | Structured logging, queryable | MVP |
| NFR-08 | Health check endpoints for monitoring | MVP |
| NFR-09 | Schema changes versioned via EF Core migrations | MVP |
| NFR-10 | Build and tests run in CI on every push | MVP |
| NFR-11 | Multi-currency capable from database layer day 1 | MVP |
| NFR-12 | Business-type module activation is zero-downtime per tenant | Phase 14 |

---

## 13. Confirmed Owner Decisions (from Phase 0 interview)

| Decision | Answer |
|---|---|
| Supported business types | All 10 types (see Section 2) |
| Business-type configuration | Tenant selects at signup; UI/workflows adapt automatically |
| Universal modules | Purchase-to-Pay, Inventory, Order-to-Cash, POS, Manufacturing, Service/Project, Payroll, Assets, GST/Tax, Multi-currency |
| Product quantity tracking (Trading) | By weight — KG/MT; decimal quantities |
| Negative stock policy | Warn but allow |
| Financial year | January to December (calendar year) |

---

*Document owner: Engineering Team + Business Owner*
*Tax rules: Verified by qualified CA per jurisdiction before production*
*Version 0.2: Expanded to full multi-business-type SaaS platform*
