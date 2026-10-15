using BusinessManagement.Modules.RealEstate.Entities;

namespace BusinessManagement.Modules.RealEstate.DTOs;

public record CreateMaintenanceRequest(
    Guid PropertyId,
    Guid UnitId,
    string Title,
    string Description,
    MaintenancePriority Priority = MaintenancePriority.Medium,
    Guid? TenantPartyId = null,
    string? TenantName = null,
    decimal EstimatedCost = 0,
    bool IsBilledToTenant = false
);

public record UpdateMaintenanceStatusRequest(
    MaintenanceStatus Status,
    decimal? ActualCost = null,
    string? ResolutionNotes = null
);

public record MaintenanceRequestDto(
    Guid Id,
    string TicketNumber,
    Guid PropertyId,
    string PropertyName,
    Guid UnitId,
    string UnitNumber,
    Guid? TenantPartyId,
    string? TenantName,
    string Title,
    string Description,
    MaintenancePriority Priority,
    MaintenanceStatus Status,
    DateTime ReportedDate,
    DateTime? CompletedDate,
    decimal EstimatedCost,
    decimal ActualCost,
    bool IsBilledToTenant,
    string? ResolutionNotes
);

public record LogUtilityReadingRequest(
    Guid PropertyId,
    Guid UnitId,
    UtilityType UtilityType,
    DateTime ReadingDate,
    decimal PreviousReading,
    decimal CurrentReading,
    decimal RatePerUnit
);

public record UtilityMeterReadingDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    Guid UnitId,
    string UnitNumber,
    UtilityType UtilityType,
    DateTime ReadingDate,
    decimal PreviousReading,
    decimal CurrentReading,
    decimal ConsumptionUnits,
    decimal RatePerUnit,
    decimal TotalUtilityCost,
    bool IsInvoiced,
    Guid? SalesInvoiceId
);
