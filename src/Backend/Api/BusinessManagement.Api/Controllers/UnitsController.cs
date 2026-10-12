using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/units")]
public class UnitsController : ApiController
{
    private readonly IUnitOfMeasureService _unitService;

    public UnitsController(IUnitOfMeasureService unitService)
    {
        _unitService = unitService;
    }

    [HttpGet]
    [HasPermission("PRODUCT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<UnitOfMeasureDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<UnitOfMeasureDto>>>> GetUnits(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken = default)
    {
        var result = await _unitService.GetAllAsync(activeOnly, cancellationToken);
        if (result.IsFailure)
            return FailResponse<List<UnitOfMeasureDto>>(result.Error.Code, result.Error.Message);

        return OkResponse(result.Value!);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PRODUCT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UnitOfMeasureDto>>> GetUnit(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _unitService.GetByIdAsync(id, cancellationToken);
        if (result.IsFailure)
            return FailResponse<UnitOfMeasureDto>(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkResponse(result.Value!);
    }

    [HttpPost]
    [HasPermission("UOM_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UnitOfMeasureDto>>> CreateUnit(
        [FromBody] CreateUnitRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _unitService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code == "UnitCodeExists" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return FailResponse<UnitOfMeasureDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return CreatedAtAction(nameof(GetUnit), new { id = result.Value!.Id }, ApiResponse<UnitOfMeasureDto>.Ok(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("UOM_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<UnitOfMeasureDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UnitOfMeasureDto>>> UpdateUnit(
        Guid id,
        [FromBody] UpdateUnitRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _unitService.UpdateAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code.Contains("NOT_FOUND") ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
            return FailResponse<UnitOfMeasureDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return OkResponse(result.Value!);
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("UOM_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> ToggleStatus(
        Guid id,
        [FromQuery] bool active,
        CancellationToken cancellationToken = default)
    {
        var result = await _unitService.ToggleStatusAsync(id, active, cancellationToken);
        if (result.IsFailure)
            return FailResponse(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkEmptyResponse();
    }
}
