using BusinessManagement.Reporting.DTOs;

namespace BusinessManagement.Reporting.Services;

public interface IPurchaseReportService
{
    Task<PurchaseReportDto> GetPurchaseReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? supplierId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);
}
