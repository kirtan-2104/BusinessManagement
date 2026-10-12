using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/goods-receipts")]
public class GoodsReceiptsController : ApiController
{
    private readonly IGoodsReceiptService _receiptService;

    public GoodsReceiptsController(IGoodsReceiptService receiptService)
    {
        _receiptService = receiptService;
    }

    [HttpGet]
    [HasPermission("PURCHASE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<GoodsReceiptDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GoodsReceiptDto>>>> GetReceipts(
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] GoodsReceiptStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _receiptService.GetReceiptsAsync(supplierId, warehouseId, status, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PURCHASE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> GetReceipt(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _receiptService.GetReceiptByIdAsync(id, cancellationToken);
            return OkResponse(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<GoodsReceiptDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("GRN_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> CreateReceipt(
        [FromBody] CreateGoodsReceiptDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _receiptService.CreateReceiptAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/goods-receipts/{receipt.Id}", receipt);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<GoodsReceiptDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<GoodsReceiptDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/inspect")]
    [HasPermission("GRN_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> InspectReceipt(
        Guid id,
        [FromBody] InspectGoodsReceiptDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _receiptService.InspectReceiptAsync(id, dto, cancellationToken);
            return OkResponse(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<GoodsReceiptDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<GoodsReceiptDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/post")]
    [HasPermission("GRN_POST")]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> PostReceipt(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _receiptService.PostReceiptAsync(id, cancellationToken);
            return OkResponse(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<GoodsReceiptDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<GoodsReceiptDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("GRN_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> CancelReceipt(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _receiptService.CancelReceiptAsync(id, cancellationToken);
            return OkResponse(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<GoodsReceiptDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<GoodsReceiptDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
