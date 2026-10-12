# Roadmap — Business Management SaaS

**Version:** 0.1 (Phase 0 — Discovery)
**Date:** 2026-10-12
**Status:** Draft

---

## Release Strategy

The roadmap follows the **phase-gated** approach defined in the Antigravity Master Implementation Playbook.
Each phase is a deployable increment — no code progresses without meeting its exit gate.

---

## Timeline Overview

| Phase | Name | Priority | Estimated Effort |
|---|---|---|---|
| Phase 0 | Discovery and Requirements | P0 Critical | 1 day |
| Phase 1 | Architecture and Solution Foundation | P0 Critical | 2–3 days |
| Phase 2 | Database and Domain Foundation | P0 Critical | 3–4 days |
| Phase 3 | Authentication, Tenancy and RBAC | P0 Critical | 3–4 days |
| Phase 4 | Master Data | P1 High | 3–4 days |
| Phase 5 | Purchase-to-Pay | P1 High | 5–7 days |
| Phase 6 | Inventory and Stock Ledger | P1 High | 3–4 days |
| Phase 7 | Order-to-Cash / Sales | P1 High | 5–7 days |
| Phase 8 | Payments, Receivables, Payables, Expenses | P1 High | 4–5 days |
| Phase 9 | Finance Foundation | P1 High | 3–4 days |
| Phase 10 | GST / Tax Architecture | P1 High | 3–4 days |
| Phase 11 | Reports and Dashboard | P1 High | 4–5 days |
| Phase 12 | Angular Production UI | P1 High | 4–5 days |
| Phase 13 | .NET MAUI Mobile App | P2 Medium | 5–7 days |
| Phase 14 | Customization and Workflow Engine | P3 Post-MVP | TBD |
| Phase 15 | SaaS Subscription and Platform Administration | P3 Post-MVP | TBD |
| Phase 16 | Audit, Documents and Notifications | P1 High | 3–4 days |
| Phase 17 | AI Business Assistant | P3 Post-MVP | TBD |
| Phase 18 | Automated QA, Security and Performance | P1 High | 4–5 days |
| Phase 19 | Deployment and CI/CD | P0 Critical | 3–4 days |
| Phase 20 | Production Readiness and Launch | P0 Critical | 2–3 days |

---

## MVP Milestone (Phases 0–13 + 16 + 18–20)

**Goal:** A real plastic trading company can run its daily operations on this system.

**MVP Contains:**
- Multi-tenant company / branch / warehouse
- Authentication and RBAC (permission-based)
- Product, category, unit, customer, supplier master data
- Purchase-to-Pay: PO (optional), GRN, Purchase Invoice, Supplier Payment
- Inventory: immutable stock ledger, warehouse transfer, adjustment
- Order-to-Cash: Sales Order, Delivery, Sales Invoice, Customer Receipt
- Expenses
- GST/tax abstraction (verified before production)
- Reports: stock, sales, purchase, outstanding, expenses, dashboard
- Audit trail on all critical mutations
- Invoice PDF generation
- Angular responsive web UI
- .NET MAUI mobile app (owner / quick-ops flows)
- Automated tests and security review
- CI/CD and cloud deployment

**MVP Does NOT Contain (Post-MVP):**
- Tenant custom fields / labels / templates
- Visual workflow / approval designer
- SaaS subscription billing
- Platform administration portal
- AI business assistant
- Full double-entry accounting (trial balance / P&L / balance sheet)
- GST portal / e-invoice integration
- Multi-currency
- Offline mobile sync
- SMS/WhatsApp notifications

---

## Post-MVP Phases (SaaS Platform)

### Phase 14 — Customization and Workflow Engine
Allow tenants to add custom fields, configure document templates, set up approval workflows (constrained — no arbitrary code execution).

### Phase 15 — SaaS Subscription and Platform Administration
Subscription plans, feature entitlements, tenant lifecycle (trial / active / suspended), billing integration abstraction, platform admin portal.

### Phase 17 — AI Business Assistant
Read-only AI assistant backed by authorized reporting tools. Answers questions about stock, sales, outstanding, expenses. No direct database access; no write operations in first release.

### Beyond Phase 20
- GST portal integration / e-invoicing (IRN / QR code)
- Tally / Zoho / accounting software export
- WhatsApp / SMS payment reminders
- Multi-currency
- Manufacturing / BOM module
- Full double-entry accounting with trial balance, P&L, balance sheet
- Mobile offline sync

---

## Gate Rules

- No phase starts until the previous phase's exit gate is passed.
- No phase starts if required open DECISIONS.md items for that phase are unanswered.
- Tax/GST features: production deployment only after qualified CA verification.
- Every phase produces a git commit with the phase tag.

---

*Document owner: Product Owner / Business Owner*
