using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/sales-orders")]
public class SalesOrdersController : ApiController
{
    private readonly ISalesOrderService _salesOrderService;

    public SalesOrdersController(ISalesOrderService salesOrderService)
    {
        _salesOrderService = salesOrderService;
    }

    [HttpGet]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<SalesOrderDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<SalesOrderDto>>>> GetOrders(
        [FromQuery] Guid? customerId,
        [FromQuery] SalesOrderStatus? status,
        CancellationToken ct = default)
    {
        var orders = await _salesOrderService.GetOrdersAsync(customerId, status, ct);
        return OkResponse(orders);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesOrderDto>>> GetOrder(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var order = await _salesOrderService.GetOrderByIdAsync(id, ct);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpGet("customer/{customerId:guid}/credit-status")]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<CustomerCreditStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CustomerCreditStatusDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CustomerCreditStatusDto>>> GetCustomerCreditStatus(
        Guid customerId,
        CancellationToken ct = default)
    {
        try
        {
            var status = await _salesOrderService.GetCustomerCreditStatusAsync(customerId, ct);
            return OkResponse(status);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<CustomerCreditStatusDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("SALES_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<SalesOrderDto>>> CreateOrder(
        [FromBody] CreateSalesOrderDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var order = await _salesOrderService.CreateOrderAsync(dto, ct);
            return CreatedResponse($"/api/v1/sales-orders/{order.Id}", order);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SalesOrderDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/confirm")]
    [HasPermission("SALES_CONFIRM")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesOrderDto>>> ConfirmOrder(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var order = await _salesOrderService.ConfirmOrderAsync(id, ct);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("SALES_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesOrderDto>>> CancelOrder(
        Guid id,
        [FromBody] CancelSalesOrderRequest request,
        CancellationToken ct = default)
    {
        try
        {
            var order = await _salesOrderService.CancelOrderAsync(id, request.Reason, ct);
            return OkResponse(order);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesOrderDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SalesOrderDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesOrderDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}

public record CancelSalesOrderRequest(string Reason);
