using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/purchase-bills")]
public class PurchaseBillsController : ApiController
{
    private readonly IPurchaseBillService _billService;

    public PurchaseBillsController(IPurchaseBillService billService)
    {
        _billService = billService;
    }

    [HttpGet]
    [HasPermission("PURCHASE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PurchaseBillDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseBillDto>>>> GetBills(
        [FromQuery] Guid? supplierId,
        [FromQuery] PurchaseBillStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _billService.GetBillsAsync(supplierId, status, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PURCHASE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PurchaseBillDto>>> GetBill(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bill = await _billService.GetBillByIdAsync(id, cancellationToken);
            return OkResponse(bill);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseBillDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("BILL_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<PurchaseBillDto>>> CreateBill(
        [FromBody] CreatePurchaseBillDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bill = await _billService.CreateBillAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/purchase-bills/{bill.Id}", bill);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<PurchaseBillDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseBillDto>("DUPLICATE_OR_INVALID", ex.Message, StatusCodes.Status409Conflict);
        }
    }

    [HttpPost("{id:guid}/post")]
    [HasPermission("BILL_POST")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PurchaseBillDto>>> PostBill(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bill = await _billService.PostBillAsync(id, cancellationToken);
            return OkResponse(bill);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseBillDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseBillDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("BILL_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseBillDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<PurchaseBillDto>>> CancelBill(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bill = await _billService.CancelBillAsync(id, cancellationToken);
            return OkResponse(bill);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<PurchaseBillDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<PurchaseBillDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
