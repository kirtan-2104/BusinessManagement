using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class AuditAndSoftDeleteTests
{
    [Fact]
    public async Task SoftDelete_WhenRemoved_ShouldConvertDeleteToSoftDeleteAndFilterAutomatically()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext { Email = "operator@business.com" };

        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var productId = Guid.NewGuid();

        // 1. Create and save product
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var product = new Product(productId, tenantId, "POLY-001", "Polypropylene Granules", "KG", 90m, 95m);
            context.Products.Add(product);
            await context.SaveChangesAsync();
        }

        // 2. Delete product
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var product = await context.Products.FindAsync(productId);
            product.Should().NotBeNull();

            context.Products.Remove(product!);
            await context.SaveChangesAsync();
        }

        // 3. Query normally: should be filtered out
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var product = await context.Products.FirstOrDefaultAsync(p => p.Id == productId);
            product.Should().BeNull();
        }

        // 4. Query with IgnoreQueryFilters: should exist and be marked deleted
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var product = await context.Products
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.Id == productId);

            product.Should().NotBeNull();
            product!.IsDeleted.Should().BeTrue();
            product.DeletedAt.Should().NotBeNull();
            product.DeletedBy.Should().Be("operator@business.com");
        }
    }

    [Fact]
    public async Task AuditInterceptor_WhenEntitySavedAndUpdated_ShouldSetUtcTimestampsAndUser()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext { Email = "creator@business.com" };

        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var categoryId = Guid.NewGuid();
        DateTime originalCreatedAt;

        // 1. Create entity
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var category = new ProductCategory(categoryId, tenantId, "RAW", "Raw Materials");
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            category.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
            category.CreatedBy.Should().Be("creator@business.com");
            category.UpdatedAt.Should().BeNull();

            originalCreatedAt = category.CreatedAt;
        }

        // 2. Update entity with a different user
        userContext.Email = "updater@business.com";
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var category = await context.Categories.FindAsync(categoryId);
            category.Should().NotBeNull();

            category!.Update("Raw Materials & Polymers", null);
            await context.SaveChangesAsync();
        }

        // 3. Verify audit fields on re-read
        using (var context = new MasterDataDbContext(options, tenantContext, userContext))
        {
            var category = await context.Categories.FindAsync(categoryId);
            category.Should().NotBeNull();

            category!.CreatedAt.Should().Be(originalCreatedAt);
            category.CreatedBy.Should().Be("creator@business.com");
            category.UpdatedAt.Should().NotBeNull();
            category.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
            category.UpdatedBy.Should().Be("updater@business.com");
        }
    }
}
