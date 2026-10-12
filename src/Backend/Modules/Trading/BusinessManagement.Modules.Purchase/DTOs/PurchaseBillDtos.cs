using BusinessManagement.Modules.Purchase.Entities;

namespace BusinessManagement.Modules.Purchase.DTOs;

public record CreatePurchaseBillItemDto(
    Guid ProductId,
    decimal Quantity,
    string UnitCode,
    decimal UnitPrice,
    decimal DiscountPercent = 0m,
    decimal TaxPercent = 18m
);

public record CreatePurchaseBillDto(
    Guid BranchId,
    Guid SupplierId,
    string SupplierInvoiceNumber,
    DateTime BillDate,
    DateTime DueDate,
    Guid? GoodsReceiptNoteId = null,
    Guid? PurchaseOrderId = null,
    string Currency = "INR",
    string? Notes = null,
    List<CreatePurchaseBillItemDto>? Items = null
);

public record PurchaseBillItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal Quantity,
    string UnitCode,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal TaxPercent,
    decimal LineTotalBeforeTax,
    decimal CgstAmount,
    decimal SgstAmount,
    decimal IgstAmount,
    decimal TotalTaxAmount,
    decimal LineTotal
);

public record PurchaseBillDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid SupplierId,
    string? SupplierName,
    Guid? GoodsReceiptNoteId,
    string? GoodsReceiptNumber,
    Guid? PurchaseOrderId,
    string? PurchaseOrderNumber,
    string BillNumber,
    string SupplierInvoiceNumber,
    DateTime BillDate,
    DateTime DueDate,
    string Currency,
    PurchaseBillStatus Status,
    string StatusName,
    decimal SubTotal,
    decimal CgstAmount,
    decimal SgstAmount,
    decimal IgstAmount,
    decimal TotalTaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceDue,
    DateTime? PostedAt,
    string? PostedBy,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<PurchaseBillItemDto> Items
);
