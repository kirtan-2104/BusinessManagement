using BusinessManagement.Modules.Purchase.Entities;

namespace BusinessManagement.Modules.Purchase.DTOs;

public record CreatePurchaseOrderItemDto(
    Guid ProductId,
    decimal OrderedQty,
    string UnitCode,
    decimal UnitPrice,
    decimal DiscountPercent = 0m,
    decimal TaxPercent = 18m
);

public record CreatePurchaseOrderDto(
    Guid BranchId,
    Guid SupplierId,
    DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    string Currency = "INR",
    string? Notes = null,
    List<CreatePurchaseOrderItemDto>? Items = null
);

public record UpdatePurchaseOrderDto(
    DateTime? ExpectedDeliveryDate,
    string? Notes,
    List<CreatePurchaseOrderItemDto>? Items
);

public record PurchaseOrderItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal OrderedQty,
    decimal ReceivedQty,
    string UnitCode,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal TaxPercent,
    decimal LineTotalBeforeTax,
    decimal TaxAmount,
    decimal LineTotal
);

public record PurchaseOrderDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid SupplierId,
    string? SupplierName,
    string OrderNumber,
    DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    string Currency,
    PurchaseOrderStatus Status,
    string StatusName,
    decimal SubTotal,
    decimal TotalTaxAmount,
    decimal TotalAmount,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<PurchaseOrderItemDto> Items
);
