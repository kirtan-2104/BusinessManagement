using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Ai.Tools;

namespace BusinessManagement.Platform.Ai.Services;

public record LlmToolCallDecision(
    string ToolName,
    Dictionary<string, object?> Arguments
);

public record LlmPlan(
    List<LlmToolCallDecision> ToolCalls,
    string? ImmediateResponse
);

public interface ILlmProvider
{
    Task<LlmPlan> DetermineActionAsync(string userMessage, IEnumerable<IAiTool> availableTools, CancellationToken cancellationToken = default);

    Task<string> SynthesizeResponseAsync(
        string userMessage,
        List<(string ToolName, AiToolResult Result)> toolResults,
        CancellationToken cancellationToken = default);

    List<AiSuggestionDto> GenerateSuggestions(string userMessage, List<string> executedTools);
}
