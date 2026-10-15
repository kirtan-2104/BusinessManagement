using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;

namespace BusinessManagement.Modules.Logistics.Services;

public interface IVehicleAndDriverService
{
    // Vehicles
    Task<List<VehicleDto>> GetVehiclesAsync(VehicleStatus? status = null, VehicleType? type = null, CancellationToken cancellationToken = default);
    Task<VehicleDto> GetVehicleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<VehicleDto> CreateVehicleAsync(CreateVehicleRequest request, CancellationToken cancellationToken = default);
    Task<VehicleDto> UpdateVehicleAsync(Guid id, UpdateVehicleRequest request, CancellationToken cancellationToken = default);
    Task<VehicleDto> SetVehicleStatusAsync(Guid id, VehicleStatus status, CancellationToken cancellationToken = default);

    // Drivers
    Task<List<DriverDto>> GetDriversAsync(DriverStatus? status = null, CancellationToken cancellationToken = default);
    Task<DriverDto> GetDriverByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DriverDto> CreateDriverAsync(CreateDriverRequest request, CancellationToken cancellationToken = default);
    Task<DriverDto> UpdateDriverAsync(Guid id, UpdateDriverRequest request, CancellationToken cancellationToken = default);
    Task<DriverDto> SetDriverStatusAsync(Guid id, DriverStatus status, CancellationToken cancellationToken = default);
}
