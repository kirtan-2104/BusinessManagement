using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Inventory.Services;

public interface IStockMovementService
{
    Task<StockMovementDto> RecordMovementAsync(RecordStockMovementDto dto, CancellationToken ct = default);
    Task<decimal> GetProductStockAsync(Guid warehouseId, Guid productId, CancellationToken ct = default);
    Task<WarehouseStockBalanceDto> GetProductBalanceAsync(Guid warehouseId, Guid productId, CancellationToken ct = default);
    Task<PagedResult<StockMovementDto>> GetMovementsAsync(Guid? warehouseId, Guid? productId, int page, int pageSize, CancellationToken ct = default);
}
