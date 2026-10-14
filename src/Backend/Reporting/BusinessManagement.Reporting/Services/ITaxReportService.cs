using BusinessManagement.Reporting.DTOs;

namespace BusinessManagement.Reporting.Services;

public interface ITaxReportService
{
    Task<StatutoryTaxReportDto> GetStatutoryTaxReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);
}
