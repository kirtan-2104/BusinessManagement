namespace BusinessManagement.Platform.Ai.DTOs;

public record AiChatMessage(
    string Role, // "user", "assistant", "system", "tool"
    string Content,
    DateTime Timestamp,
    List<AiToolExecutionDto>? ToolCalls = null,
    List<AiDataCardDto>? DataCards = null
);

public record AiToolExecutionDto(
    string ToolName,
    Dictionary<string, object?> Arguments,
    bool Success,
    string? ResultSummary,
    long ExecutionDurationMs
);

public record AiDataCardDto(
    string CardType, // "KpiSummary", "Table", "AlertList", "MetricsGrid"
    string Title,
    string? Subtitle,
    object Data
);

public record AiSuggestionDto(
    string Label,
    string Prompt,
    string Category
);

public record AiChatRequest(
    string Message,
    List<AiChatMessage>? History = null,
    string? ModuleContext = null
);

public record AiChatResponse(
    string Message,
    List<AiToolExecutionDto> ToolExecutions,
    List<AiDataCardDto> DataCards,
    List<AiSuggestionDto> Suggestions,
    long ExecutionTimeMs,
    DateTime Timestamp
);

public record AiToolMetadataDto(
    string Name,
    string Description,
    string? RequiredPermission,
    bool IsAuthorized,
    Dictionary<string, string> Parameters
);
