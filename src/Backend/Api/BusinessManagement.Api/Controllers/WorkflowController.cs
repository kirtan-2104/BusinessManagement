using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/workflow")]
public class WorkflowController : ControllerBase
{
    private readonly IWorkflowEngineService _workflowService;
    private readonly ICurrentUserContext _currentUser;

    public WorkflowController(IWorkflowEngineService workflowService, ICurrentUserContext currentUser)
    {
        _workflowService = workflowService;
        _currentUser = currentUser;
    }

    [HttpGet("rules")]
    [ProducesResponseType(typeof(ApiResponse<List<ApprovalRuleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRules([FromQuery] string? entityType, CancellationToken cancellationToken)
    {
        var result = await _workflowService.GetRulesAsync(entityType, cancellationToken);
        return Ok(ApiResponse<List<ApprovalRuleDto>>.SuccessResponse(result.Value!));
    }

    [HttpPost("rules")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<ApprovalRuleDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRule([FromBody] CreateApprovalRuleRequest request, CancellationToken cancellationToken)
    {
        var result = await _workflowService.CreateRuleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetRules), new { entityType = result.Value!.EntityType }, ApiResponse<ApprovalRuleDto>.SuccessResponse(result.Value!));
    }

    [HttpPut("rules/{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<ApprovalRuleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRule(Guid id, [FromBody] UpdateApprovalRuleRequest request, CancellationToken cancellationToken)
    {
        var result = await _workflowService.UpdateRuleAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<ApprovalRuleDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<ApprovalRuleDto>.SuccessResponse(result.Value!));
    }

    [HttpDelete("rules/{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteRule(Guid id, CancellationToken cancellationToken)
    {
        var result = await _workflowService.DeleteRuleAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }

    [HttpGet("pending")]
    [ProducesResponseType(typeof(ApiResponse<List<ApprovalRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingApprovals([FromQuery] string? entityType, CancellationToken cancellationToken)
    {
        var result = await _workflowService.GetPendingApprovalsAsync(entityType, cancellationToken);
        return Ok(ApiResponse<List<ApprovalRequestDto>>.SuccessResponse(result.Value!));
    }

    [HttpGet("requests/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ApprovalRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApprovalRequest(Guid id, CancellationToken cancellationToken)
    {
        var result = await _workflowService.GetApprovalRequestAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<ApprovalRequestDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<ApprovalRequestDto>.SuccessResponse(result.Value!));
    }

    [HttpPost("requests/{id:guid}/review")]
    [ProducesResponseType(typeof(ApiResponse<ApprovalRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewApproval(Guid id, [FromBody] ReviewApprovalRequest request, CancellationToken cancellationToken)
    {
        var reviewerName = _currentUser.Email ?? _currentUser.UserId.ToString() ?? "Manager";
        var result = await _workflowService.ReviewApprovalAsync(id, request, reviewerName, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<ApprovalRequestDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<ApprovalRequestDto>.SuccessResponse(result.Value!));
    }
}
