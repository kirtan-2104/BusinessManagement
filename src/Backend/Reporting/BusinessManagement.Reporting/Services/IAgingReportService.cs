using BusinessManagement.Reporting.DTOs;

namespace BusinessManagement.Reporting.Services;

public interface IAgingReportService
{
    Task<ConsolidatedAgingReportDto> GetAgingReportAsync(
        string type = "All",
        DateTime? asOfDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default);
}
