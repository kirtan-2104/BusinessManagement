using BusinessManagement.Modules.Purchase.Entities;

namespace BusinessManagement.Modules.Purchase.DTOs;

public record CreateGoodsReceiptItemDto(
    Guid ProductId,
    decimal ReceivedQty,
    string UnitCode,
    decimal? ReceivedBags = null,
    string? BatchNumber = null,
    string? Remarks = null
);

public record CreateGoodsReceiptDto(
    Guid BranchId,
    Guid WarehouseId,
    Guid SupplierId,
    DateTime ReceivedDate,
    Guid? PurchaseOrderId = null,
    string? ChallanNumber = null,
    string? VehicleNumber = null,
    string? Notes = null,
    List<CreateGoodsReceiptItemDto>? Items = null
);

public record GoodsReceiptItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal ReceivedQty,
    string UnitCode,
    decimal? ReceivedBags,
    string? BatchNumber,
    string? Remarks
);

public record GoodsReceiptDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid WarehouseId,
    string? WarehouseName,
    Guid SupplierId,
    string? SupplierName,
    Guid? PurchaseOrderId,
    string? PurchaseOrderNumber,
    string GrnNumber,
    DateTime ReceivedDate,
    string? ChallanNumber,
    string? VehicleNumber,
    GoodsReceiptStatus Status,
    string StatusName,
    string? InspectedBy,
    string? InspectionNotes,
    DateTime? PostedAt,
    string? PostedBy,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<GoodsReceiptItemDto> Items
);

public record InspectGoodsReceiptDto(
    string InspectedBy,
    string? InspectionNotes
);
