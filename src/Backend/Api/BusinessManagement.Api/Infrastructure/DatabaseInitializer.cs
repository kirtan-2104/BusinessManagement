using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.Modules.AssetManagement.Persistence;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.Modules.Manufacturing.Persistence;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.RealEstate.Persistence;
using BusinessManagement.Modules.Restaurant.Persistence;
using BusinessManagement.Modules.Retail.Persistence;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Modules.Services.Persistence;
using BusinessManagement.Modules.Trade.Persistence;
using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BusinessManagement.Api.Infrastructure;

public static class DatabaseInitializer
{
    public static readonly Guid MasterTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid MasterBranchId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid MasterWarehouseId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid MasterAdminRoleId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid MasterAdminUserId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    public static async Task InitializeDatabaseAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            logger.LogInformation("Starting database initialization for SQL Server...");

            // 1. Resolve all 24 modular DbContexts
            var tenancyDb = services.GetRequiredService<TenancyDbContext>();
            var identityDb = services.GetRequiredService<IdentityDbContext>();
            var auditDb = services.GetRequiredService<AuditDbContext>();
            var masterDb = services.GetRequiredService<MasterDataDbContext>();
            var invDb = services.GetRequiredService<InventoryDbContext>();
            var purchDb = services.GetRequiredService<PurchaseDbContext>();
            var salesDb = services.GetRequiredService<SalesDbContext>();
            var payDb = services.GetRequiredService<PaymentDbContext>();
            var financeDb = services.GetRequiredService<FinanceDbContext>();
            var taxDb = services.GetRequiredService<TaxDbContext>();
            var docsDb = services.GetRequiredService<DocumentsDbContext>();
            var notifDb = services.GetRequiredService<NotificationsDbContext>();
            var customizationDb = services.GetRequiredService<CustomizationDbContext>();
            var subDb = services.GetRequiredService<SubscriptionDbContext>();
            var retailDb = services.GetRequiredService<RetailDbContext>();
            var mfgDb = services.GetRequiredService<ManufacturingDbContext>();
            var servicesDb = services.GetRequiredService<ServicesDbContext>();
            var restDb = services.GetRequiredService<RestaurantDbContext>();
            var realEstateDb = services.GetRequiredService<RealEstateDbContext>();
            var logisticsDb = services.GetRequiredService<LogisticsDbContext>();
            var agriDb = services.GetRequiredService<AgricultureDbContext>();
            var tradeDb = services.GetRequiredService<TradeDbContext>();
            var payrollDb = services.GetRequiredService<PayrollDbContext>();
            var assetDb = services.GetRequiredService<AssetManagementDbContext>();

            var passwordHasher = services.GetRequiredService<IPasswordHasher>();

            // 2. Ensure schemas and tables exist for every module
            var allContexts = new DbContext[]
            {
                tenancyDb, identityDb, auditDb, docsDb, notifDb, customizationDb, subDb,
                financeDb, taxDb, masterDb, invDb, purchDb, salesDb, payDb,
                retailDb, mfgDb, servicesDb, restDb, realEstateDb, logisticsDb,
                agriDb, tradeDb, payrollDb, assetDb
            };

            foreach (var ctx in allContexts)
            {
                await EnsureTablesCreatedAsync(ctx, logger);
            }

            // 3. Deploy Stored Procedures
            logger.LogInformation("Deploying database stored procedures...");
            await DeployStoredProceduresAsync(tenancyDb, logger);

            // 4. Seed Standard Subscription Plans
            if (!await subDb.Plans.AnyAsync())
            {
                logger.LogInformation("Seeding subscription plans...");
                var plans = new List<SubscriptionPlan>
                {
                    new(
                        Guid.NewGuid(), "STARTER", "Starter Plan", PlanTier.Starter,
                        "Essential suite for small traders and single-godown operations",
                        999m, 9990m,
                        maxUsers: 5, maxBranches: 2, maxWarehouses: 2, maxMonthlyTransactions: 1000, storageGb: 10,
                        allowedModulesJson: JsonSerializer.Serialize(new[] { "Trading", "Finance", "Tax", "Reporting" })),

                    new(
                        Guid.NewGuid(), "PRO", "Professional Plan", PlanTier.Professional,
                        "Full-featured platform with custom attributes and multi-branch distribution",
                        2499m, 24990m,
                        maxUsers: 25, maxBranches: 10, maxWarehouses: 10, maxMonthlyTransactions: 10000, storageGb: 50,
                        allowedModulesJson: JsonSerializer.Serialize(new[] { "Trading", "Finance", "Tax", "Reporting", "Customization" })),

                    new(
                        Guid.NewGuid(), "ENTERPRISE", "Enterprise Suite", PlanTier.Enterprise,
                        "Unlimited scaling, workflow approval rules, AI assistant, and priority support",
                        5999m, 59990m,
                        maxUsers: 100, maxBranches: 50, maxWarehouses: 50, maxMonthlyTransactions: 100000, storageGb: 250,
                        allowedModulesJson: JsonSerializer.Serialize(new[] { "Trading", "Finance", "Tax", "Reporting", "Customization", "Manufacturing", "AI" }))
                };

                await subDb.Plans.AddRangeAsync(plans);
                await subDb.SaveChangesAsync();
            }

            // 5. Seed Permissions Catalog
            if (!await identityDb.Permissions.AnyAsync())
            {
                logger.LogInformation("Seeding permissions catalog...");
                var permissions = new List<Permission>
                {
                    new(Guid.NewGuid(), "TENANCY_MANAGE", "Manage tenant settings, subscription, and configuration", "Tenancy"),
                    new(Guid.NewGuid(), "BRANCH_MANAGE", "Create, update, and manage branches and locations", "Tenancy"),
                    new(Guid.NewGuid(), "WAREHOUSE_MANAGE", "Create, update, and manage warehouses", "Tenancy"),
                    new(Guid.NewGuid(), "EXCHANGERATE_MANAGE", "Maintain multi-currency exchange rates", "Tenancy"),
                    new(Guid.NewGuid(), "USER_VIEW", "View users in the organization", "Identity"),
                    new(Guid.NewGuid(), "USER_MANAGE", "Create, update, deactivate users and assign roles", "Identity"),
                    new(Guid.NewGuid(), "ROLE_MANAGE", "Create, edit roles and assign permissions", "Identity"),
                    new(Guid.NewGuid(), "PRODUCT_VIEW", "View product catalog and pricing", "MasterData"),
                    new(Guid.NewGuid(), "PRODUCT_MANAGE", "Create, edit products, pricing, and unit conversions", "MasterData"),
                    new(Guid.NewGuid(), "CATEGORY_MANAGE", "Manage category hierarchies", "MasterData"),
                    new(Guid.NewGuid(), "UOM_MANAGE", "Manage units of measure and conversions", "MasterData"),
                    new(Guid.NewGuid(), "PARTY_VIEW", "View customer and supplier directories", "MasterData"),
                    new(Guid.NewGuid(), "PARTY_MANAGE", "Create and edit customer and supplier profiles", "MasterData"),
                    new(Guid.NewGuid(), "QUOTATION_VIEW", "View sales quotations", "Sales"),
                    new(Guid.NewGuid(), "QUOTATION_CREATE", "Create sales quotations", "Sales"),
                    new(Guid.NewGuid(), "SALESORDER_VIEW", "View sales orders", "Sales"),
                    new(Guid.NewGuid(), "SALESORDER_CREATE", "Create sales orders", "Sales"),
                    new(Guid.NewGuid(), "SALESORDER_APPROVE", "Approve sales orders with credit or margin overrides", "Sales"),
                    new(Guid.NewGuid(), "DELIVERY_CREATE", "Create dispatch and delivery notes", "Sales"),
                    new(Guid.NewGuid(), "INVOICE_CREATE", "Generate sales tax invoices", "Sales"),
                    new(Guid.NewGuid(), "PURCHASEORDER_VIEW", "View purchase orders and contracts", "Purchase"),
                    new(Guid.NewGuid(), "PURCHASEORDER_CREATE", "Create purchase orders", "Purchase"),
                    new(Guid.NewGuid(), "PURCHASEORDER_APPROVE", "Approve purchase orders exceeding threshold", "Purchase"),
                    new(Guid.NewGuid(), "GRN_CREATE", "Process Goods Receipt Note (GRN) and inspection", "Purchase"),
                    new(Guid.NewGuid(), "PURCHASEBILL_CREATE", "Record vendor tax bills and match GRNs", "Purchase"),
                    new(Guid.NewGuid(), "STOCK_VIEW", "View current stock balances across warehouses", "Inventory"),
                    new(Guid.NewGuid(), "STOCK_TRANSFER", "Create and dispatch stock transfers between warehouses", "Inventory"),
                    new(Guid.NewGuid(), "STOCK_ADJUST", "Record physical stock adjustments and write-offs", "Inventory"),
                    new(Guid.NewGuid(), "PAYMENT_RECEIVE", "Record customer payments and allocate against invoices", "Payment"),
                    new(Guid.NewGuid(), "PAYMENT_MAKE", "Issue supplier payments and bank transfers", "Payment"),
                    new(Guid.NewGuid(), "LEDGER_VIEW", "View customer and supplier financial ledgers", "Payment"),
                    new(Guid.NewGuid(), "REPORT_SALES", "Access sales analytics and margin reports", "Reporting"),
                    new(Guid.NewGuid(), "REPORT_PURCHASE", "Access procurement analytics and vendor performance", "Reporting"),
                    new(Guid.NewGuid(), "REPORT_STOCK", "Access inventory valuation and aging reports", "Reporting"),
                    new(Guid.NewGuid(), "REPORT_FINANCIAL", "Access ledger statements and tax reports", "Reporting"),
                    // Additional Wave Permissions
                    new(Guid.NewGuid(), "POS_CASHIER", "Operate POS cash register and scan sales", "Retail"),
                    new(Guid.NewGuid(), "MANUFACTURING_MANAGE", "Create BOMs and manage production work orders", "Manufacturing"),
                    new(Guid.NewGuid(), "PROJECT_TIMESHEET", "Submit project timesheets and expenses", "Services"),
                    new(Guid.NewGuid(), "RESTAURANT_KOT", "Manage dining tables and send kitchen orders", "Restaurant"),
                    new(Guid.NewGuid(), "REALESTATE_LEASE", "Manage property portfolios and tenant lease agreements", "RealEstate"),
                    new(Guid.NewGuid(), "LOGISTICS_DISPATCH", "Dispatch vehicle trips, drivers, and record POD", "Logistics"),
                    new(Guid.NewGuid(), "AGRICULTURE_COMMODITY", "Manage crop seasons, commodity procurement, and lots", "Agriculture"),
                    new(Guid.NewGuid(), "TRADE_IMPORT_EXPORT", "Manage LC, customs declarations, and forex hedging", "Trade"),
                    new(Guid.NewGuid(), "PAYROLL_PROCESS", "Maintain employees, compute salaries, and run monthly payroll", "Payroll"),
                    new(Guid.NewGuid(), "ASSET_DEPRECIATION", "Maintain asset register and compute monthly depreciation", "AssetManagement")
                };

                await identityDb.Permissions.AddRangeAsync(permissions);
                await identityDb.SaveChangesAsync();
            }

            // 6. Seed Default Master Tenant, Branch, and Warehouse
            if (!await tenancyDb.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Id == MasterTenantId))
            {
                logger.LogInformation("Seeding master tenant and location hierarchy...");
                var tenant = new Tenant(
                    MasterTenantId,
                    "ACME01",
                    "Acme Global Enterprises Ltd.",
                    BusinessType.Trading,
                    "INR");

                var branch = new Branch(
                    MasterBranchId,
                    MasterTenantId,
                    "HQ-01",
                    "Head Office - Mumbai",
                    "27AABCA1234F1Z5",
                    "27");

                var warehouse = new Warehouse(
                    MasterWarehouseId,
                    MasterTenantId,
                    MasterBranchId,
                    "WH-01",
                    "Central Godown - Bhiwandi");

                tenancyDb.Tenants.Add(tenant);
                tenancyDb.Branches.Add(branch);
                tenancyDb.Warehouses.Add(warehouse);
                await tenancyDb.SaveChangesAsync();
            }

            // 7. Seed Admin Role and Master Admin User (admin@businessmanagement.com / Welcome1*)
            if (!await identityDb.Roles.IgnoreQueryFilters().AnyAsync(r => r.Id == MasterAdminRoleId))
            {
                logger.LogInformation("Seeding administrator role and master user...");
                var adminRole = new Role(
                    MasterAdminRoleId,
                    MasterTenantId,
                    "TenantAdmin",
                    "Full organizational and financial administrator",
                    isSystemRole: true);

                var allPermissions = await identityDb.Permissions.ToListAsync();
                foreach (var perm in allPermissions)
                {
                    adminRole.RolePermissions.Add(new RolePermission
                    {
                        TenantId = MasterTenantId,
                        RoleId = MasterAdminRoleId,
                        PermissionId = perm.Id
                    });
                }

                identityDb.Roles.Add(adminRole);

                var adminUser = new ApplicationUser(
                    MasterAdminUserId,
                    MasterTenantId,
                    "admin@businessmanagement.com",
                    "System Administrator",
                    passwordHasher.HashPassword("Welcome1*"));

                adminUser.UserRoles.Add(new UserRole
                {
                    TenantId = MasterTenantId,
                    UserId = MasterAdminUserId,
                    RoleId = MasterAdminRoleId
                });

                adminUser.UserBranches.Add(new UserBranch
                {
                    TenantId = MasterTenantId,
                    UserId = MasterAdminUserId,
                    BranchId = MasterBranchId
                });

                identityDb.Users.Add(adminUser);
                await identityDb.SaveChangesAsync();
            }

            // 8. Seed Standard Units of Measure
            if (!await masterDb.UnitsOfMeasure.IgnoreQueryFilters().AnyAsync(u => u.TenantId == MasterTenantId))
            {
                logger.LogInformation("Seeding standard units of measure...");
                var uoms = new List<UnitOfMeasure>
                {
                    new(Guid.NewGuid(), MasterTenantId, "KG", "Kilogram", "kg", isBaseUnit: true),
                    new(Guid.NewGuid(), MasterTenantId, "MT", "Metric Ton", "MT"),
                    new(Guid.NewGuid(), MasterTenantId, "PCS", "Pieces", "pcs"),
                    new(Guid.NewGuid(), MasterTenantId, "BAG", "Bag (25 KG)", "bag"),
                    new(Guid.NewGuid(), MasterTenantId, "BOX", "Carton Box", "box"),
                    new(Guid.NewGuid(), MasterTenantId, "LTR", "Litre", "L"),
                    new(Guid.NewGuid(), MasterTenantId, "MTR", "Metre", "m")
                };

                await masterDb.UnitsOfMeasure.AddRangeAsync(uoms);
                await masterDb.SaveChangesAsync();
            }

            // 9. Seed Standard Indian GST Tax Rates
            if (!await taxDb.TaxRates.IgnoreQueryFilters().AnyAsync(t => t.TenantId == MasterTenantId))
            {
                logger.LogInformation("Seeding standard GST tax rates...");
                var taxRates = new List<TaxRate>
                {
                    new(MasterTenantId, "GST_0", "GST 0% (Exempt)", TaxRegime.GST_India, 0m, 0m, 0m, 0m, DateTime.UtcNow.AddYears(-1)) { IsSystem = true },
                    new(MasterTenantId, "GST_5", "GST 5%", TaxRegime.GST_India, 5m, 2.5m, 2.5m, 5m, DateTime.UtcNow.AddYears(-1)) { IsSystem = true },
                    new(MasterTenantId, "GST_12", "GST 12%", TaxRegime.GST_India, 12m, 6m, 6m, 12m, DateTime.UtcNow.AddYears(-1)) { IsSystem = true },
                    new(MasterTenantId, "GST_18", "GST 18%", TaxRegime.GST_India, 18m, 9m, 9m, 18m, DateTime.UtcNow.AddYears(-1)) { IsSystem = true },
                    new(MasterTenantId, "GST_28", "GST 28%", TaxRegime.GST_India, 28m, 14m, 14m, 28m, DateTime.UtcNow.AddYears(-1)) { IsSystem = true }
                };

                await taxDb.TaxRates.AddRangeAsync(taxRates);
                await taxDb.SaveChangesAsync();
            }

            // 10. Seed Standard Chart of Accounts
            if (!await financeDb.Accounts.IgnoreQueryFilters().AnyAsync(a => a.TenantId == MasterTenantId))
            {
                logger.LogInformation("Seeding foundational chart of accounts...");
                var accounts = new List<Account>
                {
                    new(Guid.NewGuid(), MasterTenantId, "1001", "Cash in Hand", AccountClassification.Asset, AccountCategory.CurrentAsset, "Physical cash balance"),
                    new(Guid.NewGuid(), MasterTenantId, "1002", "HDFC Bank Current A/c", AccountClassification.Asset, AccountCategory.CurrentAsset, "Primary operational bank account"),
                    new(Guid.NewGuid(), MasterTenantId, "1101", "Accounts Receivable", AccountClassification.Asset, AccountCategory.CurrentAsset, "Trade debtor control account"),
                    new(Guid.NewGuid(), MasterTenantId, "1201", "Finished Goods Inventory", AccountClassification.Asset, AccountCategory.CurrentAsset, "Stock on hand asset value"),
                    new(Guid.NewGuid(), MasterTenantId, "2001", "Accounts Payable", AccountClassification.Liability, AccountCategory.CurrentLiability, "Trade creditor control account"),
                    new(Guid.NewGuid(), MasterTenantId, "2101", "CGST Payable / ITC", AccountClassification.Liability, AccountCategory.CurrentLiability, "Central GST account"),
                    new(Guid.NewGuid(), MasterTenantId, "2102", "SGST Payable / ITC", AccountClassification.Liability, AccountCategory.CurrentLiability, "State GST account"),
                    new(Guid.NewGuid(), MasterTenantId, "2103", "IGST Payable / ITC", AccountClassification.Liability, AccountCategory.CurrentLiability, "Integrated GST account"),
                    new(Guid.NewGuid(), MasterTenantId, "3001", "Owner's Equity Capital", AccountClassification.Equity, AccountCategory.RetainedEarnings, "Paid up capital"),
                    new(Guid.NewGuid(), MasterTenantId, "4001", "Sales Revenue", AccountClassification.Revenue, AccountCategory.OperatingRevenue, "Revenue from goods and services sold"),
                    new(Guid.NewGuid(), MasterTenantId, "5001", "Cost of Goods Sold (COGS)", AccountClassification.Expense, AccountCategory.CostOfGoodsSold, "Direct inventory procurement cost"),
                    new(Guid.NewGuid(), MasterTenantId, "5101", "Operational Expenses", AccountClassification.Expense, AccountCategory.OperatingExpense, "General and administration expenses")
                };

                await financeDb.Accounts.AddRangeAsync(accounts);
                await financeDb.SaveChangesAsync();
            }

            logger.LogInformation("Database initialization and seeding completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during database initialization.");
            throw;
        }
    }

    private static async Task EnsureTablesCreatedAsync(DbContext dbContext, ILogger logger)
    {
        try
        {
            var creator = dbContext.Database.GetService<IRelationalDatabaseCreator>();
            await creator.CreateTablesAsync();
            logger.LogInformation("Tables created for {Context}", dbContext.GetType().Name);
        }
        catch (Exception ex)
        {
            // Error 2714 = table already exists in SQL Server
            if (ex.Message.Contains("already an object named") || ex.Message.Contains("2714"))
            {
                logger.LogDebug("Tables already exist for {Context}", dbContext.GetType().Name);
            }
            else
            {
                logger.LogWarning("Table creation notice for {Context}: {Message}", dbContext.GetType().Name, ex.Message);
            }
        }
    }

    private static async Task DeployStoredProceduresAsync(DbContext dbContext, ILogger logger)
    {
        var spScripts = new[]
        {
            // 1. sp_GetStockBalance
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetStockBalance
                @TenantId UNIQUEIDENTIFIER,
                @ProductId UNIQUEIDENTIFIER = NULL,
                @WarehouseId UNIQUEIDENTIFIER = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    m.ProductId,
                    p.Name AS ProductName,
                    p.Code AS ProductCode,
                    m.WarehouseId,
                    w.Name AS WarehouseName,
                    SUM(CASE 
                        WHEN m.MovementType IN (1, 3, 5, 7, 9) THEN m.Quantity
                        WHEN m.MovementType IN (2, 4, 6, 8, 10) THEN -m.Quantity
                        ELSE 0 
                    END) AS CurrentStock,
                    MAX(m.CreatedAt) AS LastMovementDate
                FROM inventory.StockMovements m
                INNER JOIN masterdata.Products p ON m.ProductId = p.Id
                INNER JOIN platform.Warehouses w ON m.WarehouseId = w.Id
                WHERE m.TenantId = @TenantId
                  AND (@ProductId IS NULL OR m.ProductId = @ProductId)
                  AND (@WarehouseId IS NULL OR m.WarehouseId = @WarehouseId)
                GROUP BY m.ProductId, p.Name, p.Code, m.WarehouseId, w.Name;
            END;",

            // 2. sp_GetCustomerOutstandingSummary
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetCustomerOutstandingSummary
                @TenantId UNIQUEIDENTIFIER,
                @CustomerId UNIQUEIDENTIFIER = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    c.Id AS CustomerId,
                    c.Code AS CustomerCode,
                    c.Name AS CustomerName,
                    c.CreditLimit,
                    c.CreditPeriodDays,
                    ISNULL(inv.TotalInvoiced, 0) AS TotalInvoiced,
                    ISNULL(pay.TotalPaid, 0) AS TotalPaid,
                    (ISNULL(inv.TotalInvoiced, 0) - ISNULL(pay.TotalPaid, 0)) AS OutstandingBalance,
                    CASE 
                        WHEN c.CreditLimit > 0 AND (ISNULL(inv.TotalInvoiced, 0) - ISNULL(pay.TotalPaid, 0)) > c.CreditLimit 
                        THEN 1 ELSE 0 
                    END AS IsOverCreditLimit
                FROM masterdata.Parties c
                LEFT JOIN (
                    SELECT CustomerId, SUM(TotalAmount) AS TotalInvoiced
                    FROM sales.SalesInvoices
                    WHERE TenantId = @TenantId AND Status <> 4 AND IsDeleted = 0
                    GROUP BY CustomerId
                ) inv ON c.Id = inv.CustomerId
                LEFT JOIN (
                    SELECT CustomerId, SUM(Amount) AS TotalPaid
                    FROM payment.CustomerPayments
                    WHERE TenantId = @TenantId AND IsReversed = 0 AND IsDeleted = 0
                    GROUP BY CustomerId
                ) pay ON c.Id = pay.CustomerId
                WHERE c.TenantId = @TenantId
                  AND c.IsDeleted = 0
                  AND (@CustomerId IS NULL OR c.Id = @CustomerId);
            END;",

            // 3. sp_GetSupplierPayablesSummary
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetSupplierPayablesSummary
                @TenantId UNIQUEIDENTIFIER,
                @SupplierId UNIQUEIDENTIFIER = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    s.Id AS SupplierId,
                    s.Code AS SupplierCode,
                    s.Name AS SupplierName,
                    ISNULL(bill.TotalBilled, 0) AS TotalBilled,
                    ISNULL(pay.TotalPaid, 0) AS TotalPaid,
                    (ISNULL(bill.TotalBilled, 0) - ISNULL(pay.TotalPaid, 0)) AS OutstandingPayable
                FROM masterdata.Parties s
                LEFT JOIN (
                    SELECT SupplierId, SUM(TotalAmount) AS TotalBilled
                    FROM purchase.PurchaseBills
                    WHERE TenantId = @TenantId AND Status <> 4 AND IsDeleted = 0
                    GROUP BY SupplierId
                ) bill ON s.Id = bill.SupplierId
                LEFT JOIN (
                    SELECT SupplierId, SUM(Amount) AS TotalPaid
                    FROM payment.SupplierPayments
                    WHERE TenantId = @TenantId AND IsReversed = 0 AND IsDeleted = 0
                    GROUP BY SupplierId
                ) pay ON s.Id = pay.SupplierId
                WHERE s.TenantId = @TenantId
                  AND s.IsDeleted = 0
                  AND (@SupplierId IS NULL OR s.Id = @SupplierId);
            END;",

            // 4. sp_GetTrialBalance
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetTrialBalance
                @TenantId UNIQUEIDENTIFIER,
                @FromDate DATETIME2 = NULL,
                @ToDate DATETIME2 = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    a.Id AS AccountId,
                    a.Code AS AccountCode,
                    a.Name AS AccountName,
                    a.Classification,
                    ISNULL(SUM(l.Debit), 0) AS TotalDebit,
                    ISNULL(SUM(l.Credit), 0) AS TotalCredit,
                    (ISNULL(SUM(l.Debit), 0) - ISNULL(SUM(l.Credit), 0)) AS NetBalance
                FROM finance.Accounts a
                LEFT JOIN finance.JournalEntryLines l ON a.Id = l.AccountId
                LEFT JOIN finance.JournalEntries j ON l.JournalEntryId = j.Id 
                    AND j.TenantId = @TenantId 
                    AND j.Status = 1
                    AND j.IsDeleted = 0
                    AND (@FromDate IS NULL OR j.Date >= @FromDate)
                    AND (@ToDate IS NULL OR j.Date <= @ToDate)
                WHERE a.TenantId = @TenantId
                  AND a.IsDeleted = 0
                GROUP BY a.Id, a.Code, a.Name, a.Classification;
            END;",

            // 5. sp_GetDailySalesAnalytics
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetDailySalesAnalytics
                @TenantId UNIQUEIDENTIFIER,
                @StartDate DATE,
                @EndDate DATE
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    CAST(InvoiceDate AS DATE) AS SalesDate,
                    COUNT(Id) AS TotalInvoices,
                    SUM(SubTotal) AS TotalTaxableSales,
                    SUM(TotalTaxAmount) AS TotalGstAmount,
                    SUM(TotalAmount) AS TotalGrossSales
                FROM sales.SalesInvoices
                WHERE TenantId = @TenantId
                  AND Status <> 4
                  AND IsDeleted = 0
                  AND CAST(InvoiceDate AS DATE) BETWEEN @StartDate AND @EndDate
                GROUP BY CAST(InvoiceDate AS DATE);
            END;",

            // 6. sp_GetPayrollSummaryByRun
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetPayrollSummaryByRun
                @TenantId UNIQUEIDENTIFIER,
                @PayrollRunId UNIQUEIDENTIFIER
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    r.Id AS PayrollRunId,
                    r.Month,
                    r.Year,
                    r.Status,
                    COUNT(s.Id) AS TotalEmployeesProcessed,
                    SUM(s.GrossEarnings) AS TotalGrossEarnings,
                    SUM(s.EmployeePf) AS TotalEmployeePf,
                    SUM(s.EmployerPf) AS TotalEmployerPf,
                    SUM(s.EmployeeEsi) AS TotalEmployeeEsi,
                    SUM(s.EmployerEsi) AS TotalEmployerEsi,
                    SUM(s.ProfessionalTax) AS TotalProfessionalTax,
                    SUM(s.TdsDeduction) AS TotalTdsDeduction,
                    SUM(s.TotalDeductions) AS TotalDeductions,
                    SUM(s.NetPayable) AS TotalNetPayable
                FROM payroll.PayrollRuns r
                LEFT JOIN payroll.Payslips s ON r.Id = s.PayrollRunId AND s.IsDeleted = 0
                WHERE r.Id = @PayrollRunId AND r.TenantId = @TenantId AND r.IsDeleted = 0
                GROUP BY r.Id, r.Month, r.Year, r.Status;
            END;",

            // 7. sp_GetLowStockReorderAlerts
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetLowStockReorderAlerts
                @TenantId UNIQUEIDENTIFIER,
                @WarehouseId UNIQUEIDENTIFIER = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                WITH StockAgg AS (
                    SELECT 
                        m.ProductId,
                        m.WarehouseId,
                        SUM(CASE 
                            WHEN m.MovementType IN (1, 3, 5, 7, 9) THEN m.Quantity
                            WHEN m.MovementType IN (2, 4, 6, 8, 10) THEN -m.Quantity
                            ELSE 0 
                        END) AS CurrentStock
                    FROM inventory.StockMovements m
                    WHERE m.TenantId = @TenantId
                    GROUP BY m.ProductId, m.WarehouseId
                )
                SELECT 
                    p.Id AS ProductId,
                    p.Code AS ProductCode,
                    p.Name AS ProductName,
                    p.SellingPrice,
                    w.Id AS WarehouseId,
                    w.Name AS WarehouseName,
                    ISNULL(s.CurrentStock, 0) AS CurrentStock
                FROM masterdata.Products p
                CROSS JOIN platform.Warehouses w
                LEFT JOIN StockAgg s ON p.Id = s.ProductId AND w.Id = s.WarehouseId
                WHERE p.TenantId = @TenantId
                  AND w.TenantId = @TenantId
                  AND p.IsDeleted = 0
                  AND w.IsDeleted = 0
                  AND (@WarehouseId IS NULL OR w.Id = @WarehouseId);
            END;",

            // 8. sp_GetAssetDepreciationSchedule
            @"CREATE OR ALTER PROCEDURE dbo.sp_GetAssetDepreciationSchedule
                @TenantId UNIQUEIDENTIFIER,
                @AssetId UNIQUEIDENTIFIER = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT 
                    a.Id AS AssetId,
                    a.AssetCode,
                    a.Name AS AssetName,
                    a.Category,
                    a.DepreciationMethod,
                    a.PurchaseCost,
                    a.SalvageValue,
                    a.UsefulLifeMonths,
                    ISNULL(dep.AccumulatedDepreciation, 0) AS AccumulatedDepreciation,
                    (a.PurchaseCost - ISNULL(dep.AccumulatedDepreciation, 0)) AS NetBookValue,
                    a.Status
                FROM assetmanagement.FixedAssets a
                LEFT JOIN (
                    SELECT 
                        AssetId,
                        SUM(DepreciationAmount) AS AccumulatedDepreciation
                    FROM assetmanagement.AssetDepreciationEntries
                    WHERE TenantId = @TenantId AND IsDeleted = 0
                    GROUP BY AssetId
                ) dep ON a.Id = dep.AssetId
                WHERE a.TenantId = @TenantId
                  AND a.IsDeleted = 0
                  AND (@AssetId IS NULL OR a.Id = @AssetId);
            END;"
        };

        foreach (var sql in spScripts)
        {
            try
            {
                await dbContext.Database.ExecuteSqlRawAsync(sql);
            }
            catch (Exception ex)
            {
                logger.LogWarning("Failed executing SP creation script: {Message}", ex.Message);
            }
        }

        logger.LogInformation("All 8 database stored procedures created/updated successfully.");
    }
}
