using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Tenancy.DTOs;
using BusinessManagement.Platform.Tenancy.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/branches")]
public class BranchesController : ApiController
{
    private readonly ILocationService _locationService;

    public BranchesController(ILocationService locationService)
    {
        _locationService = locationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<BranchDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<BranchDto>>>> GetBranches(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.GetBranchesAsync(activeOnly, cancellationToken);
        if (result.IsFailure)
            return FailResponse<List<BranchDto>>(result.Error.Code, result.Error.Message);

        return OkResponse(result.Value!);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> GetBranch(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.GetBranchByIdAsync(id, cancellationToken);
        if (result.IsFailure)
            return FailResponse<BranchDto>(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkResponse(result.Value!);
    }

    [HttpPost]
    [HasPermission("BRANCH_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> CreateBranch(
        [FromBody] CreateBranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.CreateBranchAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code == "BranchCodeExists" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return FailResponse<BranchDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return CreatedAtAction(nameof(GetBranch), new { id = result.Value!.Id }, ApiResponse<BranchDto>.Ok(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("BRANCH_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<BranchDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<BranchDto>>> UpdateBranch(
        Guid id,
        [FromBody] UpdateBranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.UpdateBranchAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code.Contains("NOT_FOUND") ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
            return FailResponse<BranchDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return OkResponse(result.Value!);
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("BRANCH_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> ToggleStatus(
        Guid id,
        [FromQuery] bool active,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.ToggleBranchStatusAsync(id, active, cancellationToken);
        if (result.IsFailure)
            return FailResponse(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkEmptyResponse();
    }
}
