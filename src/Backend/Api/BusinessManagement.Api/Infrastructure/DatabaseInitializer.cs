using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Api.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            logger.LogInformation("Verifying and initializing database contexts...");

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

            // Ensure relational schema exists
            await tenancyDb.Database.EnsureCreatedAsync();
            await identityDb.Database.EnsureCreatedAsync();
            await auditDb.Database.EnsureCreatedAsync();
            await masterDb.Database.EnsureCreatedAsync();
            await invDb.Database.EnsureCreatedAsync();
            await purchDb.Database.EnsureCreatedAsync();
            await salesDb.Database.EnsureCreatedAsync();
            await payDb.Database.EnsureCreatedAsync();
            await financeDb.Database.EnsureCreatedAsync();
            await taxDb.Database.EnsureCreatedAsync();
            await docsDb.Database.EnsureCreatedAsync();
            await notifDb.Database.EnsureCreatedAsync();
            await customizationDb.Database.EnsureCreatedAsync();

            // Seed standard permissions if empty
            if (!await identityDb.Permissions.AnyAsync())
            {
                logger.LogInformation("Seeding system permissions catalog...");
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
                    new(Guid.NewGuid(), "REPORT_FINANCIAL", "Access ledger statements and tax reports", "Reporting")
                };

                await identityDb.Permissions.AddRangeAsync(permissions);
                await identityDb.SaveChangesAsync();
                logger.LogInformation("Standard permissions seeded successfully ({Count} permissions).", permissions.Count);
            }

            logger.LogInformation("Database initialization complete.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while initializing database schemas.");
        }
    }
}
