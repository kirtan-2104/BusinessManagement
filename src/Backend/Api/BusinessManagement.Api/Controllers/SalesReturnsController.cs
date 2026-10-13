using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/sales-returns")]
public class SalesReturnsController : ApiController
{
    private readonly ISalesReturnService _returnService;

    public SalesReturnsController(ISalesReturnService returnService)
    {
        _returnService = returnService;
    }

    [HttpGet]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<SalesReturnDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<SalesReturnDto>>>> GetReturns(
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] SalesReturnStatus? status,
        CancellationToken ct = default)
    {
        var returns = await _returnService.GetReturnsAsync(customerId, warehouseId, status, ct);
        return OkResponse(returns);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesReturnDto>>> GetReturn(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var salesReturn = await _returnService.GetReturnByIdAsync(id, ct);
            return OkResponse(salesReturn);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesReturnDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("RETURN_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<SalesReturnDto>>> CreateReturn(
        [FromBody] CreateSalesReturnDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var salesReturn = await _returnService.CreateReturnAsync(dto, ct);
            return CreatedResponse($"/api/v1/sales-returns/{salesReturn.Id}", salesReturn);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SalesReturnDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesReturnDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/complete")]
    [HasPermission("RETURN_COMPLETE")]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesReturnDto>>> CompleteReturn(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var salesReturn = await _returnService.CompleteReturnAsync(id, ct);
            return OkResponse(salesReturn);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesReturnDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesReturnDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("RETURN_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SalesReturnDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesReturnDto>>> CancelReturn(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var salesReturn = await _returnService.CancelReturnAsync(id, ct);
            return OkResponse(salesReturn);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesReturnDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesReturnDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
