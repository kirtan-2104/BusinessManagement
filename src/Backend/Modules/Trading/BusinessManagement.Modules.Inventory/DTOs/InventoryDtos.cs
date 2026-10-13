using BusinessManagement.Modules.Inventory.Entities;

namespace BusinessManagement.Modules.Inventory.DTOs;

// --- Transfers ---
public record CreateWarehouseTransferItemDto(
    Guid ProductId,
    decimal Quantity,
    string UnitCode,
    decimal? SecondaryQuantity = null,
    string? SecondaryUnitCode = null,
    string? BatchNumber = null
);

public record CreateWarehouseTransferDto(
    Guid SourceWarehouseId,
    Guid DestinationWarehouseId,
    DateTime TransferDate,
    string? Notes,
    List<CreateWarehouseTransferItemDto> Items
);

public record WarehouseTransferItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal Quantity,
    string UnitCode,
    decimal? SecondaryQuantity,
    string? SecondaryUnitCode,
    string? BatchNumber
);

public record WarehouseTransferDto(
    Guid Id,
    string TransferNumber,
    Guid SourceWarehouseId,
    string? SourceWarehouseName,
    Guid DestinationWarehouseId,
    string? DestinationWarehouseName,
    DateTime TransferDate,
    TransferStatus Status,
    string StatusName,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<WarehouseTransferItemDto> Items
);

// --- Adjustments ---
public record CreateStockAdjustmentItemDto(
    Guid ProductId,
    decimal QuantityChange, // positive or negative
    string UnitCode,
    decimal? SecondaryQuantityChange = null,
    string? SecondaryUnitCode = null,
    string? BatchNumber = null,
    decimal UnitCost = 0m,
    string? LineNotes = null
);

public record CreateStockAdjustmentDto(
    Guid WarehouseId,
    DateTime AdjustmentDate,
    AdjustmentReason Reason,
    string? ReasonDetails,
    string? Notes,
    List<CreateStockAdjustmentItemDto> Items
);

public record StockAdjustmentItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal QuantityChange,
    string UnitCode,
    decimal? SecondaryQuantityChange,
    string? SecondaryUnitCode,
    string? BatchNumber,
    decimal UnitCost,
    string? LineNotes
);

public record StockAdjustmentDto(
    Guid Id,
    string AdjustmentNumber,
    Guid WarehouseId,
    string? WarehouseName,
    DateTime AdjustmentDate,
    AdjustmentReason Reason,
    string ReasonName,
    string? ReasonDetails,
    AdjustmentStatus Status,
    string StatusName,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<StockAdjustmentItemDto> Items
);

// --- Opening Balance ---
public record RecordOpeningBalanceDto(
    Guid WarehouseId,
    Guid ProductId,
    decimal Quantity,
    string UnitCode,
    decimal? SecondaryQuantity = null,
    string? SecondaryUnitCode = null,
    string? BatchNumber = null,
    decimal UnitCost = 0m,
    DateTime? AsOfDate = null,
    string? Notes = null
);

// --- Stock Catalog & Lookup ---
public record ProductStockSummaryDto(
    Guid ProductId,
    string ProductCode,
    string ProductName,
    Guid? CategoryId,
    string? CategoryName,
    Guid WarehouseId,
    string WarehouseName,
    string? BranchName,
    decimal Quantity,
    string UnitCode,
    decimal? SecondaryQuantity,
    string? SecondaryUnitCode,
    decimal PurchasePrice,
    decimal TotalValuation
);

// --- Ledger & Drilldown ---
public record StockLedgerEntryDto(
    Guid Id,
    DateTime MovementDate,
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
    decimal RunningBalance,
    decimal UnitCost,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy
);

public record StockLedgerReportDto(
    Guid WarehouseId,
    string WarehouseName,
    Guid ProductId,
    string ProductName,
    string ProductCode,
    string UnitCode,
    decimal OpeningBalance,
    decimal ClosingBalance,
    List<StockLedgerEntryDto> Entries
);

// --- Reconciliation Report ---
public record StockReconciliationItemDto(
    Guid WarehouseId,
    string WarehouseName,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    string UnitCode,
    decimal OpeningBalance,
    decimal PurchaseReceipts,
    decimal TransfersIn,
    decimal TransfersOut,
    decimal Adjustments,
    decimal SalesIssues,
    decimal Returns,
    decimal CalculatedStock,
    decimal Valuation
);

public record StockReconciliationReportDto(
    DateTime AsOfDate,
    Guid? WarehouseId,
    string? WarehouseName,
    decimal TotalInventoryValuation,
    List<StockReconciliationItemDto> Items
);
