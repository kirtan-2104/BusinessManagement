using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Inventory.Services;

public interface IStockMovementService
{
    Task<StockMovementDto> RecordMovementAsync(RecordStockMovementDto dto, CancellationToken ct = default);
    Task<decimal> GetProductStockAsync(Guid warehouseId, Guid productId, CancellationToken ct = default);
    Task<WarehouseStockBalanceDto> GetProductBalanceAsync(Guid warehouseId, Guid productId, CancellationToken ct = default);
    Task<PagedResult<StockMovementDto>> GetMovementsAsync(Guid? warehouseId, Guid? productId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<ProductStockSummaryDto>> GetStockSummaryAsync(Guid? warehouseId, Guid? categoryId, string? search, CancellationToken ct = default);
    Task<StockLedgerReportDto> GetStockLedgerReportAsync(Guid warehouseId, Guid productId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
    Task<StockReconciliationReportDto> GetReconciliationReportAsync(Guid? warehouseId, DateTime? asOfDate, CancellationToken ct = default);
}
