using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/inventory")]
public class InventoryController : ApiController
{
    private readonly IStockMovementService _stockService;
    private readonly IInventoryOperationService _operationService;

    public InventoryController(
        IStockMovementService stockService,
        IInventoryOperationService operationService)
    {
        _stockService = stockService;
        _operationService = operationService;
    }

    [HttpGet("stock")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProductStockSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductStockSummaryDto>>>> GetStockSummary(
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? search,
        CancellationToken cancellationToken = default)
    {
        var summaries = await _stockService.GetStockSummaryAsync(warehouseId, categoryId, search, cancellationToken);
        return OkResponse(summaries);
    }

    [HttpGet("movements")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StockMovementDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockMovementDto>>>> GetMovements(
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? productId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _stockService.GetMovementsAsync(warehouseId, productId, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("ledger")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<StockLedgerReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<StockLedgerReportDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<StockLedgerReportDto>>> GetStockLedger(
        [FromQuery] Guid warehouseId,
        [FromQuery] Guid productId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var report = await _stockService.GetStockLedgerReportAsync(warehouseId, productId, fromDate, toDate, cancellationToken);
            return OkResponse(report);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<StockLedgerReportDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpGet("reconciliation")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<StockReconciliationReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StockReconciliationReportDto>>> GetReconciliationReport(
        [FromQuery] Guid? warehouseId,
        [FromQuery] DateTime? asOfDate,
        CancellationToken cancellationToken = default)
    {
        var report = await _stockService.GetReconciliationReportAsync(warehouseId, asOfDate, cancellationToken);
        return OkResponse(report);
    }

    // --- Transfers ---

    [HttpPost("transfers")]
    [HasPermission("STOCK_TRANSFER")]
    [ProducesResponseType(typeof(ApiResponse<WarehouseTransferDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseTransferDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<WarehouseTransferDto>>> CreateTransfer(
        [FromBody] CreateWarehouseTransferDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var transfer = await _operationService.CreateTransferAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/inventory/transfers/{transfer.Id}", transfer);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<WarehouseTransferDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<WarehouseTransferDto>("INSUFFICIENT_STOCK", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("transfers")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<WarehouseTransferDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WarehouseTransferDto>>>> GetTransfers(
        [FromQuery] Guid? sourceWarehouseId,
        [FromQuery] Guid? destinationWarehouseId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _operationService.GetTransfersAsync(sourceWarehouseId, destinationWarehouseId, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("transfers/{id:guid}")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<WarehouseTransferDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseTransferDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<WarehouseTransferDto>>> GetTransfer(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var transfer = await _operationService.GetTransferByIdAsync(id, cancellationToken);
            return OkResponse(transfer);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<WarehouseTransferDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    // --- Adjustments ---

    [HttpPost("adjustments")]
    [HasPermission("STOCK_ADJUST")]
    [ProducesResponseType(typeof(ApiResponse<StockAdjustmentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<StockAdjustmentDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<StockAdjustmentDto>>> CreateAdjustment(
        [FromBody] CreateStockAdjustmentDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var adjustment = await _operationService.CreateAdjustmentAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/inventory/adjustments/{adjustment.Id}", adjustment);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<StockAdjustmentDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<StockAdjustmentDto>("NEGATIVE_STOCK_BLOCKED", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("adjustments")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StockAdjustmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockAdjustmentDto>>>> GetAdjustments(
        [FromQuery] Guid? warehouseId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _operationService.GetAdjustmentsAsync(warehouseId, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("adjustments/{id:guid}")]
    [HasPermission("STOCK_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<StockAdjustmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<StockAdjustmentDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<StockAdjustmentDto>>> GetAdjustment(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var adjustment = await _operationService.GetAdjustmentByIdAsync(id, cancellationToken);
            return OkResponse(adjustment);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<StockAdjustmentDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    // --- Opening Balance ---

    [HttpPost("opening-balance")]
    [HasPermission("STOCK_ADJUST")]
    [ProducesResponseType(typeof(ApiResponse<StockMovementDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<StockMovementDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<StockMovementDto>>> RecordOpeningBalance(
        [FromBody] RecordOpeningBalanceDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var movement = await _operationService.RecordOpeningBalanceAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/inventory/movements/{movement.Id}", movement);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<StockMovementDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<StockMovementDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
