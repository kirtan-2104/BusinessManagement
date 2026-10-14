using BusinessManagement.Modules.Retail.Entities;

namespace BusinessManagement.Modules.Retail.DTOs;

public record CheckoutCartItemRequest(
    Guid ProductId,
    decimal Quantity,
    decimal? UnitPrice = null,
    decimal? DiscountAmount = null
);

public record CheckoutPaymentRequest(
    PosPaymentMethod PaymentMethod,
    decimal Amount,
    string? ReferenceNumber = null
);

public record CheckoutRequest(
    Guid ShiftId,
    Guid? CustomerId,
    string? CustomerName,
    string? CustomerPhone,
    string? PromoCode,
    List<CheckoutCartItemRequest> Items,
    List<CheckoutPaymentRequest> Payments,
    string? Notes = null
);

public record PosTransactionDto(
    Guid Id,
    string ReceiptNumber,
    Guid ShiftId,
    string RegisterCode,
    string CashierName,
    Guid? CustomerId,
    string CustomerName,
    string? CustomerPhone,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal RoundedAdjustment,
    PosTransactionStatus Status,
    DateTime TransactionDate,
    string? Notes,
    List<PosTransactionItemDto> Items,
    List<PosPaymentDto> Payments
);

public record PosTransactionItemDto(
    Guid Id,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    string? Barcode,
    string UnitCode,
    decimal UnitPrice,
    decimal Quantity,
    decimal DiscountAmount,
    decimal TaxRate,
    decimal TaxAmount,
    decimal TotalPrice
);

public record PosPaymentDto(
    Guid Id,
    PosPaymentMethod PaymentMethod,
    decimal Amount,
    string? ReferenceNumber,
    DateTime PaymentDate
);

public record VoidTransactionRequest(
    string Reason
);
