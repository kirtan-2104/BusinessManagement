using BusinessManagement.Platform.Ai.Services;
using BusinessManagement.Platform.Ai.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Ai;

public static class AiPlatformExtensions
{
    public static IServiceCollection AddAiPlatform(this IServiceCollection services)
    {
        // LLM Provider
        services.AddScoped<ILlmProvider, SemanticIntentLlmProvider>();

        // Authorized Tools (Rule 20)
        services.AddScoped<IAiTool, StockInventoryTool>();
        services.AddScoped<IAiTool, SalesPerformanceTool>();
        services.AddScoped<IAiTool, ProcurementPayablesTool>();
        services.AddScoped<IAiTool, FinancialOverviewTool>();
        services.AddScoped<IAiTool, TaxComplianceTool>();
        services.AddScoped<IAiTool, WorkflowStatusTool>();

        // AI Assistant Core Service
        services.AddScoped<IAiAssistantService, AiAssistantService>();

        return services;
    }
}
