using BusinessManagement.Reporting.DTOs;

namespace BusinessManagement.Reporting.Services;

public interface IStockReportService
{
    Task<StockValuationReportDto> GetStockValuationReportAsync(
        Guid? warehouseId = null,
        Guid? categoryId = null,
        bool lowStockOnly = false,
        CancellationToken cancellationToken = default);
}
