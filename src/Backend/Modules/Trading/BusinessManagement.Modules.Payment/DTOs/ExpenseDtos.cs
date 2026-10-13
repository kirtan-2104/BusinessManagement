using BusinessManagement.Modules.Payment.Entities;

namespace BusinessManagement.Modules.Payment.DTOs;

public record CreateExpenseCategoryDto(
    string Name,
    string Code,
    string? Description = null
);

public record UpdateExpenseCategoryDto(
    string Name,
    string? Description = null,
    bool IsActive = true
);

public record ExpenseCategoryDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    bool IsActive,
    DateTime CreatedAt
);

public record CreateExpenseDto(
    Guid BranchId,
    Guid ExpenseCategoryId,
    DateTime ExpenseDate,
    decimal Amount,
    decimal TaxAmount = 0m,
    PaymentMethod PaymentMethod = PaymentMethod.Cash,
    string Currency = "INR",
    string? PaidTo = null,
    string? ReferenceNumber = null,
    string? Description = null,
    string? ReceiptAttachmentUrl = null
);

public record ExpenseEntryDto(
    Guid Id,
    Guid BranchId,
    string? BranchName,
    Guid ExpenseCategoryId,
    string ExpenseCategoryName,
    string ExpenseCategoryCode,
    string ExpenseNumber,
    DateTime ExpenseDate,
    decimal Amount,
    decimal TaxAmount,
    decimal TotalAmount,
    string Currency,
    PaymentMethod PaymentMethod,
    string PaymentMethodName,
    string? PaidTo,
    string? ReferenceNumber,
    string? Description,
    string? ReceiptAttachmentUrl,
    ExpenseStatus Status,
    string StatusName,
    string? ApprovedBy,
    DateTime? ApprovedAt,
    string? CancellationReason,
    string? CancelledBy,
    DateTime? CancelledAt,
    DateTime CreatedAt,
    string CreatedBy
);

public record ExpenseFilterDto(
    Guid? BranchId = null,
    Guid? ExpenseCategoryId = null,
    ExpenseStatus? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null
);

public record ExpenseCategoryBreakdownDto(
    Guid ExpenseCategoryId,
    string ExpenseCategoryName,
    string ExpenseCategoryCode,
    decimal TotalAmount,
    int VoucherCount,
    decimal Percentage
);

public record ExpenseAnalyticsDto(
    decimal TotalExpense,
    decimal TotalTax,
    int VoucherCount,
    DateTime FromDate,
    DateTime ToDate,
    List<ExpenseCategoryBreakdownDto> Categories
);

public record CancelExpenseDto(
    string Reason
);
