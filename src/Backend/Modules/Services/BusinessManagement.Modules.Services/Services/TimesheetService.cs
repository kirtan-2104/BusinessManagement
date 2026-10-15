using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;
using BusinessManagement.Modules.Services.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Services.Services;

public class TimesheetService : ITimesheetService
{
    private readonly ServicesDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public TimesheetService(
        ServicesDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<TimesheetEntryDto>> GetTimesheetsAsync(
        Guid? projectId = null,
        Guid? userId = null,
        TimesheetStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TimesheetEntries
            .Include(t => t.Project)
            .Include(t => t.ProjectMilestone)
            .AsNoTracking();

        if (projectId.HasValue)
            query = query.Where(t => t.ProjectId == projectId.Value);

        if (userId.HasValue)
            query = query.Where(t => t.UserId == userId.Value);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.WorkDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(t => t.WorkDate <= toDate.Value.Date);

        var entries = await query.OrderByDescending(t => t.WorkDate).ToListAsync(cancellationToken);
        return entries.Select(MapToDto).ToList();
    }

    public async Task<TimesheetEntryDto?> GetTimesheetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.TimesheetEntries
            .Include(t => t.Project)
            .Include(t => t.ProjectMilestone)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        return entry == null ? null : MapToDto(entry);
    }

    public async Task<TimesheetEntryDto> LogTimesheetAsync(LogTimesheetRequest request, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);

        if (project == null)
            throw new KeyNotFoundException($"Project {request.ProjectId} not found.");

        var userId = _currentUserContext.UserId ?? Guid.NewGuid();
        var userName = !string.IsNullOrWhiteSpace(_currentUserContext.FullName)
            ? _currentUserContext.FullName
            : "Consultant";

        var billingRate = request.OverrideHourlyBillingRate ?? project.DefaultHourlyRate;
        var costRate = request.OverrideHourlyCostRate ?? project.DefaultCostRate;

        var entry = new TimesheetEntry(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.ProjectId,
            userId,
            userName,
            request.WorkDate,
            request.Hours,
            request.IsBillable,
            billingRate,
            costRate,
            request.Description,
            request.MilestoneId);

        _dbContext.TimesheetEntries.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entry, project.ProjectCode, project.Name);
    }

    public async Task<TimesheetEntryDto> SubmitTimesheetAsync(Guid timesheetId, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.TimesheetEntries
            .Include(t => t.Project)
            .Include(t => t.ProjectMilestone)
            .FirstOrDefaultAsync(t => t.Id == timesheetId, cancellationToken);

        if (entry == null)
            throw new KeyNotFoundException($"Timesheet {timesheetId} not found.");

        entry.Submit();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entry);
    }

    public async Task<TimesheetEntryDto> ApproveTimesheetAsync(Guid timesheetId, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.TimesheetEntries
            .Include(t => t.Project)
            .Include(t => t.ProjectMilestone)
            .FirstOrDefaultAsync(t => t.Id == timesheetId, cancellationToken);

        if (entry == null)
            throw new KeyNotFoundException($"Timesheet {timesheetId} not found.");

        var approverId = _currentUserContext.UserId ?? Guid.NewGuid();
        entry.Approve(approverId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entry);
    }

    public async Task<TimesheetEntryDto> RejectTimesheetAsync(Guid timesheetId, string reason, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.TimesheetEntries
            .Include(t => t.Project)
            .Include(t => t.ProjectMilestone)
            .FirstOrDefaultAsync(t => t.Id == timesheetId, cancellationToken);

        if (entry == null)
            throw new KeyNotFoundException($"Timesheet {timesheetId} not found.");

        entry.Reject(reason);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entry);
    }

    private static TimesheetEntryDto MapToDto(TimesheetEntry t)
    {
        return MapToDto(t, t.Project?.ProjectCode ?? "N/A", t.Project?.Name ?? "N/A", t.ProjectMilestone?.Title);
    }

    private static TimesheetEntryDto MapToDto(TimesheetEntry t, string projectCode, string projectName, string? milestoneTitle = null)
    {
        return new TimesheetEntryDto(
            t.Id,
            t.ProjectId,
            projectCode,
            projectName,
            t.ProjectMilestoneId,
            milestoneTitle ?? t.ProjectMilestone?.Title,
            t.UserId,
            t.UserName,
            t.WorkDate,
            t.Hours,
            t.IsBillable,
            t.HourlyBillingRate,
            t.HourlyCostRate,
            t.TotalBillingAmount,
            t.TotalCostAmount,
            t.Description,
            t.Status,
            t.ApprovedByUserId,
            t.ApprovedAt,
            t.RejectionReason,
            t.SalesInvoiceId);
    }
}
