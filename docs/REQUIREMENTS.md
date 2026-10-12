# Requirements — Business Management SaaS (Plastic Trading MVP)

**Version:** 0.1 (Phase 0 — Discovery)
**Date:** 2026-10-12
**Status:** Draft — pending business-rule decisions from owner

---

## 1. Scope

This document covers the functional and non-functional requirements for the **MVP release** targeting a plastic trading company. Post-MVP SaaS platform requirements (customization engine, subscription billing, AI assistant) are listed but marked deferred.

---

## 2. Functional Requirements

---

### 2.1 Tenancy, Company and Organizational Structure

| ID | Requirement | Priority |
|---|---|---|
| TENANT-01 | The system supports multiple tenants. Each tenant is fully isolated. | MVP |
| TENANT-02 | A tenant represents one registered company / business entity. | MVP |
| TENANT-03 | A tenant can have multiple branches (locations). | MVP |
| TENANT-04 | Each branch can have one or more warehouses. | MVP |
| TENANT-05 | Users are scoped to a tenant and may be further restricted to specific branches. | MVP |
| TENANT-06 | Tenant identity is derived exclusively from authenticated claims on the server. The client never supplies an authoritative tenant ID. | MVP |
| TENANT-07 | Platform administration is a separate concern from tenant administration. | MVP |

**OPEN DECISIONS:** See DECISIONS.md — TENANCY section.

---

### 2.2 Authentication and Authorization

| ID | Requirement | Priority |
|---|---|---|
| AUTH-01 | Users authenticate with username/email and password. | MVP |
| AUTH-02 | JWT (or equivalent server-issued token) is used for API authentication. | MVP |
| AUTH-03 | Passwords are stored using a strong hashing algorithm (bcrypt / Argon2 or ASP.NET Identity default). | MVP |
| AUTH-04 | Accounts can be locked after repeated failed login attempts. | MVP |
| AUTH-05 | Authorization is permission-based, not role-name-based in business logic. | MVP |
| AUTH-06 | Roles are tenant-scoped collections of permissions. | MVP |
| AUTH-07 | Users can be assigned one or more roles. | MVP |
| AUTH-08 | Inactive/suspended users cannot authenticate. | MVP |
| AUTH-09 | All security-sensitive actions (login, logout, role change, permission change) are audited. | MVP |
| AUTH-10 | Token refresh mechanism is implemented. | MVP |
| AUTH-11 | Two-factor authentication (2FA) is out of MVP scope but the design must not preclude it. | Post-MVP |

---

### 2.3 Master Data — Products

| ID | Requirement | Priority |
|---|---|---|
| PROD-01 | Products are tenant-scoped. | MVP |
| PROD-02 | Each product has: code, name, description, category, primary unit of measure, secondary unit (optional), product type (raw material / finished / trading), status (active/inactive). | MVP |
| PROD-03 | Products support attributes relevant to plastic trading: material grade, colour/type, brand/manufacturer, HSN code (for GST), specification/size. | MVP |
| PROD-04 | Units of measure are configurable per tenant (e.g., KG, MT, PCS, BAG, BOX). | MVP |
| PROD-05 | Product categories are tenant-configurable with a tree structure (max 3 levels). | MVP |
| PROD-06 | Duplicate product codes within a tenant are prevented. | MVP |
| PROD-07 | Product deactivation is soft-delete. Existing transactions retain the historical product reference. | MVP |
| PROD-08 | Product price lists are not in MVP core — pricing is entered at the transaction line level. | MVP |
| PROD-09 | Barcode / QR code field exists on product for future scanning support. | MVP |

**OPEN DECISIONS:** See DECISIONS.md — PRODUCT section (grade tracking, weight vs piece count, secondary units).

---

### 2.4 Master Data — Customers and Suppliers (Parties)

| ID | Requirement | Priority |
|---|---|---|
| PARTY-01 | Customers and suppliers are tenant-scoped. | MVP |
| PARTY-02 | A party can be both a customer and a supplier (common in trading). | MVP |
| PARTY-03 | Required fields: code, name, type (customer/supplier/both), status. | MVP |
| PARTY-04 | Contact fields: phone, email, address (line1, line2, city, state, pincode, country). | MVP |
| PARTY-05 | Tax fields: GSTIN, PAN. | MVP |
| PARTY-06 | Financial fields: credit limit, payment terms (days), default payment method. | MVP |
| PARTY-07 | Multiple contact persons per party. | MVP |
| PARTY-08 | Multiple addresses per party (billing, shipping). | MVP |
| PARTY-09 | Duplicate GSTIN within a tenant must be flagged/warned. | MVP |
| PARTY-10 | Soft delete / deactivation. | MVP |

---

### 2.5 Purchase-to-Pay

| ID | Requirement | Priority |
|---|---|---|
| PUR-01 | Purchase Order (PO) is optional. A GRN can be created without a PO for spot purchases. | MVP |
| PUR-02 | PO states: Draft, Confirmed, Partially Received, Fully Received, Cancelled. | MVP |
| PUR-03 | Goods Receipt Note (GRN) records the physical receipt of goods. | MVP |
| PUR-04 | GRN line quantities may differ from PO line quantities (over/under receipt — see DECISIONS.md). | MVP |
| PUR-05 | GRN posting creates immutable inventory IN movements in the stock ledger. | MVP |
| PUR-06 | Purchase Invoice is created against one or more GRNs. | MVP |
| PUR-07 | Purchase Invoice states: Draft, Posted, Partially Paid, Fully Paid, Cancelled. | MVP |
| PUR-08 | Posting a Purchase Invoice creates a Supplier Payable. | MVP |
| PUR-09 | Supplier Payment settles one or more supplier payables. | MVP |
| PUR-10 | Posted Purchase Invoices and GRNs cannot be silently edited. Cancellation or adjustment flows only. | MVP |
| PUR-11 | Invoice number uniqueness is enforced per supplier per tenant (to prevent duplicate entry). | MVP |
| PUR-12 | Tax (GST) components are captured per line. Server calculates totals. | MVP |
| PUR-13 | Supplier returns / purchase credit notes are in MVP scope. | MVP |

---

### 2.6 Inventory / Stock Ledger

| ID | Requirement | Priority |
|---|---|---|
| INV-01 | Stock quantity is derived exclusively from the stock movement ledger. No mutable StockQty field is used as the source of truth. | MVP |
| INV-02 | Each movement record: tenant, warehouse, product, unit, movement type, quantity (signed or typed), reference document, date, user, reason, timestamp. | MVP |
| INV-03 | Movement types: PurchaseReceipt, SalesIssue, WarehouseTransferIn, WarehouseTransferOut, StockAdjustmentIn, StockAdjustmentOut, OpeningBalance, ReturnIn, ReturnOut. | MVP |
| INV-04 | Movement records are immutable once created. Errors corrected via reversal movements. | MVP |
| INV-05 | Warehouse transfer creates a paired OUT (source) and IN (destination) movement. | MVP |
| INV-06 | Stock adjustments require a reason code and an authorized approver (permission-based). | MVP |
| INV-07 | Negative stock: configurable per tenant (allow / warn / block) — see DECISIONS.md. | MVP |
| INV-08 | Stock position (current balance) is calculated from movements; can be calculated for any date. | MVP |
| INV-09 | Stock movement report is filterable by product, warehouse, date range, movement type. | MVP |
| INV-10 | Opening balance entry is supported for go-live data migration. | MVP |

---

### 2.7 Order-to-Cash / Sales

| ID | Requirement | Priority |
|---|---|---|
| SALE-01 | Quotation is optional in MVP. | MVP |
| SALE-02 | Sales Order states: Draft, Confirmed, Partially Delivered, Fully Delivered, Cancelled. | MVP |
| SALE-03 | Delivery / Issue note triggers inventory OUT movements. | MVP |
| SALE-04 | Sales Invoice is generated against one or more delivery notes. | MVP |
| SALE-05 | Sales Invoice states: Draft, Posted, Partially Paid, Fully Paid, Cancelled. | MVP |
| SALE-06 | Posting a Sales Invoice creates a Customer Receivable. | MVP |
| SALE-07 | Customer credit limit check at time of order/invoice (configurable — warn or block). | MVP |
| SALE-08 | Pricing is entered at line level. Discounts are line-level percentage or flat amount. | MVP |
| SALE-09 | Tax (GST) components are calculated server-side per line. | MVP |
| SALE-10 | Sales returns / credit notes are in MVP scope. | MVP |
| SALE-11 | Posted Sales Invoices cannot be silently edited. Cancellation or credit note flows only. | MVP |
| SALE-12 | Invoice numbering is sequential per tenant, configurable prefix/suffix. | MVP |

---

### 2.8 Customer Receipts and Supplier Payments

| ID | Requirement | Priority |
|---|---|---|
| PAY-01 | Customer receipts can be allocated to one or more outstanding invoices. | MVP |
| PAY-02 | Supplier payments can be allocated to one or more outstanding invoices. | MVP |
| PAY-03 | Partial allocation is supported. | MVP |
| PAY-04 | Overpayment handling: advance/credit balance — see DECISIONS.md. | MVP |
| PAY-05 | Payment methods: Cash, Bank Transfer, Cheque, UPI, Other (configurable). | MVP |
| PAY-06 | Payment reference (cheque number, UTR, etc.) is captured. | MVP |
| PAY-07 | Payment reversal is supported with audit. | MVP |
| PAY-08 | Outstanding receivable and payable balances are server-calculated (not a mutable field). | MVP |

---

### 2.9 Expenses

| ID | Requirement | Priority |
|---|---|---|
| EXP-01 | Expense categories are tenant-configurable. | MVP |
| EXP-02 | Required fields: date, amount, category, payment method, description. | MVP |
| EXP-03 | Optional fields: vendor/payee, reference, attachment. | MVP |
| EXP-04 | Expense approval workflow is optional in MVP (configurable). | Post-MVP |
| EXP-05 | Expenses are audited. | MVP |
| EXP-06 | Expense report filterable by date, category, payment method. | MVP |

---

### 2.10 Finance Foundation

| ID | Requirement | Priority |
|---|---|---|
| FIN-01 | Chart of accounts is supported (basic — asset, liability, income, expense, equity). | MVP |
| FIN-02 | Journal entries are created for posted documents (purchase invoice, sales invoice, payment, receipt). | MVP |
| FIN-03 | Every posted journal must be balanced (debits = credits). | MVP |
| FIN-04 | Posted journals cannot be edited — reversal only. | MVP |
| FIN-05 | Full double-entry accounting (trial balance, P&L, balance sheet) is post-MVP but the foundation must support it. | Post-MVP |

---

### 2.11 Tax / GST

| ID | Requirement | Priority |
|---|---|---|
| TAX-01 | Tax configuration is tenant-level and versioned/effective-dated. | MVP |
| TAX-02 | GST components (CGST, SGST, IGST, CESS where applicable) are supported. | MVP |
| TAX-03 | HSN code per product for GST classification. | MVP |
| TAX-04 | Tax is calculated server-side; client only displays results. | MVP |
| TAX-05 | Place-of-supply logic must be verified by a tax professional before production. | MVP |
| TAX-06 | GST returns / GSTR filing integration is out of MVP scope. | Post-MVP |

---

### 2.12 Reports and Dashboard

| ID | Requirement | Priority |
|---|---|---|
| RPT-01 | Stock position report (by product, warehouse, date). | MVP |
| RPT-02 | Stock movement report. | MVP |
| RPT-03 | Sales summary report (by date, customer, product). | MVP |
| RPT-04 | Purchase summary report (by date, supplier, product). | MVP |
| RPT-05 | Customer outstanding (receivables aging). | MVP |
| RPT-06 | Supplier outstanding (payables aging). | MVP |
| RPT-07 | Expense summary. | MVP |
| RPT-08 | Cash/bank payment summary. | MVP |
| RPT-09 | Owner dashboard with key metrics (sales, purchases, receivables, payables, stock, expenses). | MVP |
| RPT-10 | All reports respect tenant, branch, and warehouse permissions. | MVP |
| RPT-11 | All report values link to source transactions. | MVP |
| RPT-12 | GST/tax summary reports. | MVP |

---

### 2.13 Audit

| ID | Requirement | Priority |
|---|---|---|
| AUD-01 | All critical mutations (create/update/delete/state-change) generate an audit event. | MVP |
| AUD-02 | Audit record captures: tenant, actor, timestamp, action, entity type, entity ID, source (web/mobile/system). | MVP |
| AUD-03 | Audit records are immutable. | MVP |
| AUD-04 | Authorized users can search audit logs. | MVP |
| AUD-05 | Sensitive data (passwords, tokens) is never logged. | MVP |

---

### 2.14 Documents and Notifications

| ID | Requirement | Priority |
|---|---|---|
| DOC-01 | Invoice PDF generation (GST-compliant fields, pending CA verification). | MVP |
| DOC-02 | Document attachments (upload/download) with authorization. | MVP |
| DOC-03 | Documents are never exposed via predictable public URLs. | MVP |
| NOTIF-01 | In-app notifications. | MVP |
| NOTIF-02 | Email notifications (transactional). | MVP |
| NOTIF-03 | SMS/WhatsApp notifications. | Post-MVP |

---

## 3. Non-Functional Requirements

| ID | Requirement | Target |
|---|---|---|
| NFR-01 | API response P95 < 500ms under normal load. | MVP |
| NFR-02 | Report queries < 3 seconds on 2 years of realistic data. | MVP |
| NFR-03 | System supports at least 50 concurrent users per tenant. | MVP |
| NFR-04 | All API endpoints are authenticated unless explicitly public. | MVP |
| NFR-05 | HTTPS is enforced everywhere. | MVP |
| NFR-06 | Database backups are automated and tested. | MVP |
| NFR-07 | Application logs are structured and queryable. | MVP |
| NFR-08 | Health check endpoints exist for infrastructure monitoring. | MVP |
| NFR-09 | Schema changes must be versioned via EF Core migrations. | MVP |
| NFR-10 | Build and tests run in CI on every push. | MVP |

---

## 4. Constraints

- Technology stack is fixed: ASP.NET Core / .NET 10, SQL Server, EF Core, Angular, .NET MAUI.
- Architecture is fixed: Clean Architecture + Modular Monolith.
- No microservices without a measured, justified requirement.
- Indian GST rules — verified by a qualified CA before production use.
- No arbitrary code execution in tenant-configurable workflows.

---

## 5. Open Items Requiring Owner Input

See `docs/DECISIONS.md` for the full decision table.

Critical decisions needed before Phase 2 (Database):
1. Negative stock policy (allow/warn/block).
2. Weight vs piece count tracking — are products sold by weight (KG) or pieces?
3. Over/under receipt tolerance on GRN.
4. Overpayment handling (advance/credit balance).
5. Financial year (April–March or calendar year?).
6. Invoice numbering format per document type.
7. Company GSTIN and GST registration details.
8. Chart of accounts starting template.

---

*Document owner: Business Owner / Product Owner*
*Next review: After Phase 0B decisions are answered*
