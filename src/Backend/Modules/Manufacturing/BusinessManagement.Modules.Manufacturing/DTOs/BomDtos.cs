using BusinessManagement.Modules.Manufacturing.Entities;

namespace BusinessManagement.Modules.Manufacturing.DTOs;

public record CreateBomItemRequest(
    Guid RawMaterialProductId,
    decimal QuantityPerBatch,
    string UnitCode,
    decimal ScrapPercent = 0m,
    decimal EstimatedUnitCost = 0m
);

public record CreateBomRequest(
    Guid FinishedGoodProductId,
    string BomCode,
    string Name,
    decimal OutputQuantity,
    string UnitCode,
    decimal LaborCostPerBatch,
    decimal OverheadCostPerBatch,
    List<CreateBomItemRequest> Items,
    string? Notes = null
);

public record BomDto(
    Guid Id,
    Guid FinishedGoodProductId,
    string FinishedGoodProductCode,
    string FinishedGoodProductName,
    string BomCode,
    string Name,
    decimal OutputQuantity,
    string UnitCode,
    decimal LaborCostPerBatch,
    decimal OverheadCostPerBatch,
    decimal TotalBatchCost,
    decimal UnitCost,
    BomStatus Status,
    string? Notes,
    List<BomItemDto> Items
);

public record BomItemDto(
    Guid Id,
    Guid RawMaterialProductId,
    string RawMaterialProductCode,
    string RawMaterialProductName,
    decimal QuantityPerBatch,
    string UnitCode,
    decimal ScrapPercent,
    decimal EstimatedUnitCost,
    decimal EffectiveQuantityPerBatch,
    decimal LineCost
);
