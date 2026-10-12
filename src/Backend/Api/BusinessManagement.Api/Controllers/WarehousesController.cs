using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Tenancy.DTOs;
using BusinessManagement.Platform.Tenancy.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/warehouses")]
public class WarehousesController : ApiController
{
    private readonly ILocationService _locationService;

    public WarehousesController(ILocationService locationService)
    {
        _locationService = locationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<WarehouseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<WarehouseDto>>>> GetWarehouses(
        [FromQuery] Guid? branchId,
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.GetWarehousesAsync(branchId, activeOnly, cancellationToken);
        if (result.IsFailure)
            return FailResponse<List<WarehouseDto>>(result.Error.Code, result.Error.Message);

        return OkResponse(result.Value!);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<WarehouseDto>>> GetWarehouse(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.GetWarehouseByIdAsync(id, cancellationToken);
        if (result.IsFailure)
            return FailResponse<WarehouseDto>(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkResponse(result.Value!);
    }

    [HttpPost]
    [HasPermission("WAREHOUSE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<WarehouseDto>>> CreateWarehouse(
        [FromBody] CreateWarehouseRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.CreateWarehouseAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code == "WarehouseCodeExists" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return FailResponse<WarehouseDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return CreatedAtAction(nameof(GetWarehouse), new { id = result.Value!.Id }, ApiResponse<WarehouseDto>.Ok(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("WAREHOUSE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<WarehouseDto>>> UpdateWarehouse(
        Guid id,
        [FromBody] UpdateWarehouseRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.UpdateWarehouseAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code.Contains("NOT_FOUND") ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
            return FailResponse<WarehouseDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return OkResponse(result.Value!);
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("WAREHOUSE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> ToggleStatus(
        Guid id,
        [FromQuery] bool active,
        CancellationToken cancellationToken = default)
    {
        var result = await _locationService.ToggleWarehouseStatusAsync(id, active, cancellationToken);
        if (result.IsFailure)
            return FailResponse(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkEmptyResponse();
    }
}
