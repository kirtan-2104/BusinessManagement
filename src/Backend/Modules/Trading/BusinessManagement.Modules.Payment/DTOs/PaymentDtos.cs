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
    string Currency,
    PaymentMethod PaymentMethod,
    string PaymentMethodName,
    string? ReferenceNumber,
    string? Notes,
    DateTime CreatedAt,
    string CreatedBy,
    List<PaymentAllocationDto> Allocations
);
