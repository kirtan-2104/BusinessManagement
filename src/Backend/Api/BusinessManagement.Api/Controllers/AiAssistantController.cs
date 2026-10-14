using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Ai.Services;
using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/ai-assistant")]
public class AiAssistantController : ControllerBase
{
    private readonly IAiAssistantService _aiAssistantService;
    private readonly IAuditService _auditService;

    public AiAssistantController(
        IAiAssistantService aiAssistantService,
        IAuditService auditService)
    {
        _aiAssistantService = aiAssistantService;
        _auditService = auditService;
    }

    [HttpPost("chat")]
    [ProducesResponseType(typeof(ApiResponse<AiChatResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Chat([FromBody] AiChatRequest request, CancellationToken cancellationToken)
    {
        var response = await _aiAssistantService.ChatAsync(request, cancellationToken);
        return Ok(ApiResponse<AiChatResponse>.SuccessResponse(response));
    }

    [HttpGet("tools")]
    [ProducesResponseType(typeof(ApiResponse<List<AiToolMetadataDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTools(CancellationToken cancellationToken)
    {
        var tools = await _aiAssistantService.GetAvailableToolsAsync(cancellationToken);
        return Ok(ApiResponse<List<AiToolMetadataDto>>.SuccessResponse(tools));
    }

    [HttpGet("suggestions")]
    [ProducesResponseType(typeof(ApiResponse<List<AiSuggestionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSuggestions([FromQuery] string? category, CancellationToken cancellationToken)
    {
        var suggestions = await _aiAssistantService.GetQuickSuggestionsAsync(category, cancellationToken);
        return Ok(ApiResponse<List<AiSuggestionDto>>.SuccessResponse(suggestions));
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInteractionHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var filter = new AuditLogFilterDto
        {
            EntityName = "AiAssistant",
            Action = "AI_QUERY",
            Page = page,
            PageSize = pageSize
        };

        var logs = await _auditService.GetLogsAsync(filter, cancellationToken);
        return Ok(ApiResponse<PagedResult<AuditLogDto>>.SuccessResponse(logs));
    }
}
