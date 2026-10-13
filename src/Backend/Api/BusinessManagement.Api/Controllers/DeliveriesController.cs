using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/deliveries")]
public class DeliveriesController : ApiController
{
    private readonly IDeliveryNoteService _deliveryService;

    public DeliveriesController(IDeliveryNoteService deliveryService)
    {
        _deliveryService = deliveryService;
    }

    [HttpGet]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<DeliveryNoteDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<DeliveryNoteDto>>>> GetDeliveries(
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] DeliveryStatus? status,
        CancellationToken ct = default)
    {
        var deliveries = await _deliveryService.GetDeliveryNotesAsync(customerId, warehouseId, status, ct);
        return OkResponse(deliveries);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DeliveryNoteDto>>> GetDelivery(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var delivery = await _deliveryService.GetDeliveryNoteByIdAsync(id, ct);
            return OkResponse(delivery);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<DeliveryNoteDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("DELIVERY_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<DeliveryNoteDto>>> CreateDelivery(
        [FromBody] CreateDeliveryNoteDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var delivery = await _deliveryService.CreateDeliveryNoteAsync(dto, ct);
            return CreatedResponse($"/api/v1/deliveries/{delivery.Id}", delivery);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<DeliveryNoteDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<DeliveryNoteDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/dispatch")]
    [HasPermission("DELIVERY_DISPATCH")]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DeliveryNoteDto>>> DispatchDelivery(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var delivery = await _deliveryService.DispatchDeliveryNoteAsync(id, ct);
            return OkResponse(delivery);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<DeliveryNoteDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<DeliveryNoteDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("DELIVERY_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<DeliveryNoteDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DeliveryNoteDto>>> CancelDelivery(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var delivery = await _deliveryService.CancelDeliveryNoteAsync(id, ct);
            return OkResponse(delivery);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<DeliveryNoteDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<DeliveryNoteDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
