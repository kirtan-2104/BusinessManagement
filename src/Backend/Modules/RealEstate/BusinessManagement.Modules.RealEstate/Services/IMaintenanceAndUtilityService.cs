using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;

namespace BusinessManagement.Modules.RealEstate.Services;

public interface IMaintenanceAndUtilityService
{
    Task<List<MaintenanceRequestDto>> GetMaintenanceRequestsAsync(Guid? propertyId = null, MaintenanceStatus? status = null, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestDto> GetMaintenanceRequestByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestDto> CreateMaintenanceRequestAsync(CreateMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestDto> UpdateMaintenanceStatusAsync(Guid id, UpdateMaintenanceStatusRequest request, CancellationToken cancellationToken = default);
    Task<List<UtilityMeterReadingDto>> GetUtilityReadingsAsync(Guid? propertyId = null, Guid? unitId = null, CancellationToken cancellationToken = default);
    Task<UtilityMeterReadingDto> LogUtilityReadingAsync(LogUtilityReadingRequest request, CancellationToken cancellationToken = default);
}
