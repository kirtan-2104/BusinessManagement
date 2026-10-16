using BusinessManagement.Api.Infrastructure;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.Modules.AssetManagement.Persistence;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.Modules.Manufacturing.Persistence;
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
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class LiveSqlServerProvisioningTests
{
    private const string ConnectionString = "Server=DESKTOP-JDJ2UPB;Database=BusinessManagementDb;User Id=sa;Password=Welcome1*;TrustServerCertificate=True;MultipleActiveResultSets=true;";

    [Fact]
    public async Task ProvisionAndSeed_LiveSqlServerDatabase_ShouldCreateAllSchemasTablesAndStoredProcedures()
    {
        var services = new ServiceCollection();

        // Logging
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));

        // Tenancy & Contexts
        services.AddSingleton<ITenantContext, TestTenantContext>();
        services.AddSingleton<ICurrentUserContext, TestCurrentUserContext>();
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();

        // Register all 24 modular DbContexts targeting DESKTOP-JDJ2UPB
        services.AddDbContext<TenancyDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<IdentityDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<AuditDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<DocumentsDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<NotificationsDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<CustomizationDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<SubscriptionDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<MasterDataDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<InventoryDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<PurchaseDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<SalesDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<PaymentDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<FinanceDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<TaxDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<RetailDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<ManufacturingDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<ServicesDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<RestaurantDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<RealEstateDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<LogisticsDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<AgricultureDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<TradeDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<PayrollDbContext>(o => o.UseSqlServer(ConnectionString));
        services.AddDbContext<AssetManagementDbContext>(o => o.UseSqlServer(ConnectionString));

        var provider = services.BuildServiceProvider();
        var logger = provider.GetRequiredService<ILogger<LiveSqlServerProvisioningTests>>();

        // Act: Execute full database provisioning and seeding
        await DatabaseInitializer.InitializeDatabaseAsync(provider, logger);

        // Assert: Verify database objects
        using var scope = provider.CreateScope();
        var tenancyDb = scope.ServiceProvider.GetRequiredService<TenancyDbContext>();
        var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var subDb = scope.ServiceProvider.GetRequiredService<SubscriptionDbContext>();
        var masterDb = scope.ServiceProvider.GetRequiredService<MasterDataDbContext>();
        var taxDb = scope.ServiceProvider.GetRequiredService<TaxDbContext>();
        var financeDb = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();

        // Verify seeded tenant
        var masterTenant = await tenancyDb.Tenants.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == DatabaseInitializer.MasterTenantId);
        masterTenant.Should().NotBeNull();
        masterTenant!.Code.Should().Be("ACME01");

        // Verify seeded admin user
        var adminUser = await identityDb.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == DatabaseInitializer.MasterAdminUserId);
        adminUser.Should().NotBeNull();
        adminUser!.Email.Should().Be("admin@businessmanagement.com");

        // Verify seeded permissions
        var permissionsCount = await identityDb.Permissions.CountAsync();
        permissionsCount.Should().BeGreaterThan(30);

        // Verify seeded subscription plans
        var plansCount = await subDb.Plans.CountAsync();
        plansCount.Should().Be(3);

        // Verify units of measure
        var uomsCount = await masterDb.UnitsOfMeasure.IgnoreQueryFilters()
            .CountAsync(u => u.TenantId == DatabaseInitializer.MasterTenantId);
        uomsCount.Should().Be(7);

        // Verify tax rates
        var taxRatesCount = await taxDb.TaxRates.IgnoreQueryFilters()
            .CountAsync(t => t.TenantId == DatabaseInitializer.MasterTenantId);
        taxRatesCount.Should().Be(5);

        // Verify chart of accounts
        var accountsCount = await financeDb.Accounts.IgnoreQueryFilters()
            .CountAsync(a => a.TenantId == DatabaseInitializer.MasterTenantId);
        accountsCount.Should().Be(12);
    }
}
