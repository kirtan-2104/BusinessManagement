using BusinessManagement.Modules.RealEstate.Entities;

namespace BusinessManagement.Modules.RealEstate.DTOs;

public record CreateLeaseRequest(
    Guid PropertyId,
    Guid UnitId,
    Guid TenantPartyId,
    string TenantName,
    DateTime StartDate,
    DateTime EndDate,
    decimal MonthlyRentAmount,
    decimal SecurityDepositAmount = 0,
    bool DepositReceived = false,
    decimal EscalationPercentage = 0,
    int BillingCycleDay = 1,
    string? Notes = null
);

public record TerminateLeaseRequest(
    DateTime TerminationDate,
    string? Reason = null
);

public record RentScheduleItemDto(
    Guid Id,
    Guid LeaseId,
    DateTime DueDate,
    DateTime PeriodStartDate,
    DateTime PeriodEndDate,
    decimal RentAmount,
    decimal UtilityAmount,
    decimal MaintenanceAmount,
    decimal TotalAmount,
    bool IsInvoiced,
    Guid? SalesInvoiceId,
    decimal PaidAmount
);

public record LeaseAgreementDto(
    Guid Id,
    string LeaseNumber,
    Guid PropertyId,
    string PropertyName,
    Guid UnitId,
    string UnitNumber,
    Guid TenantPartyId,
    string TenantName,
    DateTime StartDate,
    DateTime EndDate,
    decimal MonthlyRentAmount,
    decimal SecurityDepositAmount,
    bool DepositReceived,
    decimal EscalationPercentage,
    int BillingCycleDay,
    LeaseStatus Status,
    string? Notes,
    DateTime? TerminationDate,
    string? TerminationReason,
    List<RentScheduleItemDto> ScheduleItems
);

public record GenerateRentRollRequest(
    DateTime DueUpToDate,
    List<Guid>? SpecificLeaseIds = null
);

public record RentRollGenerationResultDto(
    int GeneratedInvoicesCount,
    decimal TotalBilledAmount,
    List<Guid> InvoiceIds,
    string SummaryMemo
);
