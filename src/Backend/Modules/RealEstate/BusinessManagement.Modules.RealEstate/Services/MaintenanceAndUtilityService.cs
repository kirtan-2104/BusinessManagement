using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;
using BusinessManagement.Modules.RealEstate.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.RealEstate.Services;

public class MaintenanceAndUtilityService : IMaintenanceAndUtilityService
{
    private readonly RealEstateDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public MaintenanceAndUtilityService(RealEstateDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<MaintenanceRequestDto>> GetMaintenanceRequestsAsync(Guid? propertyId = null, MaintenanceStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MaintenanceRequests.AsNoTracking();

        if (propertyId.HasValue)
        {
            query = query.Where(m => m.PropertyId == propertyId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        var list = await query.OrderByDescending(m => m.ReportedDate).ToListAsync(cancellationToken);
        return list.Select(MapToDto).ToList();
    }

    public async Task<MaintenanceRequestDto> GetMaintenanceRequestByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var req = await _dbContext.MaintenanceRequests.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Maintenance request with ID {id} was not found.");

        return MapToDto(req);
    }

    public async Task<MaintenanceRequestDto> CreateMaintenanceRequestAsync(CreateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == request.PropertyId, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {request.PropertyId} was not found.");

        var unit = property.Units.FirstOrDefault(u => u.Id == request.UnitId)
            ?? throw new NotFoundException($"Unit with ID {request.UnitId} was not found in property {request.PropertyId}.");

        var count = await _dbContext.MaintenanceRequests.CountAsync(cancellationToken);
        var ticketNumber = $"MNT-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";

        var req = new MaintenanceRequest(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            ticketNumber,
            property.Id,
            property.Name,
            unit.Id,
            unit.UnitNumber,
            request.Title,
            request.Description,
            request.Priority,
            request.TenantPartyId ?? unit.CurrentTenantPartyId,
            request.TenantName ?? unit.CurrentTenantName,
            request.EstimatedCost,
            request.IsBilledToTenant
        );

        _dbContext.MaintenanceRequests.Add(req);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(req);
    }

    public async Task<MaintenanceRequestDto> UpdateMaintenanceStatusAsync(Guid id, UpdateMaintenanceStatusRequest request, CancellationToken cancellationToken = default)
    {
        var req = await _dbContext.MaintenanceRequests.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Maintenance request with ID {id} was not found.");

        switch (request.Status)
        {
            case MaintenanceStatus.InProgress:
                req.StartWork();
                break;
            case MaintenanceStatus.Completed:
                req.Complete(request.ActualCost ?? req.EstimatedCost, request.ResolutionNotes);
                break;
            case MaintenanceStatus.Cancelled:
                req.Cancel(request.ResolutionNotes);
                break;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(req);
    }

    public async Task<List<UtilityMeterReadingDto>> GetUtilityReadingsAsync(Guid? propertyId = null, Guid? unitId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.UtilityMeterReadings.AsNoTracking();

        if (propertyId.HasValue)
        {
            query = query.Where(u => u.PropertyId == propertyId.Value);
        }

        if (unitId.HasValue)
        {
            query = query.Where(u => u.UnitId == unitId.Value);
        }

        var list = await query.OrderByDescending(u => u.ReadingDate).ToListAsync(cancellationToken);
        return list.Select(MapUtilityToDto).ToList();
    }

    public async Task<UtilityMeterReadingDto> LogUtilityReadingAsync(LogUtilityReadingRequest request, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == request.PropertyId, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {request.PropertyId} was not found.");

        var unit = property.Units.FirstOrDefault(u => u.Id == request.UnitId)
            ?? throw new NotFoundException($"Unit with ID {request.UnitId} was not found in property {request.PropertyId}.");

        var reading = new UtilityMeterReading(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            property.Id,
            property.Name,
            unit.Id,
            unit.UnitNumber,
            request.UtilityType,
            request.ReadingDate,
            request.PreviousReading,
            request.CurrentReading,
            request.RatePerUnit
        );

        _dbContext.UtilityMeterReadings.Add(reading);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapUtilityToDto(reading);
    }

    private static MaintenanceRequestDto MapToDto(MaintenanceRequest m)
    {
        return new MaintenanceRequestDto(
            m.Id,
            m.TicketNumber,
            m.PropertyId,
            m.PropertyName,
            m.UnitId,
            m.UnitNumber,
            m.TenantPartyId,
            m.TenantName,
            m.Title,
            m.Description,
            m.Priority,
            m.Status,
            m.ReportedDate,
            m.CompletedDate,
            m.EstimatedCost,
            m.ActualCost,
            m.IsBilledToTenant,
            m.ResolutionNotes
        );
    }

    private static UtilityMeterReadingDto MapUtilityToDto(UtilityMeterReading u)
    {
        return new UtilityMeterReadingDto(
            u.Id,
            u.PropertyId,
            u.PropertyName,
            u.UnitId,
            u.UnitNumber,
            u.UtilityType,
            u.ReadingDate,
            u.PreviousReading,
            u.CurrentReading,
            u.ConsumptionUnits,
            u.RatePerUnit,
            u.TotalUtilityCost,
            u.IsInvoiced,
            u.SalesInvoiceId
        );
    }
}
