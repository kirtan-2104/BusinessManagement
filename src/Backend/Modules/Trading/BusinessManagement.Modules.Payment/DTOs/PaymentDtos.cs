using BusinessManagement.Modules.Payment.Entities;

namespace BusinessManagement.Modules.Payment.DTOs;

public record PaymentAllocationInputDto(
    Guid PurchaseBillId,
    decimal AllocatedAmount
);

public record CreateSupplierPaymentDto(
    Guid BranchId,
    Guid SupplierId,
    DateTime PaymentDate,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string Currency = "INR",
    string? ReferenceNumber = null,
    string? Notes = null,
    List<PaymentAllocationInputDto>? Allocations = null
);

public record PaymentAllocationDto(
    Guid Id,
    Guid PurchaseBillId,
    string? BillNumber,
    string? SupplierInvoiceNumber,
    decimal AllocatedAmount
);

public record SupplierPaymentDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid SupplierId,
    string? SupplierName,
    string PaymentNumber,
    DateTime PaymentDate,
    decimal Amount,
    decimal AllocatedAmount,
    decimal UnallocatedAmount,
    string Currency,
    PaymentMethod PaymentMethod,
    string PaymentMethodName,
    string? ReferenceNumber,
    string? Notes,
    bool IsReversed,
    string? ReversalReason,
    DateTime? ReversedAt,
    string? ReversedBy,
    DateTime CreatedAt,
    string CreatedBy,
    List<PaymentAllocationDto> Allocations
);

public record ReverseSupplierPaymentDto(
    string Reason
);

#region Customer Receipt DTOs

public record CustomerReceiptAllocationInputDto(
    Guid SalesInvoiceId,
    decimal AllocatedAmount
);

public record CreateCustomerReceiptDto(
    Guid BranchId,
    Guid CustomerId,
    DateTime ReceiptDate,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string Currency = "INR",
    string? ReferenceNumber = null,
    string? Notes = null,
    List<CustomerReceiptAllocationInputDto>? Allocations = null
);

public record CustomerReceiptAllocationDto(
    Guid Id,
    Guid SalesInvoiceId,
    string? InvoiceNumber,
    decimal AllocatedAmount
);

public record CustomerReceiptDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid CustomerId,
    string? CustomerName,
    string ReceiptNumber,
    DateTime ReceiptDate,
    decimal Amount,
    decimal AllocatedAmount,
    decimal UnallocatedAmount,
    string Currency,
    PaymentMethod PaymentMethod,
    string PaymentMethodName,
    string? ReferenceNumber,
    string? Notes,
    bool IsReversed,
    string? ReversalReason,
    DateTime? ReversedAt,
    string? ReversedBy,
    DateTime CreatedAt,
    string CreatedBy,
    List<CustomerReceiptAllocationDto> Allocations
);

public record ReverseCustomerReceiptDto(
    string Reason
);

#endregion

