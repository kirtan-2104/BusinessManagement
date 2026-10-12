# Product Vision — Business Management SaaS Platform

**Version:** 0.2 (Revised — Multi-Business-Type SaaS Platform)
**Date:** 2026-10-12
**Status:** Confirmed by owner — supersedes v0.1

---

## 1. Vision Statement

Build a **production-grade, configurable, multi-tenant Business Management SaaS Platform** that can serve **any type of SME business** through a single codebase.

Each tenant selects their **business type at signup** and the platform adapts its active modules, workflows, and UI to match that business. The underlying architecture — tenancy, RBAC, inventory ledger, financial core, tax engine, audit — is shared across all business types.

**Initial proving ground:** A plastic trading company (Purchase → Inventory → Sales → Finance).
**Long-term platform:** Any SME — trading, retail, manufacturing, services, restaurant, real estate, logistics, agriculture, import/export.

> The AI is the implementation engine.
> You are the product owner and final approver.
> We build one vertical at a time, phase by phase.

---

## 2. The Core Insight

Most business management software either:
- (A) Is too narrow — built for one industry, unusable for another.
- (B) Is too complex — forces all modules on all users regardless of need.

**This platform's approach:** A universal configurable core with business-type profiles.
- **Core platform:** Tenancy, Identity/RBAC, Audit, Documents, Notifications, Finance engine, Tax engine — always present.
- **Business-type modules:** Enabled per tenant based on their selected business profile.
- **Configuration:** Tenants customize labels, workflows, numbering, fields — within safe boundaries.

---

## 3. Supported Business Types (All)

| Business Type | Primary Modules | Key Differentiator |
|---|---|---|
| **Plastic / Raw Material Trading** | Purchase, Inventory, Sales, Finance | Grade/type tracking, weight-based stock |
| **General Wholesale / Distribution** | Purchase, Inventory, Sales, Finance | Route/territory, bulk pricing, delivery |
| **Retail (Shop / Showroom)** | POS, Inventory, Sales, Finance | Counter sales, barcode, quick checkout |
| **Manufacturing** | Purchase, Production/BOM, Inventory, Sales, Finance | Bill of Materials, work orders, WIP |
| **Service Business** | Projects, Time Tracking, Service Billing, Finance | Billing by time/milestone, no inventory |
| **Restaurant / F&B** | POS, Kitchen Management, Recipe/BOM, Inventory | Table management, KOT, recipe costing |
| **Real Estate / Property** | Property Management, Lease, Maintenance, Finance | Recurring rent, property assets |
| **Logistics / Transport** | Trip Management, Vehicle, Driver, Freight Billing | Fleet, route, per-trip billing |
| **Agriculture / Commodity** | Purchase, Inventory, Sales, Commodity Pricing | Season-based, mandi rates, weight |
| **Import / Export** | Purchase, Customs/Duty, Inventory, Sales, Finance | LC management, duty, forex |

---

## 4. Platform Architecture Principle

```
┌─────────────────────────────────────────────────────────────┐
│                    PLATFORM CORE (Always On)                │
│  Tenancy │ Identity/RBAC │ Audit │ Documents │ Notifications │
│  Finance Engine │ Tax Engine │ Reporting │ AI Assistant      │
└─────────────────────────────────────────────────────────────┘
                              │
        ┌─────────────────────┼──────────────────────┐
        │                     │                      │
┌───────▼──────┐   ┌──────────▼──────┐   ┌──────────▼──────┐
│ TRADING      │   │ RETAIL / POS    │   │ MANUFACTURING   │
│ MODULE SET   │   │ MODULE SET      │   │ MODULE SET      │
│ Purchase     │   │ POS Counter     │   │ BOM / Recipe    │
│ Inventory    │   │ Inventory       │   │ Production Ord. │
│ Sales/SO     │   │ Sales           │   │ Work in Prog.   │
│ Receivables  │   │ Receivables     │   │ Cost Sheet      │
└──────────────┘   └─────────────────┘   └─────────────────┘
        │                     │                      │
┌───────▼──────┐   ┌──────────▼──────┐   ┌──────────▼──────┐
│ SERVICES     │   │ RESTAURANT      │   │ REAL ESTATE     │
│ MODULE SET   │   │ MODULE SET      │   │ MODULE SET      │
│ Projects     │   │ Table/KOT       │   │ Properties      │
│ Timesheets   │   │ Kitchen Mgmt    │   │ Leases          │
│ Service Bill │   │ Recipe/BOM      │   │ Maintenance     │
│ Contracts    │   │ Delivery Mgmt   │   │ Rent Collection │
└──────────────┘   └─────────────────┘   └─────────────────┘
```

---

## 5. User Personas (Platform-Wide)

### Platform Level
| Persona | Role |
|---|---|
| **Platform Admin** | Manages tenants, plans, billing, onboarding. Completely isolated from tenant data. |
| **Platform Support** | Read-only access to tenant technical data for support purposes only. |

### Tenant Level (All Business Types)
| Persona | Role |
|---|---|
| **Business Owner / MD** | Full visibility. Strategic decisions. Mobile dashboard primary user. |
| **Operations Manager** | Day-to-day operations across modules. Branch/location scoped. |
| **Purchase / Procurement Executive** | Purchase orders, GRN, supplier invoices. |
| **Sales Executive** | Quotations, orders, invoices, customer receipts. |
| **Accounts / Finance Executive** | Payments, expenses, reconciliation, reports. |
| **Warehouse / Store Person** | Stock movements, transfers, adjustments. |
| **Production Supervisor** (Mfg) | Work orders, BOM consumption, output recording. |
| **Service Technician** (Services) | Timesheets, job completion, material usage. |
| **POS Cashier** (Retail/Restaurant) | Counter sales, cash handling, end-of-day. |
| **Restaurant Captain/Waiter** (F&B) | Table orders, KOT, service. |
| **Property Manager** (Real Estate) | Lease management, rent collection, maintenance. |
| **Driver / Logistics Executive** (Transport) | Trip management, delivery confirmation. |

---

## 6. Universal Platform Modules (Always Present)

These modules exist regardless of business type selected:

| Module | Description |
|---|---|
| **Tenancy** | Tenant, Company, Branch, Location/Warehouse |
| **Identity & RBAC** | Users, Roles, Permissions (permission-based, not role-name) |
| **Finance Core** | Chart of Accounts, Journal, Ledger, Period Control |
| **Tax Engine** | Multi-country tax (GST India, VAT, etc.), effective-dated rules |
| **Party Management** | Customers, Suppliers, Employees as configurable party types |
| **Audit** | Immutable audit trail for all critical mutations |
| **Documents** | PDF generation, file attachments, secure access |
| **Notifications** | In-app, Email, SMS, WhatsApp (provider-abstracted) |
| **Reports & Dashboard** | Business-type-aware reporting layer |
| **Customization** | Custom fields, labels, document templates (tenant-scoped, safe) |
| **Workflow Engine** | Constrained approval/workflow engine (no arbitrary code) |
| **AI Assistant** | Read-only authorized business assistant |
| **Subscription / Entitlement** | Plan management, feature gating, usage limits |

---

## 7. Business-Type Module Sets

### 7.1 Trading / Wholesale / Distribution
- Purchase-to-Pay (PO → GRN → Invoice → Payment)
- Inventory / Stock Ledger (immutable movements)
- Warehouse Management (multi-warehouse, transfers)
- Order-to-Cash (Quotation → SO → Delivery → Invoice → Receipt)
- Price Lists / Customer Pricing
- Receivables & Payables Management

### 7.2 Retail / POS
- Point of Sale (quick counter billing, barcode scan)
- Inventory (real-time stock deduction per sale)
- Customer Loyalty / Membership
- Shift Management / Cash Register
- Returns and Exchanges
- Price Management (MRP, selling price, promotions)

### 7.3 Manufacturing
- Bill of Materials (BOM / Recipe)
- Production Orders / Work Orders
- Material Requisition (from stores to production)
- Work in Progress (WIP) tracking
- Finished Goods Receipt (from production to warehouse)
- Production Cost Sheet
- Quality Control (basic)
- Scrap / By-product handling

### 7.4 Service Business
- Service Contracts / Agreements
- Project Management (phases, milestones)
- Timesheet / Time Tracking
- Service Invoice (by time, milestone, or fixed fee)
- Expense Reimbursement
- Resource Utilization Reports

### 7.5 Restaurant / F&B
- Table Management (floor plan, table status)
- KOT (Kitchen Order Ticket)
- Menu / Recipe Management
- Kitchen Display System (KDS) integration (future)
- POS for quick counter / takeaway
- Ingredient / Recipe Costing
- Delivery Management (Swiggy/Zomato integration — future)
- Shift / Cash Closing

### 7.6 Real Estate / Property Management
- Property Master (units, buildings, plots)
- Tenant/Lease Management
- Rent Schedules and Collection
- Maintenance Requests and Work Orders
- Society / HOA Accounting
- NOC / Document Management
- Utility Billing

### 7.7 Logistics / Transport
- Vehicle / Fleet Master
- Driver Management
- Trip / Consignment Management
- Freight Billing (per trip, per kg, per km)
- Fuel and Maintenance Tracking
- POD (Proof of Delivery)
- Route Planning (basic)

### 7.8 Agriculture / Commodity Trading
- Season / Crop Cycle Management
- Mandi / Market Rate Integration (future)
- Weight Bridge / Quality Testing
- Farmer / Supplier Management
- Commodity Pricing (lot-based)
- Cold Storage / Warehouse

### 7.9 Import / Export
- Letter of Credit (LC) Management
- Customs / Duty Management
- Shipping Bill / Bill of Lading
- Forex / Multi-currency Handling
- Port / Container Tracking
- Agent / CHA Management

---

## 8. Multi-Currency and Multi-Country Tax

| Feature | Scope |
|---|---|
| **Multi-currency** | All monetary values stored with currency code; base currency per tenant; exchange rates tracked |
| **GST (India)** | CGST, SGST, IGST, CESS; HSN/SAC codes; e-invoicing (IRN); GSTR filing support |
| **VAT (International)** | Configurable tax framework supporting VAT, sales tax, and other country-specific taxes |
| **Tax-exclusive vs tax-inclusive pricing** | Configurable per tenant |
| **Withholding Tax / TDS** | India TDS/TCS — post-MVP for non-trading modules |

---

## 9. Payroll Module

| Feature | Scope |
|---|---|
| **Employee Master** | Profile, designation, department, branch |
| **Salary Structure** | Configurable components (Basic, HRA, DA, PF, ESI, PT, TDS) |
| **Attendance / Leave** | Attendance tracking, leave types, accrual |
| **Payroll Processing** | Monthly payslip generation, statutory compliance |
| **Statutory Compliance (India)** | PF, ESI, PT, TDS (Form 16) — requires CA verification |
| **Bank Transfer / Payslip** | Payment file generation, email payslip |

---

## 10. Asset Management Module

| Feature | Scope |
|---|---|
| **Asset Master** | Asset type, location, purchase details, value |
| **Depreciation** | Straight-line, written-down value methods |
| **Asset Register** | Auditable register per branch |
| **Disposal / Write-off** | Controlled disposal with financial effect |
| **Maintenance Scheduling** | Preventive maintenance records |

---

## 11. MVP Strategy (Still Applies)

The MVP proves the platform with the **Trading / Wholesale** business type.
Every other business type is built as a configurable module set on the same foundation.

**MVP Release = Trading Module Set fully operational on the universal platform core.**

Once MVP is validated in production, enable other business types one by one as additional module sets.

---

## 12. Non-Functional Requirements

| Requirement | Target |
|---|---|
| Multi-tenancy | Full data isolation; server-enforced; tenant picks business type at signup |
| Business-type adaptability | Module set enables/disables per tenant business profile |
| Security | OWASP Top 10; permission-based RBAC; no cross-tenant access |
| Multi-currency | All monetary fields currency-aware from the start |
| Multi-tax | Tax engine pluggable; GST India first, VAT international second |
| Performance | API P95 < 500ms; reports < 3s on 2 years of data |
| Scalability | Modular monolith; no premature microservices |
| Mobile | .NET MAUI; all business types use same backend APIs |
| Auditability | Every critical mutation audited; immutable records |
| Compliance | Tax rules verified by qualified professional per jurisdiction before production |

---

## 13. Phased Business-Type Rollout

| Rollout | Business Types | After |
|---|---|---|
| **MVP** | Trading, Wholesale, Distribution | Phase 20 |
| **Wave 2** | Retail / POS, Manufacturing | After MVP stable |
| **Wave 3** | Services, Restaurant/F&B | 3–6 months post-MVP |
| **Wave 4** | Real Estate, Logistics, Agriculture | 6–12 months post-MVP |
| **Wave 5** | Import/Export, Payroll, Asset Management | 12+ months post-MVP |

---

*Document owner: Business Owner / Product Owner*
*Version 0.2: Expanded from plastic-trading-only to full multi-business-type SaaS platform*
