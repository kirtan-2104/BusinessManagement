using BusinessManagement.Modules.Sales.Entities;

namespace BusinessManagement.Modules.Sales.DTOs;

#region Sales Order DTOs

public record SalesOrderItemInputDto(
    Guid ProductId,
    decimal OrderedQty,
    string UnitCode,
    decimal UnitPrice,
    decimal DiscountPercent = 0m,
    decimal TaxPercent = 18m,
    decimal? SecondaryQty = null,
    string? SecondaryUnitCode = null
);

public record CreateSalesOrderDto(
    Guid BranchId,
    Guid CustomerId,
    DateTime OrderDate,
    DateTime? DeliveryDate = null,
    string Currency = "INR",
    string? Notes = null,
    List<SalesOrderItemInputDto>? Items = null
);

public record SalesOrderItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal OrderedQty,
    decimal DeliveredQty,
    decimal InvoicedQty,
    string UnitCode,
    decimal? SecondaryQty,
    string? SecondaryUnitCode,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal TaxPercent,
    decimal LineTotalBeforeTax,
    decimal TaxAmount,
    decimal LineTotal
);

public record SalesOrderDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid CustomerId,
    string? CustomerName,
    string OrderNumber,
    DateTime OrderDate,
    DateTime? DeliveryDate,
    string Currency,
    SalesOrderStatus Status,
    string StatusName,
    decimal SubTotal,
    decimal TotalTaxAmount,
    decimal TotalAmount,
    string? Notes,
    string? CancellationReason,
    DateTime CreatedAt,
    string CreatedBy,
    List<SalesOrderItemDto> Items
);

public record CustomerCreditStatusDto(
    Guid CustomerId,
    string CustomerName,
    decimal CreditLimit,
    decimal TotalOutstanding,
    decimal PendingOrdersTotal,
    decimal TotalExposure,
    decimal AvailableCredit,
    bool IsLimitExceeded
);

#endregion

#region Delivery Note DTOs

public record DeliveryNoteItemInputDto(
    Guid ProductId,
    decimal DispatchedQty,
    string UnitCode,
    decimal? SecondaryQty = null,
    string? SecondaryUnitCode = null,
    string? BatchNumber = null
);

public record CreateDeliveryNoteDto(
    Guid BranchId,
    Guid WarehouseId,
    Guid CustomerId,
    DateTime DeliveryDate,
    Guid? SalesOrderId = null,
    string? VehicleNumber = null,
    string? TransporterName = null,
    string? Notes = null,
    List<DeliveryNoteItemInputDto>? Items = null
);

public record DeliveryNoteItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal DispatchedQty,
    string UnitCode,
    decimal? SecondaryQty,
    string? SecondaryUnitCode,
    string? BatchNumber
);

public record DeliveryNoteDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid WarehouseId,
    string? WarehouseName,
    Guid CustomerId,
    string? CustomerName,
    Guid? SalesOrderId,
    string? SalesOrderNumber,
    string DeliveryNumber,
    DateTime DeliveryDate,
    DeliveryStatus Status,
    string StatusName,
    string? VehicleNumber,
    string? TransporterName,
    string? DispatchedBy,
    DateTime? DispatchedAt,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<DeliveryNoteItemDto> Items
);

#endregion

#region Sales Invoice DTOs

public record SalesInvoiceItemInputDto(
    Guid ProductId,
    decimal Quantity,
    string UnitCode,
    decimal UnitPrice,
    decimal DiscountPercent = 0m,
    decimal TaxPercent = 18m,
    decimal? SecondaryQuantity = null,
    string? SecondaryUnitCode = null
);

public record CreateSalesInvoiceDto(
    Guid BranchId,
    Guid CustomerId,
    DateTime InvoiceDate,
    DateTime DueDate,
    Guid? SalesOrderId = null,
    Guid? DeliveryNoteId = null,
    string Currency = "INR",
    string? Notes = null,
    List<SalesInvoiceItemInputDto>? Items = null
);

public record SalesInvoiceItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal Quantity,
    string UnitCode,
    decimal? SecondaryQuantity,
    string? SecondaryUnitCode,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal TaxPercent,
    string? HsnCode,
    decimal TaxableAmount,
    decimal CgstRate,
    decimal CgstAmount,
    decimal SgstRate,
    decimal SgstAmount,
    decimal IgstRate,
    decimal IgstAmount,
    decimal LineTotal
);

public record SalesInvoiceDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid CustomerId,
    string? CustomerName,
    Guid? SalesOrderId,
    string? SalesOrderNumber,
    Guid? DeliveryNoteId,
    string? DeliveryNumber,
    string InvoiceNumber,
    DateTime InvoiceDate,
    DateTime DueDate,
    string Currency,
    string PlaceOfSupplyStateCode,
    string? CustomerGstNumber,
    bool IsInterState,
    decimal SubTotal,
    decimal CgstAmount,
    decimal SgstAmount,
    decimal IgstAmount,
    decimal TotalTaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal OutstandingBalance,
    SalesInvoiceStatus Status,
    string StatusName,
    DateTime? PostedAt,
    string? PostedBy,
    string? Notes,
    string? CancellationReason,
    DateTime CreatedAt,
    string CreatedBy,
    List<SalesInvoiceItemDto> Items
);

#endregion

#region Sales Return DTOs

public record SalesReturnItemInputDto(
    Guid ProductId,
    decimal ReturnQty,
    string UnitCode,
    decimal UnitPrice,
    decimal TaxPercent = 18m,
    decimal? SecondaryQty = null,
    string? SecondaryUnitCode = null,
    string? BatchNumber = null
);

public record CreateSalesReturnDto(
    Guid BranchId,
    Guid WarehouseId,
    Guid CustomerId,
    DateTime ReturnDate,
    string Reason,
    Guid? SalesInvoiceId = null,
    Guid? DeliveryNoteId = null,
    string? Notes = null,
    List<SalesReturnItemInputDto>? Items = null
);

public record SalesReturnItemDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? ProductCode,
    decimal ReturnQty,
    string UnitCode,
    decimal UnitPrice,
    decimal TaxPercent,
    decimal CreditAmount,
    decimal? SecondaryQty,
    string? SecondaryUnitCode,
    string? BatchNumber
);

public record SalesReturnDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid WarehouseId,
    string? WarehouseName,
    Guid CustomerId,
    string? CustomerName,
    Guid? SalesInvoiceId,
    string? SalesInvoiceNumber,
    Guid? DeliveryNoteId,
    string? DeliveryNumber,
    string ReturnNumber,
    DateTime ReturnDate,
    SalesReturnStatus Status,
    string StatusName,
    decimal SubTotal,
    decimal TotalTaxAmount,
    decimal TotalCreditAmount,
    string Reason,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<SalesReturnItemDto> Items
);

#endregion
