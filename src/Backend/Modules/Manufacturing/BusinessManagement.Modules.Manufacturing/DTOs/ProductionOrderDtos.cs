using BusinessManagement.Modules.Manufacturing.Entities;

namespace BusinessManagement.Modules.Manufacturing.DTOs;

public record CreateProductionOrderRequest(
    Guid BomId,
    decimal PlannedQuantity,
    Guid SourceRawWarehouseId,
    Guid TargetFinishedWarehouseId,
    DateTime ScheduledStartDate,
    DateTime ScheduledEndDate,
    string? Notes = null
);

public record ProductionOrderDto(
    Guid Id,
    string OrderNumber,
    Guid BomId,
    string BomCode,
    Guid FinishedGoodProductId,
    string FinishedGoodProductCode,
    string FinishedGoodProductName,
    decimal PlannedQuantity,
    decimal CompletedQuantity,
    decimal ScrappedQuantity,
    string UnitCode,
    Guid SourceRawWarehouseId,
    Guid TargetFinishedWarehouseId,
    DateTime ScheduledStartDate,
    DateTime ScheduledEndDate,
    DateTime? ActualStartDate,
    DateTime? ActualEndDate,
    ProductionOrderStatus Status,
    string? Notes
);

public record IssueMaterialItemRequest(
    Guid RawMaterialProductId,
    decimal Quantity,
    decimal? UnitCost = null
);

public record IssueMaterialsRequest(
    List<IssueMaterialItemRequest>? CustomItems = null,
    string? Notes = null
);

public record ProductionIssueDto(
    Guid Id,
    string IssueNumber,
    Guid ProductionOrderId,
    Guid SourceWarehouseId,
    DateTime IssueDate,
    IssueStatus Status,
    decimal TotalMaterialCost,
    string? Notes,
    List<ProductionIssueItemDto> Items
);

public record ProductionIssueItemDto(
    Guid Id,
    Guid RawMaterialProductId,
    string RawMaterialProductCode,
    string RawMaterialProductName,
    decimal QuantityIssued,
    string UnitCode,
    decimal UnitCost,
    decimal TotalCost
);

public record CompleteProductionRequest(
    decimal CompletedQuantity,
    decimal ScrappedQuantity = 0m,
    string? BatchNumber = null,
    string? Notes = null
);

public record ProductionReceiptDto(
    Guid Id,
    string ReceiptNumber,
    Guid ProductionOrderId,
    Guid FinishedGoodProductId,
    string FinishedGoodProductCode,
    string FinishedGoodProductName,
    decimal QuantityProduced,
    string UnitCode,
    decimal UnitCost,
    decimal TotalCost,
    string? BatchNumber,
    Guid TargetWarehouseId,
    DateTime ReceiptDate,
    string? Notes
);

public record ProductionCostSheetDto(
    Guid OrderId,
    string OrderNumber,
    string FinishedGoodProductName,
    decimal PlannedQuantity,
    decimal CompletedQuantity,
    decimal TotalRawMaterialCost,
    decimal TotalLaborCost,
    decimal TotalOverheadCost,
    decimal TotalProductionCost,
    decimal ActualUnitCost,
    decimal StandardUnitCost,
    decimal CostVariance
);
