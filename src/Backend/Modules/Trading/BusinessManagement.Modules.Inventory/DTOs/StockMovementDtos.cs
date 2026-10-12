using BusinessManagement.Modules.Inventory.Entities;

namespace BusinessManagement.Modules.Inventory.DTOs;

public record RecordStockMovementDto(
    Guid WarehouseId,
    Guid ProductId,
    MovementType MovementType,
    decimal Quantity,
    string UnitCode,
    string ReferenceType,
    Guid ReferenceId,
    string ReferenceNumber,
    DateTime MovementDate,
    decimal UnitCost = 0m,
    decimal? SecondaryQuantity = null,
    string? SecondaryUnitCode = null,
    string? BatchNumber = null,
    string? Notes = null
);

public record StockMovementDto(
    Guid Id,
    Guid WarehouseId,
    Guid ProductId,
    MovementType MovementType,
    string MovementTypeName,
    decimal Quantity,
    string UnitCode,
    decimal? SecondaryQuantity,
    string? SecondaryUnitCode,
    string? BatchNumber,
    string ReferenceType,
    Guid ReferenceId,
    string ReferenceNumber,
    DateTime MovementDate,
    decimal UnitCost,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy
);

public record WarehouseStockBalanceDto(
    Guid WarehouseId,
    Guid ProductId,
    decimal BalanceQuantity,
    string UnitCode,
    decimal? SecondaryBalanceQuantity,
    string? SecondaryUnitCode
);
