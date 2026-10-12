# Business Management SaaS Platform

> All-in-One Configurable Multi-Tenant Business Management SaaS
> Plastic Trading MVP → Any SME Business Type via Configuration

---

## Platform Summary

A **horizontal SaaS platform** — one codebase, configurable for any SME business type.
Each tenant selects their business type at signup; the platform adapts modules, workflows, and UI.

**Supported Business Types:**
Plastic/Raw Material Trading | General Wholesale/Distribution | Retail/POS |
Manufacturing | Service Business | Restaurant/F&B |
Real Estate/Property | Logistics/Transport | Agriculture/Commodity | Import/Export

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core / .NET 10 |
| ORM / Database | EF Core + SQL Server |
| Web Frontend | Angular |
| Mobile | .NET MAUI |
| Architecture | Clean Architecture + Modular Monolith |
| SaaS Model | Multi-tenant, business-type configurable |
| API | REST / OpenAPI (API-first) |

---

## Repository Structure

```
BusinessManagement/
├── docs/                   # All documentation (read before coding)
│   ├── AI_RULES.md         # Engineering contract — mandatory for all AI sessions
│   ├── PRODUCT_VISION.md   # Vision, personas, capabilities, MVP boundary
│   ├── REQUIREMENTS.md     # Functional and non-functional requirements
│   ├── BUSINESS_RULES.md   # Explicit business rules (confirmed and pending)
│   ├── DECISIONS.md        # Architecture and business decision log
│   ├── ROADMAP.md          # Phase timeline and milestone scope
│   ├── ARCHITECTURE.md     # Technical architecture (created in Phase 1)
│   ├── DATABASE.md         # Database schema documentation (created in Phase 2)
│   ├── API_CONTRACTS.md    # API documentation (created in Phase 1+)
│   ├── SECURITY.md         # Security review (created in Phase 18)
│   └── TESTING.md          # Test strategy (created in Phase 18)
├── src/
│   ├── Backend/            # ASP.NET Core solution (created in Phase 1)
│   ├── Web/                # Angular application (created in Phase 1)
│   └── Mobile/             # .NET MAUI application (created in Phase 1)
├── tests/                  # Test projects (created in Phase 1)
├── database/               # SQL scripts, seed data
└── infrastructure/         # CI/CD, deployment scripts
```

---

## Development Phase Status

| Phase | Name | Status |
|---|---|---|
| Phase 0 | Discovery and Requirements | ✅ COMPLETE |
| Phase 1 | Architecture and Solution Foundation | ✅ COMPLETE |
| Phase 2 | Database and Domain Foundation | ✅ COMPLETE |
| Phase 3 | Authentication, Tenancy and RBAC | ✅ COMPLETE |
| Phase 4 | Master Data | READY TO START |
| Phase 5 | Purchase-to-Pay | NOT STARTED |
| Phase 6 | Inventory and Stock Ledger | NOT STARTED |
| Phase 7 | Order-to-Cash / Sales | NOT STARTED |
| Phase 8 | Payments, Receivables, Payables, Expenses | NOT STARTED |
| Phase 9 | Finance Foundation | NOT STARTED |
| Phase 10 | GST / Tax Architecture | NOT STARTED |
| Phase 11 | Reports and Dashboard | NOT STARTED |
| Phase 12 | Angular Production UI | NOT STARTED |
| Phase 13 | .NET MAUI Mobile App | NOT STARTED |
| Phase 14+ | SaaS Platform (Post-MVP) | NOT STARTED |

---

## IMPORTANT: Before Starting Any Session

1. Read `docs/AI_RULES.md` — this is the engineering contract.
2. Read `docs/DECISIONS.md` — check open decisions for the phase you are working on.
3. Never start implementing without a written plan.
4. Never bypass tenant isolation or authorization.
5. Never modify posted financial documents silently.

---

## Open Decisions Requiring Owner Input

See `docs/DECISIONS.md` for the full list.
Decisions addressed in Phase 2 & 3:
- Negative stock policy: Configurable per-product (`AllowNegativeStock` column).
- Dual-unit conversion: Configured with BaseUnit, SecondaryUnit, and ConversionFactor.
- Multi-currency support: Multi-currency columns (`Amount` + `CurrencyCode`) on all tables with exchange rate table.
- Audit & Soft-Delete: Implemented via interceptors and dynamic global query filters.
- Tenancy & RBAC: Server-side JWT claims resolution, permission-based authorization policy (`[HasPermission]`), PBKDF2 password hashing, and complete cross-tenant isolation enforcement.

---

*Last updated: Phase 3 — Authentication, Tenancy and RBAC complete.*
