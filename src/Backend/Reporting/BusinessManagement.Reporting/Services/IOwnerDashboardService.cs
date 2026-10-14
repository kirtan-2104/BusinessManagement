using BusinessManagement.Reporting.DTOs;

namespace BusinessManagement.Reporting.Services;

public interface IOwnerDashboardService
{
    Task<OwnerDashboardDto> GetDashboardAsync(string period = "30d", Guid? branchId = null, CancellationToken cancellationToken = default);
}
