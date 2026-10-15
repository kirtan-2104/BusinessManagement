using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;
using BusinessManagement.Modules.RealEstate.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.RealEstate.Services;

public class LeaseService : ILeaseService
{
    private readonly RealEstateDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public LeaseService(RealEstateDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<LeaseAgreementDto>> GetLeasesAsync(Guid? propertyId = null, Guid? tenantPartyId = null, LeaseStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.LeaseAgreements
            .Include(l => l.ScheduleItems)
            .AsNoTracking();

        if (propertyId.HasValue)
        {
            query = query.Where(l => l.PropertyId == propertyId.Value);
        }

        if (tenantPartyId.HasValue)
        {
            query = query.Where(l => l.TenantPartyId == tenantPartyId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(l => l.Status == status.Value);
        }

        var leases = await query.OrderByDescending(l => l.StartDate).ToListAsync(cancellationToken);
        return leases.Select(MapToDto).ToList();
    }

    public async Task<LeaseAgreementDto> GetLeaseByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lease = await _dbContext.LeaseAgreements
            .Include(l => l.ScheduleItems)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Lease agreement with ID {id} was not found.");

        return MapToDto(lease);
    }

    public async Task<LeaseAgreementDto> CreateLeaseAsync(CreateLeaseRequest request, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == request.PropertyId, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {request.PropertyId} was not found.");

        var unit = property.Units.FirstOrDefault(u => u.Id == request.UnitId)
            ?? throw new NotFoundException($"Unit with ID {request.UnitId} was not found in property {request.PropertyId}.");

        if (unit.Status == UnitStatus.Occupied)
        {
            throw new InvalidOperationException($"Unit {unit.UnitNumber} is already occupied by {unit.CurrentTenantName}.");
        }

        var count = await _dbContext.LeaseAgreements.CountAsync(cancellationToken);
        var leaseNumber = $"LSE-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";

        var lease = new LeaseAgreement(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            leaseNumber,
            property.Id,
            property.Name,
            unit.Id,
            unit.UnitNumber,
            request.TenantPartyId,
            request.TenantName,
            request.StartDate,
            request.EndDate,
            request.MonthlyRentAmount > 0 ? request.MonthlyRentAmount : unit.BaseRentAmount,
            request.SecurityDepositAmount,
            request.DepositReceived,
            request.EscalationPercentage,
            request.BillingCycleDay,
            request.Notes
        );

        lease.Activate();
        unit.LeaseUnit(request.TenantPartyId, request.TenantName, lease.Id);

        var schedule = lease.GenerateSchedule(12);

        _dbContext.LeaseAgreements.Add(lease);
        foreach (var s in schedule)
        {
            _dbContext.RentScheduleItems.Add(s);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(lease);
    }

    public async Task<LeaseAgreementDto> TerminateLeaseAsync(Guid id, TerminateLeaseRequest request, CancellationToken cancellationToken = default)
    {
        var lease = await _dbContext.LeaseAgreements
            .Include(l => l.ScheduleItems)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Lease agreement with ID {id} was not found.");

        lease.Terminate(request.TerminationDate, request.Reason);

        var unit = await _dbContext.PropertyUnits.FirstOrDefaultAsync(u => u.Id == lease.UnitId, cancellationToken);
        if (unit != null)
        {
            unit.VacateUnit();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(lease);
    }

    public async Task<RentRollGenerationResultDto> GenerateRentRollAsync(GenerateRentRollRequest request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.RentScheduleItems
            .Where(s => s.DueDate <= request.DueUpToDate && !s.IsInvoiced);

        if (request.SpecificLeaseIds != null && request.SpecificLeaseIds.Any())
        {
            query = query.Where(s => request.SpecificLeaseIds.Contains(s.LeaseId));
        }

        var dueItems = await query.ToListAsync(cancellationToken);
        if (!dueItems.Any())
        {
            return new RentRollGenerationResultDto(
                0,
                0,
                new List<Guid>(),
                "No pending rent schedule items due for billing."
            );
        }

        var invoiceIds = new List<Guid>();
        decimal totalBilled = 0;

        foreach (var item in dueItems)
        {
            var invoiceId = Guid.NewGuid();
            item.MarkInvoiced(invoiceId);
            invoiceIds.Add(invoiceId);
            totalBilled += item.TotalAmount;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new RentRollGenerationResultDto(
            dueItems.Count,
            totalBilled,
            invoiceIds,
            $"Generated {dueItems.Count} rent roll invoice(s) for a total of ${totalBilled:F2}."
        );
    }

    private static LeaseAgreementDto MapToDto(LeaseAgreement l)
    {
        return new LeaseAgreementDto(
            l.Id,
            l.LeaseNumber,
            l.PropertyId,
            l.PropertyName,
            l.UnitId,
            l.UnitNumber,
            l.TenantPartyId,
            l.TenantName,
            l.StartDate,
            l.EndDate,
            l.MonthlyRentAmount,
            l.SecurityDepositAmount,
            l.DepositReceived,
            l.EscalationPercentage,
            l.BillingCycleDay,
            l.Status,
            l.Notes,
            l.TerminationDate,
            l.TerminationReason,
            l.ScheduleItems.Select(s => new RentScheduleItemDto(
                s.Id,
                s.LeaseId,
                s.DueDate,
                s.PeriodStartDate,
                s.PeriodEndDate,
                s.RentAmount,
                s.UtilityAmount,
                s.MaintenanceAmount,
                s.TotalAmount,
                s.IsInvoiced,
                s.SalesInvoiceId,
                s.PaidAmount
            )).ToList()
        );
    }
}
