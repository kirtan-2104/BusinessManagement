using BusinessManagement.Platform.Ai.DTOs;

namespace BusinessManagement.Platform.Ai.Tools;

public record AiToolResult(
    bool Success,
    string Message,
    object? RawData = null,
    AiDataCardDto? DataCard = null
);

public interface IAiTool
{
    string Name { get; }
    string Description { get; }
    string? RequiredPermission { get; }
    Dictionary<string, string> ParameterDescriptions { get; }

    Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default);
}
