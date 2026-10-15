using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;
using BusinessManagement.Modules.Services.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Services.Services;

public class ProjectService : IProjectService
{
    private readonly ServicesDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public ProjectService(
        ServicesDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<ProjectDto>> GetProjectsAsync(ProjectType? type = null, ProjectStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Projects
            .Include(p => p.Milestones)
            .Include(p => p.Timesheets)
            .Include(p => p.Expenses)
            .AsNoTracking();

        if (type.HasValue)
            query = query.Where(p => p.Type == type.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var projects = await query.OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);
        return projects.Select(MapToDto).ToList();
    }

    public async Task<ProjectDto?> GetProjectByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .Include(p => p.Milestones)
            .Include(p => p.Timesheets)
            .Include(p => p.Expenses)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return project == null ? null : MapToDto(project);
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Projects
            .AnyAsync(p => p.ProjectCode == request.ProjectCode.Trim().ToUpperInvariant(), cancellationToken);

        if (exists)
            throw new InvalidOperationException($"Project with code '{request.ProjectCode}' already exists.");

        var project = new Project(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.ProjectCode,
            request.Name,
            request.ClientId,
            request.ClientName,
            request.Type,
            request.StartDate,
            request.EndDate,
            request.BudgetHours,
            request.BudgetAmount,
            request.DefaultHourlyRate,
            request.DefaultCostRate,
            request.Description);

        _dbContext.Projects.Add(project);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(project);
    }

    public async Task<ProjectMilestoneDto> AddMilestoneAsync(Guid projectId, CreateMilestoneRequest request, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .Include(p => p.Milestones)
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project == null)
            throw new KeyNotFoundException($"Project {projectId} not found.");

        var milestone = project.AddMilestone(request.Title, request.MilestoneAmount, request.DueDate, request.Description);
        _dbContext.ProjectMilestones.Add(milestone);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProjectMilestoneDto(
            milestone.Id,
            milestone.ProjectId,
            milestone.Title,
            milestone.Description,
            milestone.MilestoneAmount,
            milestone.DueDate,
            milestone.CompletedDate,
            milestone.Status,
            milestone.SalesInvoiceId);
    }

    public async Task<ProjectDto> UpdateProjectStatusAsync(Guid projectId, ProjectStatus newStatus, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .Include(p => p.Milestones)
            .Include(p => p.Timesheets)
            .Include(p => p.Expenses)
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project == null)
            throw new KeyNotFoundException($"Project {projectId} not found.");

        switch (newStatus)
        {
            case ProjectStatus.Active:
                if (project.Status == ProjectStatus.OnHold) project.Resume();
                else project.Start();
                break;
            case ProjectStatus.OnHold:
                project.Hold();
                break;
            case ProjectStatus.Completed:
                project.Complete();
                break;
            case ProjectStatus.Cancelled:
                project.Cancel();
                break;
            default:
                throw new InvalidOperationException($"Unsupported status transition to {newStatus}.");
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(project);
    }

    public async Task<ProjectProfitabilityDto> GetProfitabilityAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .Include(p => p.Milestones)
            .Include(p => p.Timesheets)
            .Include(p => p.Expenses)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project == null)
            throw new KeyNotFoundException($"Project {projectId} not found.");

        var totalHours = project.CalculateTotalLoggedHours();
        var billableHours = project.CalculateTotalBillableHours();
        var laborCost = project.CalculateTotalLaborCost();
        var expenseCost = project.CalculateTotalExpenseCost();
        var totalCost = project.CalculateTotalCost();

        var laborRevenue = project.CalculateTotalLaborRevenue();
        var milestoneRevenue = project.CalculateMilestoneRevenue();
        var expenseRevenue = project.CalculateTotalExpenseRevenue();
        var totalRevenue = project.CalculateTotalRevenue();

        var netProfit = totalRevenue - totalCost;
        var margin = totalRevenue > 0 ? Math.Round((netProfit / totalRevenue) * 100m, 2) : 0m;

        return new ProjectProfitabilityDto(
            project.Id,
            project.ProjectCode,
            project.Name,
            project.ClientName,
            project.Type,
            project.Status,
            project.BudgetHours,
            totalHours,
            billableHours,
            project.BudgetAmount,
            laborCost,
            expenseCost,
            totalCost,
            laborRevenue,
            milestoneRevenue,
            expenseRevenue,
            totalRevenue,
            netProfit,
            margin);
    }

    private static ProjectDto MapToDto(Project p)
    {
        return new ProjectDto(
            p.Id,
            p.ProjectCode,
            p.Name,
            p.Description,
            p.ClientId,
            p.ClientName,
            p.Type,
            p.Status,
            p.StartDate,
            p.EndDate,
            p.BudgetHours,
            p.BudgetAmount,
            p.DefaultHourlyRate,
            p.DefaultCostRate,
            p.CalculateTotalLoggedHours(),
            p.CalculateTotalBillableHours(),
            p.CalculateTotalCost(),
            p.CalculateTotalRevenue(),
            p.CalculateProfitMargin(),
            p.Milestones.Select(m => new ProjectMilestoneDto(
                m.Id,
                m.ProjectId,
                m.Title,
                m.Description,
                m.MilestoneAmount,
                m.DueDate,
                m.CompletedDate,
                m.Status,
                m.SalesInvoiceId
            )).ToList()
        );
    }
}
