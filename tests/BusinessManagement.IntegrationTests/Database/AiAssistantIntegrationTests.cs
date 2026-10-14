using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Ai.Services;
using BusinessManagement.Platform.Ai.Tools;
using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.Platform.Customization.Entities;
using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class AiAssistantIntegrationTests
{
    private class MockAuditService : IAuditService
    {
        public List<(string Action, string EntityName, object? NewValues)> LoggedEvents { get; } = new();

        public Task LogAsync(
            string action,
            string entityName,
            string entityId,
            object? oldValues = null,
            object? newValues = null,
            string? ipAddress = null,
            CancellationToken ct = default)
        {
            LoggedEvents.Add((action, entityName, newValues));
            return Task.CompletedTask;
        }

        public Task<PagedResult<AuditLogDto>> GetLogsAsync(AuditLogFilterDto filter, CancellationToken ct = default)
        {
            return Task.FromResult(new PagedResult<AuditLogDto>(new List<AuditLogDto>(), 0, 1, 10));
        }
    }

    [Fact]
    public async Task AiAssistant_StockQuery_ReturnsSeededInventory_WithDataCard()
    {
        var tenantId = Guid.NewGuid();
        var tenantCtx = new TestTenantContext { TenantId = tenantId };
        var userCtx = new TestCurrentUserContext();
        var audit = new MockAuditService();

        var dbName = Guid.NewGuid().ToString();
        var masterDataOpts = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        var inventoryOpts = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        using var masterDb = new MasterDataDbContext(masterDataOpts, tenantCtx, userCtx);
        using var invDb = new InventoryDbContext(inventoryOpts, tenantCtx, userCtx);

        // Seed product
        var product = new Product(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            code: "STEEL-PIPE-01",
            name: "Industrial Steel Pipe 2 inch",
            baseUnitCode: "PCS",
            purchasePrice: 1000m,
            sellingPrice: 1500m
        );
        masterDb.Products.Add(product);
        await masterDb.SaveChangesAsync();

        // Seed stock movement (50 pcs)
        var movement = new StockMovement(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            warehouseId: Guid.NewGuid(),
            productId: product.Id,
            movementType: MovementType.PurchaseReceipt,
            quantity: 50m,
            unitCode: "PCS",
            referenceType: "PurchaseReceipt",
            referenceId: Guid.NewGuid(),
            referenceNumber: "GRN-001",
            movementDate: DateTime.UtcNow,
            unitCost: 1000m
        );
        invDb.StockMovements.Add(movement);
        await invDb.SaveChangesAsync();

        var stockTool = new StockInventoryTool(invDb, masterDb);
        var llmProvider = new SemanticIntentLlmProvider();

        var assistantService = new AiAssistantService(
            new[] { stockTool },
            llmProvider,
            tenantCtx,
            userCtx,
            audit,
            NullLogger<AiAssistantService>.Instance
        );

        // Execute chat query
        var response = await assistantService.ChatAsync(new AiChatRequest("What is our current stock inventory level?"));

        Assert.NotEmpty(response.ToolExecutions);
        Assert.True(response.ToolExecutions[0].Success);
        Assert.Equal("query_stock_inventory", response.ToolExecutions[0].ToolName);
        Assert.Single(response.DataCards);
        Assert.Contains("Inventory & Stock Engine", response.Message);
        Assert.Equal("Inventory Stock Levels", response.DataCards[0].Title);
        Assert.Single(audit.LoggedEvents);
    }

    [Fact]
    public async Task AiAssistant_StrictMultiTenantIsolation_NeverLeaksOtherTenantData()
    {
        var dbName = Guid.NewGuid().ToString();

        var tenant1Id = Guid.NewGuid();
        var tenant2Id = Guid.NewGuid();

        var tenant1Ctx = new TestTenantContext { TenantId = tenant1Id };
        var tenant2Ctx = new TestTenantContext { TenantId = tenant2Id };
        var userCtx = new TestCurrentUserContext();
        var audit = new MockAuditService();

        var masterDataOpts = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        var inventoryOpts = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        // Seed Tenant 1 data
        using (var db1 = new MasterDataDbContext(masterDataOpts, tenant1Ctx, userCtx))
        {
            db1.Products.Add(new Product(Guid.NewGuid(), tenant1Id, "T1-SECRET-PROD", "Tenant 1 Confidential SKU", "KG", 300m, 500m));
            await db1.SaveChangesAsync();
        }

        // Seed Tenant 2 data
        using (var db2 = new MasterDataDbContext(masterDataOpts, tenant2Ctx, userCtx))
        {
            db2.Products.Add(new Product(Guid.NewGuid(), tenant2Id, "T2-OTHER-PROD", "Tenant 2 Public SKU", "KG", 200m, 300m));
            await db2.SaveChangesAsync();
        }

        // Run query as Tenant 2
        using var masterDbTenant2 = new MasterDataDbContext(masterDataOpts, tenant2Ctx, userCtx);
        using var invDbTenant2 = new InventoryDbContext(inventoryOpts, tenant2Ctx, userCtx);

        var stockTool = new StockInventoryTool(invDbTenant2, masterDbTenant2);
        var llmProvider = new SemanticIntentLlmProvider();

        var assistantService = new AiAssistantService(
            new[] { stockTool },
            llmProvider,
            tenant2Ctx,
            userCtx,
            audit,
            NullLogger<AiAssistantService>.Instance
        );

        var response = await assistantService.ChatAsync(new AiChatRequest("Show stock of T1-SECRET-PROD"));

        // Tenant 2 must NOT see Tenant 1's product
        Assert.DoesNotContain("T1-SECRET-PROD", response.Message);
        Assert.DoesNotContain("Tenant 1 Confidential SKU", response.Message);
    }

    [Fact]
    public async Task AiAssistant_WorkflowApprovalsQuery_ReturnsPendingRequests()
    {
        var tenantId = Guid.NewGuid();
        var tenantCtx = new TestTenantContext { TenantId = tenantId };
        var userCtx = new TestCurrentUserContext();
        var audit = new MockAuditService();

        var dbName = Guid.NewGuid().ToString();
        var customOpts = new DbContextOptionsBuilder<CustomizationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        using var customDb = new CustomizationDbContext(customOpts, tenantCtx, userCtx);

        // Seed approval rule & request
        var rule = new ApprovalRule(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            entityType: "SalesOrder",
            ruleName: "High Value Order",
            triggerCondition: WorkflowTriggerCondition.AmountGreaterThan,
            thresholdValue: 500000m,
            requiredApproverRole: "Manager"
        );
        customDb.ApprovalRules.Add(rule);

        var request = new ApprovalRequest(Guid.NewGuid(), tenantId, "SalesOrder", Guid.NewGuid(), rule.Id, 750000m, "sales_rep@corp.com");
        customDb.ApprovalRequests.Add(request);
        await customDb.SaveChangesAsync();

        var workflowTool = new WorkflowStatusTool(customDb);
        var llmProvider = new SemanticIntentLlmProvider();

        var assistantService = new AiAssistantService(
            new[] { workflowTool },
            llmProvider,
            tenantCtx,
            userCtx,
            audit,
            NullLogger<AiAssistantService>.Instance
        );

        var response = await assistantService.ChatAsync(new AiChatRequest("Check pending approvals in the workflow queue"));

        Assert.Single(response.ToolExecutions);
        Assert.True(response.ToolExecutions[0].Success);
        Assert.Equal("query_workflow_approvals", response.ToolExecutions[0].ToolName);
        Assert.Single(response.DataCards);
        Assert.Contains("approval request", response.Message, StringComparison.OrdinalIgnoreCase);
    }
}
