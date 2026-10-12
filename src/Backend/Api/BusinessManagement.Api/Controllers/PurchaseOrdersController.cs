using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/purchase-orders")]
public class PurchaseOrdersController : ApiController
{
    private readonly IPurchaseOrderService _orderService;

    public PurchaseOrdersController(IPurchaseOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    [HasPermission("PURCHASE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PurchaseOrderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseOrderDto>>>> GetOrders(
        [FromQuery] Guid? supplierId,
        [FromQuery] PurchaseOrderStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _orderService.GetOrdersAsync(supplierId, status, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PURCHASE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> GetOrder(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _orderService.GetOrderByIdAsync(id, cancellationToken);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("PURCHASE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> CreateOrder(
        [FromBody] CreatePurchaseOrderDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _orderService.CreateOrderAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/purchase-orders/{order.Id}", order);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<PurchaseOrderDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPut("{id:guid}")]
    [HasPermission("PURCHASE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> UpdateOrder(
        Guid id,
        [FromBody] UpdatePurchaseOrderDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _orderService.UpdateOrderAsync(id, dto, cancellationToken);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/submit")]
    [HasPermission("PURCHASE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> SubmitOrder(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _orderService.SubmitOrderAsync(id, cancellationToken);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/approve")]
    [HasPermission("PURCHASE_APPROVE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> ApproveOrder(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _orderService.ApproveOrderAsync(id, cancellationToken);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("PURCHASE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> CancelOrder(
        Guid id,
        [FromBody] CancelOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _orderService.CancelOrderAsync(id, request.Reason, cancellationToken);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}

public record CancelOrderRequest(string Reason);
