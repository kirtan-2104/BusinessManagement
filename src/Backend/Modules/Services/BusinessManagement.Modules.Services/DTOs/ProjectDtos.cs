using BusinessManagement.Modules.Services.Entities;

namespace BusinessManagement.Modules.Services.DTOs;

public record CreateProjectRequest(
    string ProjectCode,
    string Name,
    Guid ClientId,
    string ClientName,
    ProjectType Type,
    DateTime StartDate,
    DateTime? EndDate = null,
    decimal BudgetHours = 0m,
    decimal BudgetAmount = 0m,
    decimal DefaultHourlyRate = 0m,
    decimal DefaultCostRate = 0m,
    string? Description = null
);

public record CreateMilestoneRequest(
    string Title,
    decimal MilestoneAmount,
    DateTime DueDate,
    string? Description = null
);

public record ProjectMilestoneDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string? Description,
    decimal MilestoneAmount,
    DateTime DueDate,
    DateTime? CompletedDate,
    MilestoneStatus Status,
    Guid? SalesInvoiceId
);

public record ProjectDto(
    Guid Id,
    string ProjectCode,
    string Name,
    string? Description,
    Guid ClientId,
    string ClientName,
    ProjectType Type,
    ProjectStatus Status,
    DateTime StartDate,
    DateTime? EndDate,
    decimal BudgetHours,
    decimal BudgetAmount,
    decimal DefaultHourlyRate,
    decimal DefaultCostRate,
    decimal TotalLoggedHours,
    decimal TotalBillableHours,
    decimal TotalCost,
    decimal TotalRevenue,
    decimal ProfitMarginPercent,
    List<ProjectMilestoneDto> Milestones
);

public record ProjectProfitabilityDto(
    Guid ProjectId,
    string ProjectCode,
    string Name,
    string ClientName,
    ProjectType Type,
    ProjectStatus Status,
    decimal BudgetHours,
    decimal ActualHours,
    decimal BillableHours,
    decimal BudgetAmount,
    decimal LaborCost,
    decimal ExpenseCost,
    decimal TotalCost,
    decimal LaborRevenue,
    decimal MilestoneRevenue,
    decimal ExpenseRevenue,
    decimal TotalRevenue,
    decimal NetProfit,
    decimal MarginPercent
);
