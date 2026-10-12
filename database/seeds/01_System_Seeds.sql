-- ============================================================================
-- BUSINESS MANAGEMENT SaaS - SYSTEM SEED DATA (SQL SERVER)
-- Phase 2: Database and Domain Foundation
-- Standard Reference Data & Permission Catalog
-- ============================================================================

-- 1. Standard Permissions Catalog
-- Global reference codes for RBAC enforcement
MERGE INTO [identity].Permissions AS target
USING (VALUES
    -- Tenancy & Platform
    ('TENANCY_MANAGE', 'Tenancy', 'Manage tenant settings, subscription, and configuration'),
    ('BRANCH_MANAGE', 'Tenancy', 'Create, update, and manage branches and locations'),
    ('WAREHOUSE_MANAGE', 'Tenancy', 'Create, update, and manage warehouses'),
    ('EXCHANGERATE_MANAGE', 'Tenancy', 'Maintain multi-currency exchange rates'),

    -- Identity & Access Control
    ('USER_VIEW', 'Identity', 'View users in the organization'),
    ('USER_MANAGE', 'Identity', 'Create, update, deactivate users and assign roles'),
    ('ROLE_MANAGE', 'Identity', 'Create, edit roles and assign permissions'),

    -- Master Data
    ('PRODUCT_VIEW', 'MasterData', 'View product catalog and pricing'),
    ('PRODUCT_MANAGE', 'MasterData', 'Create, edit products, pricing, and unit conversions'),
    ('CATEGORY_MANAGE', 'MasterData', 'Manage category hierarchies'),
    ('UOM_MANAGE', 'MasterData', 'Manage units of measure and conversions'),
    ('PARTY_VIEW', 'MasterData', 'View customer and supplier directories'),
    ('PARTY_MANAGE', 'MasterData', 'Create and edit customer and supplier profiles'),

    -- Sales & Quotations
    ('QUOTATION_VIEW', 'Sales', 'View sales quotations'),
    ('QUOTATION_CREATE', 'Sales', 'Create sales quotations'),
    ('SALESORDER_VIEW', 'Sales', 'View sales orders'),
    ('SALESORDER_CREATE', 'Sales', 'Create sales orders'),
    ('SALESORDER_APPROVE', 'Sales', 'Approve sales orders with credit or margin overrides'),
    ('DELIVERY_CREATE', 'Sales', 'Create dispatch and delivery notes'),
    ('INVOICE_CREATE', 'Sales', 'Generate sales tax invoices'),

    -- Purchase & Procurement
    ('PURCHASEORDER_VIEW', 'Purchase', 'View purchase orders and contracts'),
    ('PURCHASEORDER_CREATE', 'Purchase', 'Create purchase orders'),
    ('PURCHASEORDER_APPROVE', 'Purchase', 'Approve purchase orders exceeding threshold'),
    ('GRN_CREATE', 'Purchase', 'Process Goods Receipt Note (GRN) and inspection'),
    ('PURCHASEBILL_CREATE', 'Purchase', 'Record vendor tax bills and match GRNs'),

    -- Inventory & Stock
    ('STOCK_VIEW', 'Inventory', 'View current stock balances across warehouses'),
    ('STOCK_TRANSFER', 'Inventory', 'Create and dispatch stock transfers between warehouses'),
    ('STOCK_ADJUST', 'Inventory', 'Record physical stock adjustments and write-offs'),

    -- Payments & Accounts Receivable/Payable
    ('PAYMENT_RECEIVE', 'Payment', 'Record customer payments and allocate against invoices'),
    ('PAYMENT_MAKE', 'Payment', 'Issue supplier payments and bank transfers'),
    ('LEDGER_VIEW', 'Payment', 'View customer and supplier financial ledgers'),

    -- Reporting & Analytics
    ('REPORT_SALES', 'Reporting', 'Access sales analytics and margin reports'),
    ('REPORT_PURCHASE', 'Reporting', 'Access procurement analytics and vendor performance'),
    ('REPORT_STOCK', 'Reporting', 'Access inventory valuation and aging reports'),
    ('REPORT_FINANCIAL', 'Reporting', 'Access ledger statements and tax reports'),

    -- Audit & Compliance
    ('AUDIT_VIEW', 'Audit', 'Access immutable audit trails and compliance records')
) AS source (Code, Module, Description)
ON target.Code = source.Code
WHEN MATCHED THEN
    UPDATE SET Module = source.Module, Description = source.Description
WHEN NOT MATCHED THEN
    INSERT (Id, Code, Module, Description, CreatedAt)
    VALUES (NEWID(), source.Code, source.Module, source.Description, SYSUTCDATETIME());
GO

PRINT 'Permissions catalog seeded successfully.';
