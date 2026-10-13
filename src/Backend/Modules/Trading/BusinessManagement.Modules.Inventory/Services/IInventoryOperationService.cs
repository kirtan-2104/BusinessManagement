using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Inventory.Services;

public interface IInventoryOperationService
{
    Task<WarehouseTransferDto> CreateTransferAsync(CreateWarehouseTransferDto dto, CancellationToken ct = default);
    Task<WarehouseTransferDto> GetTransferByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<WarehouseTransferDto>> GetTransfersAsync(Guid? sourceWarehouseId, Guid? destinationWarehouseId, int page, int pageSize, CancellationToken ct = default);

    Task<StockAdjustmentDto> CreateAdjustmentAsync(CreateStockAdjustmentDto dto, CancellationToken ct = default);
    Task<StockAdjustmentDto> GetAdjustmentByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<StockAdjustmentDto>> GetAdjustmentsAsync(Guid? warehouseId, int page, int pageSize, CancellationToken ct = default);

    Task<StockMovementDto> RecordOpeningBalanceAsync(RecordOpeningBalanceDto dto, CancellationToken ct = default);
}
