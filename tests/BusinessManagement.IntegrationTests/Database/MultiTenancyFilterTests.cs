using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class MultiTenancyFilterTests
{
    [Fact]
    public async Task Query_WhenFilteredByTenant_ShouldStrictlyIsolateDataBetweenTenants()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenant1Id = Guid.NewGuid();
        var tenant2Id = Guid.NewGuid();

        var tenantContext = new TestTenantContext { TenantId = tenant1Id };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        // Seed data for Tenant 1 and Tenant 2 using unfiltered context
        using (var seedContext = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var productTenant1 = new Product(
                Guid.NewGuid(), tenant1Id, "HDPE-001", "HDPE Blow Grade", "KG", 85.50m, 92.00m);
            var productTenant2 = new Product(
                Guid.NewGuid(), tenant2Id, "PP-002", "PP Injection Grade", "KG", 80.00m, 88.50m);

            seedContext.Products.AddRange(productTenant1, productTenant2);
            await seedContext.SaveChangesAsync();
        }

        // Act & Assert 1: Context scoped to Tenant 1
        tenantContext.TenantId = tenant1Id;
        using (var contextTenant1 = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var products = await contextTenant1.Products.ToListAsync();

            products.Should().HaveCount(1);
            products[0].Code.Should().Be("HDPE-001");
            products[0].TenantId.Should().Be(tenant1Id);
        }

        // Act & Assert 2: Context scoped to Tenant 2
        tenantContext.TenantId = tenant2Id;
        using (var contextTenant2 = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var products = await contextTenant2.Products.ToListAsync();

            products.Should().HaveCount(1);
            products[0].Code.Should().Be("PP-002");
            products[0].TenantId.Should().Be(tenant2Id);
        }
    }

    [Fact]
    public async Task Query_WhenPartyFilteredByTenant_ShouldIsolateCustomersAndSuppliers()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenant1Id = Guid.NewGuid();
        var tenant2Id = Guid.NewGuid();

        var tenantContext = new TestTenantContext { TenantId = tenant1Id };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        using (var seedContext = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var customerTenant1 = new Party(
                Guid.NewGuid(), tenant1Id, "CUST-001", "Alpha Polymers", PartyType.Customer);
            var customerTenant2 = new Party(
                Guid.NewGuid(), tenant2Id, "CUST-002", "Beta Plastics", PartyType.Customer);

            seedContext.Parties.AddRange(customerTenant1, customerTenant2);
            await seedContext.SaveChangesAsync();
        }

        // Query as Tenant 1
        tenantContext.TenantId = tenant1Id;
        using (var queryContext = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var parties = await queryContext.Parties.ToListAsync();

            parties.Should().HaveCount(1);
            parties[0].Name.Should().Be("Alpha Polymers");
        }
    }
}
