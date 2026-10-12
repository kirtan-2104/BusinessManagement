# Business Rules — Business Management SaaS (Plastic Trading MVP)

**Version:** 0.1 (Phase 0 — Discovery)
**Date:** 2026-10-12
**Status:** Draft — assumptions marked; rules requiring owner confirmation flagged [CONFIRM]

---

> IMPORTANT: Rules marked [CONFIRM] are assumptions. They must be confirmed by the business owner
> before implementation. Rules marked [TAX-VERIFY] must be verified by a qualified CA/tax professional
> before going to production.

---

## 1. Tenancy Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-TEN-01 | Every data record belongs to exactly one tenant. | FIXED |
| BR-TEN-02 | Tenant identity is established from the authenticated JWT claims only; never from a client-supplied header or body field. | FIXED |
| BR-TEN-03 | A user may belong to only one tenant. | [CONFIRM] — is inter-tenant access needed? |
| BR-TEN-04 | Branch access is restricted per user. A user assigned to Branch A cannot access Branch B data unless explicitly granted cross-branch or tenant-level access. | [CONFIRM] |
| BR-TEN-05 | Warehouse access follows branch access. | [CONFIRM] |

---

## 2. Product / Inventory Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-PROD-01 | Product code is unique per tenant. | FIXED |
| BR-PROD-02 | A product has exactly one primary unit of measure. A secondary conversion unit is optional (e.g., MT for billing, KG for ledger). | [CONFIRM] — confirm whether dual-unit is required |
| BR-PROD-03 | Unit conversion rate (if secondary unit is used) must be exact and stored as a decimal. | [CONFIRM] |
| BR-PROD-04 | Product grade/type is a required attribute for plastic trading products. | [CONFIRM] — confirm if grade is mandatory or optional |
| BR-PROD-05 | HSN code is required on all products that appear on GST invoices. | [TAX-VERIFY] |
| BR-PROD-06 | A deactivated product can appear on historical transactions but cannot be selected on new transactions. | FIXED |
| BR-PROD-07 | Stock quantity is always computed from the stock ledger, never stored as a mutable field. | FIXED |
| BR-PROD-08 | Negative stock is configurable per tenant. Default: warn but allow. | [CONFIRM] |

---

## 3. Purchase Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-PUR-01 | A Purchase Order is optional. A GRN can be created directly from a supplier without a PO. | [CONFIRM] |
| BR-PUR-02 | A GRN must reference a warehouse. Stock is received into the specified warehouse. | FIXED |
| BR-PUR-03 | A GRN can be fully or partially received against a PO. Over-receipt requires explicit approval or is blocked — configurable. | [CONFIRM] |
| BR-PUR-04 | Posting a GRN creates immutable stock IN movement records in the stock ledger. | FIXED |
| BR-PUR-05 | A Purchase Invoice must reference at least one GRN line. | [CONFIRM] — can invoices be without GRN? |
| BR-PUR-06 | Supplier invoice number uniqueness is enforced per supplier per tenant to prevent duplicate invoice entry. The same invoice number from two different suppliers is allowed. | FIXED |
| BR-PUR-07 | Posting a Purchase Invoice creates a payable liability. | FIXED |
| BR-PUR-08 | A posted Purchase Invoice cannot be edited. Only cancellation (if unpaid) or credit note (if partially/fully paid) is allowed. | FIXED |
| BR-PUR-09 | Cancellation of a Purchase Invoice reverses the payable and the related stock movements if the goods have not been consumed. | [CONFIRM] — confirm stock reversal policy |
| BR-PUR-10 | A GRN that has an associated posted invoice cannot be cancelled without first cancelling the invoice. | FIXED |
| BR-PUR-11 | Over-receipt tolerance on GRN: default 0% (exact match required). Configurable per tenant. | [CONFIRM] |

---

## 4. Sales Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-SALE-01 | A Sales Order is required before a Delivery Note in the standard flow. Direct invoice is configurable. | [CONFIRM] |
| BR-SALE-02 | A Delivery Note triggers stock OUT movements. | FIXED |
| BR-SALE-03 | Delivery is only possible if sufficient stock exists in the specified warehouse (subject to negative-stock policy). | FIXED |
| BR-SALE-04 | Customer credit limit is checked at the time of Sales Order confirmation and Sales Invoice posting. | [CONFIRM] — check at which point exactly? |
| BR-SALE-05 | Credit limit breach: configurable — warn or block. Default: warn. | [CONFIRM] |
| BR-SALE-06 | Pricing is entered at the invoice line level. No automatic price list in MVP. | [CONFIRM] — confirm no price list needed |
| BR-SALE-07 | Line discount is entered as a percentage. Flat amount discount is also supported. | [CONFIRM] |
| BR-SALE-08 | A posted Sales Invoice cannot be edited. Use cancellation or credit note. | FIXED |
| BR-SALE-09 | Invoice number is sequential within a tenant per document series. | [CONFIRM] — confirm series format |
| BR-SALE-10 | Sales returns create a stock IN movement and a customer credit note (receivable adjustment). | FIXED |

---

## 5. Inventory Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-INV-01 | Stock is tracked per product, per warehouse. | FIXED |
| BR-INV-02 | Stock movements are immutable once created. | FIXED |
| BR-INV-03 | A warehouse transfer requires paired OUT (source) and IN (destination) movements to be created atomically. | FIXED |
| BR-INV-04 | Stock adjustments require: reason, authorization (permission), and warehouse. | FIXED |
| BR-INV-05 | Opening balance entries are treated as a special movement type and require explicit permission. | FIXED |
| BR-INV-06 | Stock position at any date is calculated by summing all movements up to that date. | FIXED |
| BR-INV-07 | Negative stock behavior: configurable per tenant (Allow / Warn / Block). Must be confirmed. | [CONFIRM] |

---

## 6. Payment Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-PAY-01 | A payment receipt must be allocated to one or more outstanding invoices. Unallocated receipts are treated as advance/credit. | [CONFIRM] |
| BR-PAY-02 | Partial payment allocation is supported. The remaining invoice balance remains outstanding. | FIXED |
| BR-PAY-03 | Overpayment handling: excess creates a credit balance against the party, usable against future invoices. | [CONFIRM] |
| BR-PAY-04 | Outstanding balance (receivable/payable) is computed from invoices and allocations — not a mutable field. | FIXED |
| BR-PAY-05 | A payment can be reversed (with reason). Reversal cancels all allocations and reinstates the invoice balances. | FIXED |
| BR-PAY-06 | Payment date cannot be in a future period (configurable — allow or block). | [CONFIRM] |
| BR-PAY-07 | Cheque payments record: cheque number, bank, date. | [CONFIRM] — are cheque clearance dates needed? |

---

## 7. Tax / GST Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-TAX-01 | GST is applicable on all taxable supplies unless specifically exempt. | [TAX-VERIFY] |
| BR-TAX-02 | Intra-state supplies attract CGST + SGST. Inter-state supplies attract IGST. | [TAX-VERIFY] |
| BR-TAX-03 | Place of supply determines the GST component type. | [TAX-VERIFY] |
| BR-TAX-04 | GSTIN of the customer/supplier is captured on invoices. | [TAX-VERIFY] |
| BR-TAX-05 | HSN summary is required on GST invoices (threshold rules apply). | [TAX-VERIFY] |
| BR-TAX-06 | Reverse charge mechanism (RCM) — scope to be confirmed. | [TAX-VERIFY] |
| BR-TAX-07 | Tax rates are configurable and effective-dated. | FIXED (design) |
| BR-TAX-08 | All GST computations happen server-side. | FIXED |
| BR-TAX-09 | Rounding of GST amounts follows Indian rounding rules (to be confirmed with CA). | [TAX-VERIFY] |

---

## 8. Audit Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-AUD-01 | Every document state transition must generate an audit event. | FIXED |
| BR-AUD-02 | User creation, deactivation, role changes, and password resets are audited. | FIXED |
| BR-AUD-03 | Audit records are never deleted or modified. | FIXED |
| BR-AUD-04 | Audit logs include: tenant, branch (if applicable), actor ID, actor name, action, entity, entity ID, before/after summary (where safe), timestamp, source. | FIXED |
| BR-AUD-05 | Sensitive data (passwords, tokens, full payment card data) is never included in audit logs. | FIXED |

---

## 9. Document / Invoice Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-DOC-01 | Invoice PDF includes all GST-mandatory fields (verified with CA before production use). | [TAX-VERIFY] |
| BR-DOC-02 | Invoice numbering is sequential and cannot have gaps (where legal requirements exist — verify with CA). | [TAX-VERIFY] |
| BR-DOC-03 | Attachments are stored securely and accessed only by authorized users. | FIXED |
| BR-DOC-04 | Attachments are never served from a predictable public URL. | FIXED |

---

## 10. Financial Integrity Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-FIN-01 | Every posted financial document generates a balanced journal entry. | FIXED |
| BR-FIN-02 | Posted journals cannot be edited. Reversal creates a new offsetting journal. | FIXED |
| BR-FIN-03 | Posting into a closed financial period is blocked (period-close policy to be defined). | [CONFIRM] |
| BR-FIN-04 | Receivable / payable control account balances must reconcile to the sum of open invoice balances. | FIXED |

---

## 11. Security Rules

| Rule ID | Rule | Status |
|---|---|---|
| BR-SEC-01 | Authorization is checked on the server for every API request. | FIXED |
| BR-SEC-02 | UI permission hiding does not replace server-side authorization. | FIXED |
| BR-SEC-03 | No credentials or secrets are stored in source code. | FIXED |
| BR-SEC-04 | Cross-tenant data access is technically impossible — enforced at query level. | FIXED |
| BR-SEC-05 | Errors returned to the client do not expose internal implementation details. | FIXED |

---

*Document owner: Engineering Team + Business Owner (for [CONFIRM] items)*
*Tax rules: Requires qualified CA verification before production*
