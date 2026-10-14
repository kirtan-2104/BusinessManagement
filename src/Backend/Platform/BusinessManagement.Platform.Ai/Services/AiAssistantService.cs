using System.Diagnostics;
using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Ai.Tools;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.Extensions.Logging;

namespace BusinessManagement.Platform.Ai.Services;

public interface IAiAssistantService
{
    Task<AiChatResponse> ChatAsync(AiChatRequest request, CancellationToken cancellationToken = default);
    Task<List<AiToolMetadataDto>> GetAvailableToolsAsync(CancellationToken cancellationToken = default);
    Task<List<AiSuggestionDto>> GetQuickSuggestionsAsync(string? category = null, CancellationToken cancellationToken = default);
}

public class AiAssistantService : IAiAssistantService
{
    private readonly IEnumerable<IAiTool> _tools;
    private readonly ILlmProvider _llmProvider;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IAuditService _auditService;
    private readonly ILogger<AiAssistantService> _logger;

    public AiAssistantService(
        IEnumerable<IAiTool> tools,
        ILlmProvider llmProvider,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IAuditService auditService,
        ILogger<AiAssistantService> logger)
    {
        _tools = tools;
        _llmProvider = llmProvider;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AiChatResponse> ChatAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        var totalSw = Stopwatch.StartNew();

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return new AiChatResponse(
                "Please ask a question about your business operations, inventory, sales, financials, or taxes.",
                new(),
                new(),
                _llmProvider.GenerateSuggestions(string.Empty, new()),
                totalSw.ElapsedMilliseconds,
                DateTime.UtcNow
            );
        }

        // 1. Determine execution plan via LLM/Semantic Parser
        var plan = await _llmProvider.DetermineActionAsync(request.Message, _tools, cancellationToken);

        // If plan has immediate response and no tools needed
        if (plan.ToolCalls.Count == 0 && !string.IsNullOrEmpty(plan.ImmediateResponse))
        {
            totalSw.Stop();
            return new AiChatResponse(
                plan.ImmediateResponse,
                new(),
                new(),
                _llmProvider.GenerateSuggestions(request.Message, new()),
                totalSw.ElapsedMilliseconds,
                DateTime.UtcNow
            );
        }

        var toolMap = _tools.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
        var executions = new List<AiToolExecutionDto>();
        var resultsForSynthesis = new List<(string ToolName, AiToolResult Result)>();
        var dataCards = new List<AiDataCardDto>();
        var executedToolNames = new List<string>();

        // 2. Execute authorized tools under strict tenant & permission validation
        foreach (var call in plan.ToolCalls)
        {
            if (!toolMap.TryGetValue(call.ToolName, out var tool))
                continue;

            var toolSw = Stopwatch.StartNew();

            // Permission check (Rule 20)
            if (!string.IsNullOrEmpty(tool.RequiredPermission) && !_currentUserContext.HasPermission(tool.RequiredPermission))
            {
                toolSw.Stop();
                var deniedMsg = $"Access to {tool.Name} is restricted. You require permission '{tool.RequiredPermission}'.";
                executions.Add(new AiToolExecutionDto(
                    tool.Name,
                    call.Arguments,
                    false,
                    deniedMsg,
                    toolSw.ElapsedMilliseconds
                ));
                resultsForSynthesis.Add((tool.Name, new AiToolResult(false, deniedMsg)));
                continue;
            }

            try
            {
                var result = await tool.ExecuteAsync(call.Arguments, cancellationToken);
                toolSw.Stop();

                executions.Add(new AiToolExecutionDto(
                    tool.Name,
                    call.Arguments,
                    result.Success,
                    result.Message,
                    toolSw.ElapsedMilliseconds
                ));

                resultsForSynthesis.Add((tool.Name, result));
                executedToolNames.Add(tool.Name);

                if (result.DataCard != null)
                {
                    dataCards.Add(result.DataCard);
                }
            }
            catch (Exception ex)
            {
                toolSw.Stop();
                _logger.LogError(ex, "Error executing AI tool {ToolName} for prompt '{Prompt}'", tool.Name, request.Message);
                var errorMsg = $"Error executing operational query: {ex.Message}";
                executions.Add(new AiToolExecutionDto(
                    tool.Name,
                    call.Arguments,
                    false,
                    errorMsg,
                    toolSw.ElapsedMilliseconds
                ));
                resultsForSynthesis.Add((tool.Name, new AiToolResult(false, errorMsg)));
            }
        }

        // 3. Synthesize natural language answer
        var synthesizedText = await _llmProvider.SynthesizeResponseAsync(request.Message, resultsForSynthesis, cancellationToken);
        totalSw.Stop();

        // 4. Audit Interaction (Rule 20 / AI-04)
        try
        {
            await _auditService.LogAsync(
                action: "AI_QUERY",
                entityName: "AiAssistant",
                entityId: Guid.NewGuid().ToString(),
                oldValues: null,
                newValues: new
                {
                    Prompt = request.Message,
                    ToolsExecuted = executedToolNames,
                    ExecutionDurationMs = totalSw.ElapsedMilliseconds,
                    CardsCount = dataCards.Count
                },
                ipAddress: null,
                ct: cancellationToken
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write AI interaction audit log.");
        }

        // 5. Generate follow-up suggestions
        var suggestions = _llmProvider.GenerateSuggestions(request.Message, executedToolNames);

        return new AiChatResponse(
            synthesizedText,
            executions,
            dataCards,
            suggestions,
            totalSw.ElapsedMilliseconds,
            DateTime.UtcNow
        );
    }

    public Task<List<AiToolMetadataDto>> GetAvailableToolsAsync(CancellationToken cancellationToken = default)
    {
        var result = _tools.Select(t => new AiToolMetadataDto(
            t.Name,
            t.Description,
            t.RequiredPermission,
            string.IsNullOrEmpty(t.RequiredPermission) || _currentUserContext.HasPermission(t.RequiredPermission),
            t.ParameterDescriptions
        )).ToList();

        return Task.FromResult(result);
    }

    public Task<List<AiSuggestionDto>> GetQuickSuggestionsAsync(string? category = null, CancellationToken cancellationToken = default)
    {
        var suggestions = _llmProvider.GenerateSuggestions(string.Empty, new());
        if (!string.IsNullOrEmpty(category))
        {
            suggestions = suggestions.Where(s => s.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return Task.FromResult(suggestions);
    }
}
