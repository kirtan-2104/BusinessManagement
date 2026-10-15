using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Logistics.Services;

public class VehicleAndDriverService : IVehicleAndDriverService
{
    private readonly LogisticsDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public VehicleAndDriverService(LogisticsDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<VehicleDto>> GetVehiclesAsync(VehicleStatus? status = null, VehicleType? type = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Vehicles.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(v => v.Status == status.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(v => v.VehicleType == type.Value);
        }

        var list = await query.OrderBy(v => v.VehicleNumber).ToListAsync(cancellationToken);
        return list.Select(MapVehicle).ToList();
    }

    public async Task<VehicleDto> GetVehicleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var vehicle = await _dbContext.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {id} was not found.");

        return MapVehicle(vehicle);
    }

    public async Task<VehicleDto> CreateVehicleAsync(CreateVehicleRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Vehicles.AnyAsync(v => v.VehicleNumber == request.VehicleNumber, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException($"Vehicle number '{request.VehicleNumber}' already exists.");
        }

        var vehicle = new Vehicle(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.VehicleNumber,
            request.PlateNumber,
            request.VehicleType,
            request.Make,
            request.Model,
            request.Year,
            request.FuelType,
            request.PayloadCapacityKg,
            request.VolumeCapacityCbm,
            request.CurrentOdometerKm,
            request.InsuranceExpiryDate,
            request.FitnessCertificateExpiryDate,
            request.Notes
        );

        _dbContext.Vehicles.Add(vehicle);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapVehicle(vehicle);
    }

    public async Task<VehicleDto> UpdateVehicleAsync(Guid id, UpdateVehicleRequest request, CancellationToken cancellationToken = default)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {id} was not found.");

        vehicle.UpdateDetails(
            request.PlateNumber,
            request.VehicleType,
            request.Make,
            request.Model,
            request.Year,
            request.FuelType,
            request.PayloadCapacityKg,
            request.VolumeCapacityCbm,
            request.Notes
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapVehicle(vehicle);
    }

    public async Task<VehicleDto> SetVehicleStatusAsync(Guid id, VehicleStatus status, CancellationToken cancellationToken = default)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {id} was not found.");

        if (status == VehicleStatus.InMaintenance)
        {
            vehicle.SendToMaintenance();
        }
        else if (status == VehicleStatus.Available)
        {
            vehicle.ReleaseFromMaintenance();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapVehicle(vehicle);
    }

    // Drivers
    public async Task<List<DriverDto>> GetDriversAsync(DriverStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Drivers.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        var list = await query.OrderBy(d => d.FullName).ToListAsync(cancellationToken);
        return list.Select(MapDriver).ToList();
    }

    public async Task<DriverDto> GetDriverByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var driver = await _dbContext.Drivers.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Driver with ID {id} was not found.");

        return MapDriver(driver);
    }

    public async Task<DriverDto> CreateDriverAsync(CreateDriverRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Drivers.AnyAsync(d => d.DriverCode == request.DriverCode, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException($"Driver code '{request.DriverCode}' already exists.");
        }

        var driver = new Driver(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.DriverCode,
            request.FullName,
            request.ContactPhone,
            request.LicenseNumber,
            request.LicenseType,
            request.LicenseExpiryDate,
            request.Notes
        );

        _dbContext.Drivers.Add(driver);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapDriver(driver);
    }

    public async Task<DriverDto> UpdateDriverAsync(Guid id, UpdateDriverRequest request, CancellationToken cancellationToken = default)
    {
        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Driver with ID {id} was not found.");

        driver.UpdateDetails(
            request.FullName,
            request.ContactPhone,
            request.LicenseNumber,
            request.LicenseType,
            request.LicenseExpiryDate,
            request.Notes
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapDriver(driver);
    }

    public async Task<DriverDto> SetDriverStatusAsync(Guid id, DriverStatus status, CancellationToken cancellationToken = default)
    {
        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Driver with ID {id} was not found.");

        driver.SetStatus(status);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapDriver(driver);
    }

    private static VehicleDto MapVehicle(Vehicle v) => new(
        v.Id,
        v.VehicleNumber,
        v.PlateNumber,
        v.VehicleType,
        v.Make,
        v.Model,
        v.Year,
        v.FuelType,
        v.PayloadCapacityKg,
        v.VolumeCapacityCbm,
        v.CurrentOdometerKm,
        v.Status,
        v.InsuranceExpiryDate,
        v.FitnessCertificateExpiryDate,
        v.Notes
    );

    private static DriverDto MapDriver(Driver d) => new(
        d.Id,
        d.DriverCode,
        d.FullName,
        d.ContactPhone,
        d.LicenseNumber,
        d.LicenseType,
        d.LicenseExpiryDate,
        d.Status,
        d.CurrentTripId,
        d.Notes
    );
}
