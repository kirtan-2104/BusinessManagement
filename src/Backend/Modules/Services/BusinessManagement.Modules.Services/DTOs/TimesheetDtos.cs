using BusinessManagement.Modules.Services.Entities;

namespace BusinessManagement.Modules.Services.DTOs;

public record LogTimesheetRequest(
    Guid ProjectId,
    DateTime WorkDate,
    decimal Hours,
    bool IsBillable,
    string Description,
    Guid? MilestoneId = null,
    decimal? OverrideHourlyBillingRate = null,
    decimal? OverrideHourlyCostRate = null
);

public record RejectTimesheetRequest(
    string Reason
);

public record TimesheetEntryDto(
    Guid Id,
    Guid ProjectId,
    string ProjectCode,
    string ProjectName,
    Guid? ProjectMilestoneId,
    string? MilestoneTitle,
    Guid UserId,
    string UserName,
    DateTime WorkDate,
    decimal Hours,
    bool IsBillable,
    decimal HourlyBillingRate,
    decimal HourlyCostRate,
    decimal TotalBillingAmount,
    decimal TotalCostAmount,
    string Description,
    TimesheetStatus Status,
    Guid? ApprovedByUserId,
    DateTime? ApprovedAt,
    string? RejectionReason,
    Guid? SalesInvoiceId
);
