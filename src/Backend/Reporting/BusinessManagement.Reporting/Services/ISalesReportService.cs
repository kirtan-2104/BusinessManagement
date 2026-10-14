using BusinessManagement.Reporting.DTOs;

namespace BusinessManagement.Reporting.Services;

public interface ISalesReportService
{
    Task<SalesReportDto> GetSalesReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? customerId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);
}
