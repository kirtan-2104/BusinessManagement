using BusinessManagement.Modules.AssetManagement.Entities;

namespace BusinessManagement.Modules.AssetManagement.DTOs;

// ─── Fixed Asset DTOs ─────────────────────────────────────────────────────────

public record RegisterAssetRequest(
    string AssetCode,
    string Name,
    string? Description,
    AssetCategory Category,
    string? SubCategory,
    Guid? LocationId,
    string? LocationName,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? CustodianEmployeeId,
    string? CustodianName,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    decimal? AdditionalCost,
    string? SerialNumber,
    string? ModelNumber,
    string? ManufacturerName,
    DateTime? WarrantyExpiry,
    DepreciationMethod DepreciationMethod,
    decimal DepreciationRate,
    int? UsefulLifeMonths,
    decimal SalvageValue,
    DateTime DepreciationStartDate,
    string? InvoiceNumber,
    DateTime? InvoiceDate,
    string? SupplierName
);

public record AssetDto(
    Guid Id,
    string AssetCode,
    string Name,
    AssetCategory Category,
    string? LocationName,
    string? DepartmentName,
    string? CustodianName,
    decimal PurchaseCost,
    decimal TotalCost,
    decimal AccumulatedDepreciation,
    decimal NetBookValue,
    DepreciationMethod DepreciationMethod,
    decimal DepreciationRate,
    decimal SalvageValue,
    AssetStatus Status,
    AssetCondition Condition,
    bool IsFullyDepreciated,
    DateTime PurchaseDate,
    DateTime DepreciationStartDate
);

public record UpdateAssetLocationRequest(
    Guid? LocationId,
    string? LocationName,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? CustodianEmployeeId,
    string? CustodianName
);

// ─── Depreciation DTOs ────────────────────────────────────────────────────────

public record RunDepreciationRequest(
    int Year,
    int Month,
    List<Guid>? AssetIds   // null = all eligible assets
);

public record DepreciationLedgerDto(
    Guid FixedAssetId,
    string AssetCode,
    string AssetName,
    int Year,
    int Month,
    decimal DepreciationAmount,
    decimal AccumulatedDepreciation,
    decimal NetBookValue,
    DateTime PostedAt
);

// ─── Maintenance DTOs ─────────────────────────────────────────────────────────

public record ScheduleMaintenanceRequest(
    Guid FixedAssetId,
    string MaintenanceNumber,
    MaintenanceType Type,
    DateTime ScheduledDate,
    string? VendorName,
    decimal? EstimatedCost,
    string? WorkOrderNumber,
    string? Description
);

public record CompleteMaintenanceRequest(
    decimal ActualCost,
    string CompletionNotes,
    DateTime? NextMaintenanceDue
);

public record MaintenanceDto(
    Guid Id,
    string MaintenanceNumber,
    Guid FixedAssetId,
    MaintenanceType Type,
    MaintenanceStatus Status,
    DateTime ScheduledDate,
    DateTime? CompletedDate,
    decimal? EstimatedCost,
    decimal? ActualCost,
    string? VendorName,
    DateTime? NextMaintenanceDue
);

// ─── Insurance DTOs ───────────────────────────────────────────────────────────

public record AddInsurancePolicyRequest(
    Guid FixedAssetId,
    string PolicyNumber,
    string InsurerName,
    string PolicyType,
    decimal SumInsured,
    decimal AnnualPremium,
    DateTime PolicyStartDate,
    DateTime PolicyEndDate
);

public record InsurancePolicyDto(
    Guid Id,
    string PolicyNumber,
    string InsurerName,
    string PolicyType,
    decimal SumInsured,
    decimal AnnualPremium,
    DateTime PolicyStartDate,
    DateTime PolicyEndDate,
    InsurancePolicyStatus Status,
    int DaysToExpiry
);

// ─── Disposal DTOs ────────────────────────────────────────────────────────────

public record InitiateDisposalRequest(
    Guid FixedAssetId,
    string DisposalNumber,
    DisposalType DisposalType,
    DateTime DisposalDate,
    decimal? SaleProceeds,
    decimal? ScrapValue,
    string? BuyerName,
    string? BuyerContact,
    string? Remarks
);

public record DisposalDto(
    Guid Id,
    string DisposalNumber,
    Guid FixedAssetId,
    string AssetCode,
    DisposalType DisposalType,
    DisposalStatus Status,
    DateTime DisposalDate,
    decimal NetBookValueAtDisposal,
    decimal? SaleProceeds,
    decimal GainOrLossOnDisposal,
    string? BuyerName
);
