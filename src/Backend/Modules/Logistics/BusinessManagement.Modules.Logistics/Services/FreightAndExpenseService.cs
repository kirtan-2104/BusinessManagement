using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Logistics.Services;

public class FreightAndExpenseService : IFreightAndExpenseService
{
    private readonly LogisticsDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public FreightAndExpenseService(LogisticsDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<FreightInvoiceDto>> GetFreightInvoicesAsync(Guid? tripId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FreightInvoices.AsNoTracking();

        if (tripId.HasValue)
        {
            query = query.Where(f => f.TripId == tripId.Value);
        }

        var list = await query.OrderByDescending(f => f.InvoiceDate).ToListAsync(cancellationToken);
        return list.Select(MapFreightInvoice).ToList();
    }

    public async Task<FreightInvoiceDto> CreateFreightInvoiceAsync(CreateFreightInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips.FirstOrDefaultAsync(t => t.Id == request.TripId, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {request.TripId} was not found.");

        var count = await _dbContext.FreightInvoices.CountAsync(cancellationToken);
        var invoiceNumber = $"FRT-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";

        var invoice = new FreightInvoice(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            invoiceNumber,
            trip.Id,
            trip.TripNumber,
            request.CustomerPartyId,
            request.CustomerName,
            request.InvoiceDate,
            request.BaseFreightRate,
            request.FuelSurcharge,
            request.TollCharges,
            request.LoadingUnloadingCharges,
            request.DetentionCharges,
            request.Notes
        );

        _dbContext.FreightInvoices.Add(invoice);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapFreightInvoice(invoice);
    }

    public async Task<List<FuelLogDto>> GetFuelLogsAsync(Guid? vehicleId = null, Guid? tripId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FuelLogs.AsNoTracking();

        if (vehicleId.HasValue)
        {
            query = query.Where(f => f.VehicleId == vehicleId.Value);
        }

        if (tripId.HasValue)
        {
            query = query.Where(f => f.TripId == tripId.Value);
        }

        var list = await query.OrderByDescending(f => f.LogDate).ToListAsync(cancellationToken);
        return list.Select(MapFuelLog).ToList();
    }

    public async Task<FuelLogDto> LogFuelAsync(LogFuelRequest request, CancellationToken cancellationToken = default)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == request.VehicleId, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {request.VehicleId} was not found.");

        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, cancellationToken)
            ?? throw new NotFoundException($"Driver with ID {request.DriverId} was not found.");

        var fuelLog = new FuelLog(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            vehicle.Id,
            vehicle.VehicleNumber,
            driver.Id,
            driver.FullName,
            request.LogDate,
            request.FuelQuantityLiters,
            request.RatePerLiter,
            request.OdometerKm,
            request.FuelStationName,
            request.ReceiptNumber,
            request.TripId
        );

        vehicle.UpdateOdometer(request.OdometerKm);

        _dbContext.FuelLogs.Add(fuelLog);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapFuelLog(fuelLog);
    }

    public async Task<List<FleetMaintenanceRecordDto>> GetMaintenanceRecordsAsync(Guid? vehicleId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FleetMaintenanceRecords.AsNoTracking();

        if (vehicleId.HasValue)
        {
            query = query.Where(m => m.VehicleId == vehicleId.Value);
        }

        var list = await query.OrderByDescending(m => m.MaintenanceDate).ToListAsync(cancellationToken);
        return list.Select(MapMaintenanceRecord).ToList();
    }

    public async Task<FleetMaintenanceRecordDto> LogFleetMaintenanceAsync(LogFleetMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == request.VehicleId, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {request.VehicleId} was not found.");

        var record = new FleetMaintenanceRecord(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            vehicle.Id,
            vehicle.VehicleNumber,
            request.MaintenanceDate,
            request.ServiceType,
            request.Cost,
            request.OdometerKm,
            request.ServiceProviderName,
            request.InvoiceNumber,
            request.Description
        );

        vehicle.UpdateOdometer(request.OdometerKm);

        _dbContext.FleetMaintenanceRecords.Add(record);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapMaintenanceRecord(record);
    }

    private static FreightInvoiceDto MapFreightInvoice(FreightInvoice f) => new(
        f.Id,
        f.InvoiceNumber,
        f.TripId,
        f.TripNumber,
        f.CustomerPartyId,
        f.CustomerName,
        f.InvoiceDate,
        f.BaseFreightRate,
        f.FuelSurcharge,
        f.TollCharges,
        f.LoadingUnloadingCharges,
        f.DetentionCharges,
        f.TotalFreightAmount,
        f.IsInvoiced,
        f.SalesInvoiceId,
        f.Notes
    );

    private static FuelLogDto MapFuelLog(FuelLog f) => new(
        f.Id,
        f.VehicleId,
        f.VehicleNumber,
        f.DriverId,
        f.DriverName,
        f.TripId,
        f.LogDate,
        f.FuelQuantityLiters,
        f.RatePerLiter,
        f.TotalCost,
        f.OdometerKm,
        f.FuelStationName,
        f.ReceiptNumber
    );

    private static FleetMaintenanceRecordDto MapMaintenanceRecord(FleetMaintenanceRecord m) => new(
        m.Id,
        m.VehicleId,
        m.VehicleNumber,
        m.MaintenanceDate,
        m.ServiceType,
        m.Cost,
        m.OdometerKm,
        m.ServiceProviderName,
        m.InvoiceNumber,
        m.Description
    );
}
