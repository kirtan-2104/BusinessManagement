using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class AuditServiceUnitTests
{
    private class DummyTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; } = Guid.NewGuid();
        public string TenantCode => "TENANT1";
        public string TenantName => "Tenant One";
        public BusinessType BusinessType => BusinessType.Trading;
        public string CurrencyCode => "INR";
        public bool IsActive => true;
        public bool IsModuleActive(string moduleCode) => true;
    }

    private class DummyCurrentUserContext : ICurrentUserContext
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public string? Email => "auditor@domain.com";
        public string? FullName => "Auditor User";
        public IReadOnlyList<string> Roles => ["Admin"];
        public IReadOnlyList<string> Permissions => ["AUDIT_VIEW"];
        public IReadOnlyList<Guid> BranchIds => [];
        public IReadOnlyList<Guid> WarehouseIds => [];
        public bool IsAuthenticated => true;
        public bool HasPermission(string permission) => true;
        public bool HasRole(string role) => true;
        public bool HasBranchAccess(Guid branchId) => true;
        public bool HasWarehouseAccess(Guid warehouseId) => true;
    }

    [Fact]
    public async Task LogAsync_RecordsAuditLog_SuccessfullyRetrievableViaFilter()
    {
        // Arrange
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();

        var dbOptions = new DbContextOptionsBuilder<AuditDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new AuditDbContext(dbOptions, tenantContext, userContext);
        var auditService = new AuditService(dbContext, tenantContext, userContext);

        // Act
        await auditService.LogAsync(
            action: "UPDATE",
            entityName: "SalesInvoice",
            entityId: "INV-1001",
            oldValues: new { Status = "Draft", Amount = 100 },
            newValues: new { Status = "Posted", Amount = 100 },
            ipAddress: "127.0.0.1");

        // Assert
        var filter = new AuditLogFilterDto
        {
            EntityName = "SalesInvoice",
            Action = "UPDATE",
            Page = 1,
            PageSize = 10
        };

        var result = await auditService.GetLogsAsync(filter);

        result.Should().NotBeNull();
        result.TotalCount.Should().Be(1);
        result.Items.Should().HaveCount(1);

        var log = result.Items[0];
        log.Action.Should().Be("UPDATE");
        log.EntityName.Should().Be("SalesInvoice");
        log.EntityId.Should().Be("INV-1001");
        log.OldValuesJson.Should().Contain("Draft");
        log.NewValuesJson.Should().Contain("Posted");
    }

    [Fact]
    public async Task GetLogsAsync_FiltersByActionAndEntityName()
    {
        // Arrange
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();

        var dbOptions = new DbContextOptionsBuilder<AuditDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new AuditDbContext(dbOptions, tenantContext, userContext);
        var auditService = new AuditService(dbContext, tenantContext, userContext);

        await auditService.LogAsync("CREATE", "Product", "PROD-1", null, new { Name = "Item A" });
        await auditService.LogAsync("UPDATE", "Product", "PROD-1", new { Name = "Item A" }, new { Name = "Item B" });
        await auditService.LogAsync("CREATE", "Customer", "CUST-1", null, new { Name = "Cust A" });

        // Act
        var productUpdateLogs = await auditService.GetLogsAsync(new AuditLogFilterDto
        {
            EntityName = "Product",
            Action = "UPDATE"
        });

        // Assert
        productUpdateLogs.TotalCount.Should().Be(1);
        productUpdateLogs.Items[0].EntityId.Should().Be("PROD-1");
    }
}
