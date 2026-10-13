# Decisions Log — Business Management SaaS Platform

**Version:** 0.2 (Revised — Multi-Business-Type Platform)
**Date:** 2026-10-12
**Status:** Open decisions must be answered before the relevant phase begins

---

> This document records every architectural, business, and technical decision.
> Open decisions are questions requiring the business owner or a qualified professional to answer.
> Closed decisions record what was chosen and why.
> Do not invent business rules — record ambiguity here and ask.

---

## Decision Table Format

| Field | Description |
|---|---|
| ID | Unique identifier |
| Question | The specific decision to be made |
| Why it matters | Impact if wrong decision is made |
| Options | Possible choices |
| Recommended Default | Only when a safe technical default exists |
| Owner input required | What specific information is needed |
| Affects | Database / API / UI / Tax / Legal |
| Status | OPEN / DECIDED / PENDING-VERIFY |
| Decision | What was decided (if closed) |
| Date | When decided |

---

## Section 1 — TENANCY

### DEC-TEN-01: Multi-branch user access model
- **Question:** Can a single user be granted access to multiple branches simultaneously, or is each user strictly tied to one branch?
- **Why it matters:** Determines the user-branch relationship (one-to-many vs one-to-one). Affects query filters, UI navigation, and token claims.
- **Options:** (A) User belongs to exactly one branch. (B) User can be granted access to multiple branches and selects an active branch at login. (C) User belongs to a tenant and has per-branch permissions.
- **Recommended Default:** Option C — most flexible, matches common ERP patterns.
- **Owner input required:** How do managers currently work across branches?
- **Affects:** Database schema, auth token, API filter, UI
- **Status:** OPEN

### DEC-TEN-02: Warehouse ownership model
- **Question:** Can a warehouse belong directly to a tenant (no branch) or must every warehouse belong to a branch?
- **Options:** (A) Warehouse always belongs to a branch. (B) Warehouse can be tenant-level (no branch).
- **Recommended Default:** Option A — cleaner organizational hierarchy.
- **Owner input required:** Does the business have any central/common warehouses not tied to a specific branch?
- **Affects:** Database schema
- **Status:** OPEN

---

## Section 2 — PRODUCT

### DEC-PROD-01: Weight vs piece count tracking
- **Question:** Are plastic products primarily sold/tracked by weight (KG/MT) or by piece count (PCS/BAGS/BOXES)?
- **Why it matters:** If products are sold by weight, unit of measure is KG or MT and quantities are decimals. If by piece, unit is PCS and quantities may be integers. Some products may be both (e.g., sold by box but stock tracked by KG).
- **Options:** (A) KG/MT only. (B) PCS/BAGS/BOXES only. (C) Dual unit — primary stock unit (KG) + billing unit (MT or BAG) with conversion rate.
- **Owner input required:** How does the business currently invoice customers — by weight or piece? Is there a conversion? Example: 1 bag = 25 KG?
- **Affects:** Database schema (decimal precision on quantity), UI, invoice
- **Status:** OPEN

### DEC-PROD-02: Product grade / type as required attribute
- **Question:** Is product grade (e.g., Virgin, Recycled, Regranulated) mandatory on every product, or optional?
- **Options:** (A) Mandatory for all products. (B) Optional attribute. (C) Mandatory for raw material type, optional for finished goods.
- **Owner input required:** Do you create different product records per grade, or is grade a variant/attribute of one product record?
- **Affects:** Database schema, product form UI
- **Status:** OPEN

### DEC-PROD-03: Negative stock policy
- **Question:** If a sale or transfer would take stock below zero, what should happen?
- **Options:** (A) Block the transaction — cannot proceed without sufficient stock. (B) Warn the user but allow. (C) Allow silently.
- **Recommended Default:** Option B — warn but allow, as trading companies sometimes pre-sell.
- **Owner input required:** Does the business ever dispatch goods before recording the purchase receipt?
- **Affects:** Inventory module logic, UI
- **Status:** OPEN

---

## Section 3 — PURCHASE

### DEC-PUR-01: Purchase Order mandatory?
- **Question:** Is raising a Purchase Order always required before receiving goods, or can goods be received without a PO?
- **Options:** (A) PO always required. (B) PO optional — direct GRN allowed. (C) Configurable per branch.
- **Decision:** Option B — PO optional. Direct GRNs allowed for spot/cash purchases; PO reference is optional on GRN.
- **Status:** DECIDED
- **Date:** 2026-10-13

### DEC-PUR-02: Over-receipt tolerance
- **Question:** If a supplier delivers more than the PO quantity, can the GRN record the actual quantity received?
- **Options:** (A) Block over-receipt — must match PO exactly. (B) Allow actual quantity received to be recorded. (C) Allow up to X% over-receipt.
- **Decision:** Option B — GRN records actual received quantity (weight KG and bags count), PO line item receipt progress is updated accordingly.
- **Status:** DECIDED
- **Date:** 2026-10-13

### DEC-PUR-03: Can a purchase invoice exist without a GRN?
- **Question:** Some businesses directly enter supplier invoices without recording a GRN (especially for service suppliers or direct bills). Is this needed?
- **Options:** (A) Invoice always requires a GRN. (B) Invoice can be created without a GRN. (C) Both — GRN is optional on Purchase Bill.
- **Decision:** Option C — GRN reference is optional on PurchaseBill, allowing both GRN-matched inventory bills and direct expense/service bills.
- **Status:** DECIDED
- **Date:** 2026-10-13

### DEC-PUR-04: Duplicate Supplier Invoice Number Protection
- **Question:** How do we prevent entering the same vendor tax invoice multiple times?
- **Decision:** Enforce unique index on `(TenantId, SupplierId, SupplierInvoiceNumber)` filtered by `IsDeleted = 0` in database and validated in service layer.
- **Status:** DECIDED
- **Date:** 2026-10-13

### DEC-PUR-05: Immutability of Posted Purchase Documents
- **Question:** Can users edit a Goods Receipt or Purchase Bill after it is posted?
- **Decision:** Never. Once a GRN is posted, stock is committed to the inventory ledger. Once a Bill is posted, payables and tax credits are committed. Cancellations of posted documents are blocked; reversals or debit notes must be issued.
- **Status:** DECIDED
- **Date:** 2026-10-13

---

## Section 4 — SALES

### DEC-SALE-01: Is Sales Order mandatory before invoice?
- **Question:** Must a Sales Order always be created before a Sales Invoice, or can invoices be raised directly?
- **Options:** (A) Order always required. (B) Direct invoice allowed. (C) Configurable per customer or transaction type.
- **Owner input required:** Does the business create formal orders or mostly raise invoices directly?
- **Affects:** Sales workflow
- **Status:** OPEN

### DEC-SALE-02: Price list / rate card
- **Question:** Are there standard price lists per customer, or is every price entered manually at invoice time?
- **Options:** (A) No price list — manual entry always. (B) Optional price list as a starting point, editable. (C) Mandatory price list.
- **Owner input required:** Does the business have fixed customer rates or does pricing vary every time?
- **Affects:** Product pricing design (Phase 4)
- **Status:** OPEN

### DEC-SALE-03: Credit limit enforcement
- **Question:** When a customer's credit limit is exceeded, should the system block the transaction or only warn?
- **Options:** (A) Block — transaction cannot proceed without manager override. (B) Warn — user can proceed with a warning. (C) No credit limit enforcement.
- **Owner input required:** Current practice when customers exceed credit?
- **Affects:** Sales Order / Invoice business logic
- **Status:** OPEN

### DEC-SALE-04: Invoice numbering format
- **Question:** What format should invoice numbers follow?
- **Options:** (A) Sequential integer (1, 2, 3...). (B) Year-series prefix (INV-2025-001). (C) Configurable prefix + sequential (e.g., ABC/2025-26/001).
- **Owner input required:** Current invoice numbering used by the business. Must be GST-compliant.
- **Affects:** Invoice entity, numbering service, GST compliance
- **Status:** OPEN

---

## Section 5 — PAYMENT

### DEC-PAY-01: Overpayment / advance handling
- **Question:** If a customer pays more than the outstanding invoice amount, what happens to the excess?
- **Options:** (A) Create a credit balance against the customer (advance/credit note). (B) Block overpayment — must match invoice amount. (C) Allow and store as unallocated advance.
- **Owner input required:** Does the business accept advances from customers?
- **Affects:** Payment allocation logic, party balance reporting
- **Status:** OPEN

### DEC-PAY-02: Post-dated cheque handling
- **Question:** Does the business accept or issue post-dated cheques? If so, how should they be recorded?
- **Options:** (A) Record on entry date, note PDC separately. (B) Record on cheque date (future date). (C) Not required.
- **Owner input required:** Is PDC common with suppliers/customers?
- **Affects:** Payment date validation
- **Status:** OPEN

---

## Section 6 — TAX / GST

### DEC-TAX-01: GST registration details
- **Question:** What is the company GSTIN and registered state? Required to correctly determine CGST/SGST vs IGST on all invoices.
- **Owner input required:** Company GSTIN, registered state, business type (regular taxable / composition scheme — verify with CA).
- **Affects:** Every invoice, tax calculation, GST reports
- **Status:** OPEN — [TAX-VERIFY required]

### DEC-TAX-02: GST on plastic products — applicable rates
- **Question:** What GST rate applies to the specific plastic products traded? (Varies by HSN code — 5%, 12%, 18%, 28%).
- **Owner input required:** Product list with HSN codes. CA to verify applicable rates.
- **Affects:** Tax configuration, invoice calculation
- **Status:** OPEN — [TAX-VERIFY required]

### DEC-TAX-03: Input Tax Credit (ITC) tracking
- **Question:** Should the system track ITC eligibility on purchase invoices?
- **Options:** (A) Flag ITC eligible / not eligible on each purchase line. (B) No ITC tracking in MVP. (C) Full ITC reconciliation.
- **Owner input required:** Is ITC claimed? Which purchases are ITC-eligible?
- **Affects:** Purchase Invoice entity, tax reports
- **Status:** OPEN — [TAX-VERIFY required]

### DEC-TAX-04: E-invoicing (IRN/QR code) requirement
- **Question:** Is e-invoicing (GST e-invoice portal / IRN generation) mandatory for this business (turnover threshold)?
- **Options:** (A) Required — integrate with IRP. (B) Not yet required by turnover threshold. (C) Verify with CA.
- **Owner input required:** Annual turnover of the business. CA to advise on e-invoicing applicability.
- **Affects:** Invoice generation, GST compliance
- **Status:** OPEN — [TAX-VERIFY required]

---

## Section 7 — FINANCIAL YEAR AND PERIODS

### DEC-FIN-01: Financial year
- **Question:** What financial year does the business follow?
- **Options:** (A) April–March (standard India). (B) January–December. (C) Other.
- **Owner input required:** Financial year used for accounting and GST filing.
- **Affects:** Period-based reports, closing entries
- **Status:** OPEN

### DEC-FIN-02: Period close / lock
- **Question:** Should the system allow posting into past periods, or should past periods be locked?
- **Options:** (A) No period locking — post anywhere. (B) Period lock by date — posting before lock date blocked. (C) Period lock with override permission.
- **Owner input required:** Current accounting practice for past-period corrections.
- **Affects:** Journal posting, financial controls
- **Status:** OPEN

---

## Section 8 — ARCHITECTURE

### DEC-ARCH-01: Authentication strategy
- **Question:** Should the system use ASP.NET Core Identity (built-in) or a separate Identity Provider (Azure AD B2C, Keycloak, Auth0)?
- **Options:** (A) ASP.NET Core Identity (built-in, self-hosted). (B) External IdP (Azure AD B2C, Keycloak). (C) Hybrid.
- **Recommended Default:** Option A for MVP — simpler, no external dependency, can migrate later.
- **Affects:** Auth architecture, infrastructure cost, MFA support
- **Status:** OPEN

### DEC-ARCH-02: File/document storage
- **Question:** Where should uploaded documents (attachments, invoice PDFs) be stored?
- **Options:** (A) Local disk (development/MVP). (B) Azure Blob Storage. (C) AWS S3. (D) Abstracted — provider chosen at deployment.
- **Recommended Default:** Option D — abstract the interface, implement local for MVP, cloud for production.
- **Affects:** Infrastructure, deployment
- **Status:** OPEN

### DEC-ARCH-03: Cloud provider
- **Question:** Which cloud provider for production deployment?
- **Options:** (A) Azure. (B) AWS. (C) GCP. (D) On-premise. (E) Decide later.
- **Recommended Default:** Option E — abstract infrastructure, decide at deployment phase.
- **Affects:** Phase 19
- **Status:** OPEN

---

## Section 9 — CLOSED DECISIONS

| ID | Decision | Rationale | Date |
|---|---|---|---|
| DEC-CLOSED-01 | Architecture: Clean Architecture + Modular Monolith | Balances maintainability with delivery speed; avoids premature microservices complexity | 2026-10-12 |
| DEC-CLOSED-02 | Stock source of truth: immutable ledger | Financial correctness, auditability, no inventory drift | 2026-10-12 |
| DEC-CLOSED-03 | Tenant isolation: server-enforced, never client-supplied | Security first principle | 2026-10-12 |
| DEC-CLOSED-04 | Posted documents: no silent edits, reversal/cancellation only | Financial integrity | 2026-10-12 |
| DEC-CLOSED-05 | Authorization: permission-based, not role-name-based in business code | Flexibility, avoids role explosion | 2026-10-12 |
| DEC-CLOSED-06 | No arbitrary code execution in tenant workflows | Security invariant | 2026-10-12 |
| DEC-CLOSED-07 | All financial calculations server-side | Integrity, auditability, multi-client correctness | 2026-10-12 |
| DEC-CLOSED-08 | Platform supports ALL business types (not plastic trading only) | Owner confirmed: Plastic/Raw Material Trading, Wholesale/Distribution, Retail/POS, Manufacturing, Services, Restaurant/F&B, Real Estate, Logistics, Agriculture, Import/Export | 2026-10-12 |
| DEC-CLOSED-09 | Business type configuration: tenant selects at signup; UI/workflows adapt automatically | Owner confirmed | 2026-10-12 |
| DEC-CLOSED-10 | Universal modules include: Purchase-to-Pay, Inventory, Sales, POS, Manufacturing, Service/Project, Payroll, Assets, GST/Tax India, Multi-currency, VAT/International | Owner confirmed | 2026-10-12 |
| DEC-CLOSED-11 | Trading module: Products tracked by weight (KG/MT); decimal quantities | Owner confirmed | 2026-10-12 |
| DEC-CLOSED-12 | Negative stock policy: Warn but allow (default) | Owner confirmed | 2026-10-12 |
| DEC-CLOSED-13 | Financial year: January to December (calendar year) | Owner confirmed | 2026-10-12 |
| DEC-CLOSED-14 | Multi-currency: required from database schema day 1 | Architectural necessity for international SaaS | 2026-10-12 |
| DEC-CLOSED-15 | Payroll is Wave 5 (not MVP) — requires statutory expert verification | Legal/compliance risk; statutory rules vary by country | 2026-10-12 |
| DEC-INV-01 | Authoritative Stock Ledger & Configurable Negative Stock Policy | Balances derived exclusively from immutable StockMovement aggregation (no mutable Product.StockQty). Enforces Product.AllowNegativeStock check before transfers/issues. | 2026-10-13 |
| DEC-INV-02 | Atomic Inter-Warehouse Transfer Pairs | Warehouse transfers atomically record TransferOut at origin and TransferIn at target in a single transaction, preventing stock loss or drift. | 2026-10-13 |

---

*Document owner: Engineering Team*
*Open decisions must be resolved before starting the affected phase*
*Tax decisions require CA/tax professional sign-off before production*
