using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Ai.Services;
using BusinessManagement.Platform.Ai.Tools;
using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class AiAssistantUnitTests
{
    private readonly SemanticIntentLlmProvider _llmProvider = new();

    private class MockUserContext : ICurrentUserContext
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public string? Email => "ai.user@enterprise.com";
        public string? FullName => "AI Test User";
        public IReadOnlyList<string> Roles => ["User"];
        public List<string> GrantedPermissions { get; } = [];
        public IReadOnlyList<string> Permissions => GrantedPermissions;
        public IReadOnlyList<Guid> BranchIds => [];
        public IReadOnlyList<Guid> WarehouseIds => [];

        public bool IsAuthenticated => true;
        public bool HasPermission(string permission) => GrantedPermissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
        public bool HasRole(string role) => false;
        public bool HasBranchAccess(Guid branchId) => true;
        public bool HasWarehouseAccess(Guid warehouseId) => true;
    }

    private class MockTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; } = Guid.NewGuid();
        public string TenantCode => "TENANT-AI";
        public string TenantName => "AI Enterprise";
        public BusinessType BusinessType => BusinessType.Trading;
        public string CurrencyCode => "INR";
        public bool IsActive => true;
        public bool IsModuleActive(string moduleCode) => true;
    }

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

    private class DummyTool : IAiTool
    {
        public string Name { get; }
        public string Description { get; }
        public string? RequiredPermission { get; }
        public Dictionary<string, string> ParameterDescriptions => new();
        public bool WasExecuted { get; private set; }

        public DummyTool(string name, string description, string? requiredPermission = null)
        {
            Name = name;
            Description = description;
            RequiredPermission = requiredPermission;
        }

        public Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default)
        {
            WasExecuted = true;
            return Task.FromResult(new AiToolResult(
                true,
                $"Successfully executed {Name}",
                new { count = 42 },
                new AiDataCardDto("KpiSummary", $"{Name} Summary", "Mock Subtitle", new { value = 100 })
            ));
        }
    }

    [Fact]
    public async Task SemanticIntent_MatchesInventoryQueries()
    {
        var tools = new List<IAiTool>
        {
            new DummyTool("query_stock_inventory", "Inventory tool")
        };

        var plan = await _llmProvider.DetermineActionAsync("Show me low stock items in the warehouse", tools);

        Assert.Single(plan.ToolCalls);
        Assert.Equal("query_stock_inventory", plan.ToolCalls[0].ToolName);
        Assert.True(plan.ToolCalls[0].Arguments.ContainsKey("lowStockOnly"));
        Assert.Equal(true, plan.ToolCalls[0].Arguments["lowStockOnly"]);
    }

    [Fact]
    public async Task SemanticIntent_MatchesSalesAndExtractsDays()
    {
        var tools = new List<IAiTool>
        {
            new DummyTool("query_sales_performance", "Sales tool")
        };

        var plan = await _llmProvider.DetermineActionAsync("What is our total sales revenue for the past 90 days?", tools);

        Assert.Single(plan.ToolCalls);
        Assert.Equal("query_sales_performance", plan.ToolCalls[0].ToolName);
        Assert.Equal(90, plan.ToolCalls[0].Arguments["days"]);
    }

    [Fact]
    public async Task SemanticIntent_MatchesProcurementUnpaidLiabilities()
    {
        var tools = new List<IAiTool>
        {
            new DummyTool("query_procurement_payables", "Procurement tool")
        };

        var plan = await _llmProvider.DetermineActionAsync("Show unpaid purchase bills due to suppliers", tools);

        Assert.Single(plan.ToolCalls);
        Assert.Equal("query_procurement_payables", plan.ToolCalls[0].ToolName);
        Assert.True(plan.ToolCalls[0].Arguments.ContainsKey("unpaidOnly"));
    }

    [Fact]
    public async Task SemanticIntent_MatchesFinancialOverview()
    {
        var tools = new List<IAiTool>
        {
            new DummyTool("query_financial_overview", "Finance tool")
        };

        var plan = await _llmProvider.DetermineActionAsync("Show net operating profit and liquid bank balance", tools);

        Assert.Single(plan.ToolCalls);
        Assert.Equal("query_financial_overview", plan.ToolCalls[0].ToolName);
    }

    [Fact]
    public async Task SemanticIntent_MatchesGstTaxCompliance()
    {
        var tools = new List<IAiTool>
        {
            new DummyTool("query_tax_compliance", "Tax tool")
        };

        var plan = await _llmProvider.DetermineActionAsync("Calculate our net GST tax liability and ITC credits", tools);

        Assert.Single(plan.ToolCalls);
        Assert.Equal("query_tax_compliance", plan.ToolCalls[0].ToolName);
    }

    [Fact]
    public async Task SemanticIntent_MatchesWorkflowApprovals()
    {
        var tools = new List<IAiTool>
        {
            new DummyTool("query_workflow_approvals", "Workflow tool")
        };

        var plan = await _llmProvider.DetermineActionAsync("Are there any pending approval requests in the workflow queue?", tools);

        Assert.Single(plan.ToolCalls);
        Assert.Equal("query_workflow_approvals", plan.ToolCalls[0].ToolName);
    }

    [Fact]
    public async Task SemanticIntent_UnrecognizedQuery_ReturnsHelpfulImmediateMessage()
    {
        var tools = new List<IAiTool>();
        var plan = await _llmProvider.DetermineActionAsync("hello what can you do?", tools);

        Assert.Empty(plan.ToolCalls);
        Assert.NotNull(plan.ImmediateResponse);
        Assert.Contains("AI Business Assistant", plan.ImmediateResponse);
    }

    [Fact]
    public async Task AssistantService_EnforcesRule20_DeniesUnauthorizedTool()
    {
        var userCtx = new MockUserContext(); // No permissions
        var tenantCtx = new MockTenantContext();
        var audit = new MockAuditService();
        var restrictedTool = new DummyTool("query_sales_performance", "Sales tool", "SALES_VIEW");

        var service = new AiAssistantService(
            new[] { restrictedTool },
            _llmProvider,
            tenantCtx,
            userCtx,
            audit,
            NullLogger<AiAssistantService>.Instance
        );

        var response = await service.ChatAsync(new AiChatRequest("Show sales performance"));

        Assert.Single(response.ToolExecutions);
        Assert.False(response.ToolExecutions[0].Success);
        Assert.Contains("restricted", response.ToolExecutions[0].ResultSummary, StringComparison.OrdinalIgnoreCase);
        Assert.False(restrictedTool.WasExecuted);
    }

    [Fact]
    public async Task AssistantService_ExecutesAuthorizedTool_AndAuditsInteraction()
    {
        var userCtx = new MockUserContext();
        userCtx.GrantedPermissions.Add("SALES_VIEW");
        var tenantCtx = new MockTenantContext();
        var audit = new MockAuditService();
        var authorizedTool = new DummyTool("query_sales_performance", "Sales tool", "SALES_VIEW");

        var service = new AiAssistantService(
            new[] { authorizedTool },
            _llmProvider,
            tenantCtx,
            userCtx,
            audit,
            NullLogger<AiAssistantService>.Instance
        );

        var response = await service.ChatAsync(new AiChatRequest("Show sales performance"));

        Assert.Single(response.ToolExecutions);
        Assert.True(response.ToolExecutions[0].Success);
        Assert.True(authorizedTool.WasExecuted);
        Assert.Single(response.DataCards);
        Assert.NotEmpty(response.Suggestions);

        // Verify Rule 20 / AI-04 audit log was generated
        Assert.Single(audit.LoggedEvents);
        Assert.Equal("AI_QUERY", audit.LoggedEvents[0].Action);
        Assert.Equal("AiAssistant", audit.LoggedEvents[0].EntityName);
    }

    [Fact]
    public async Task AssistantService_ReturnsAvailableToolsWithCallerAuthorizationStatus()
    {
        var userCtx = new MockUserContext();
        userCtx.GrantedPermissions.Add("INVENTORY_VIEW");
        var tenantCtx = new MockTenantContext();
        var audit = new MockAuditService();

        var tools = new List<IAiTool>
        {
            new DummyTool("query_stock_inventory", "Inventory", "INVENTORY_VIEW"),
            new DummyTool("query_sales_performance", "Sales", "SALES_VIEW")
        };

        var service = new AiAssistantService(
            tools,
            _llmProvider,
            tenantCtx,
            userCtx,
            audit,
            NullLogger<AiAssistantService>.Instance
        );

        var availableTools = await service.GetAvailableToolsAsync();

        Assert.Equal(2, availableTools.Count);
        var invTool = availableTools.First(t => t.Name == "query_stock_inventory");
        var salesTool = availableTools.First(t => t.Name == "query_sales_performance");

        Assert.True(invTool.IsAuthorized);
        Assert.False(salesTool.IsAuthorized);
    }
}
