using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payment.Entities;

public class ExpenseEntry : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid ExpenseCategoryId { get; private set; }
    public string ExpenseNumber { get; private set; } = string.Empty;
    public DateTime ExpenseDate { get; private set; }
    public decimal Amount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = "INR";
    public PaymentMethod PaymentMethod { get; private set; }
    public string? PaidTo { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? Description { get; private set; }
    public string? ReceiptAttachmentUrl { get; private set; }
    public ExpenseStatus Status { get; private set; }

    public string? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public string? CancelledBy { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigation
    public ExpenseCategory ExpenseCategory { get; private set; } = null!;

    protected ExpenseEntry() { }

    public ExpenseEntry(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid expenseCategoryId,
        string expenseNumber,
        DateTime expenseDate,
        decimal amount,
        decimal taxAmount,
        PaymentMethod paymentMethod,
        string currency = "INR",
        string? paidTo = null,
        string? referenceNumber = null,
        string? description = null,
        string? receiptAttachmentUrl = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (expenseCategoryId == Guid.Empty) throw new ArgumentException("ExpenseCategoryId cannot be empty.", nameof(expenseCategoryId));
        if (string.IsNullOrWhiteSpace(expenseNumber)) throw new ArgumentException("ExpenseNumber cannot be empty.", nameof(expenseNumber));
        if (amount <= 0) throw new ArgumentException("Expense amount must be positive.", nameof(amount));
        if (taxAmount < 0) throw new ArgumentException("Tax amount cannot be negative.", nameof(taxAmount));

        TenantId = tenantId;
        BranchId = branchId;
        ExpenseCategoryId = expenseCategoryId;
        ExpenseNumber = expenseNumber.Trim().ToUpperInvariant();
        ExpenseDate = expenseDate;
        Amount = Math.Round(amount, 2);
        TaxAmount = Math.Round(taxAmount, 2);
        TotalAmount = Math.Round(Amount + TaxAmount, 2);
        PaymentMethod = paymentMethod;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        PaidTo = paidTo?.Trim();
        ReferenceNumber = referenceNumber?.Trim();
        Description = description?.Trim();
        ReceiptAttachmentUrl = receiptAttachmentUrl?.Trim();
        Status = ExpenseStatus.Draft;
    }

    public void Approve(string approvedBy)
    {
        if (Status != ExpenseStatus.Draft)
            throw new InvalidOperationException($"Cannot approve expense with status {Status}.");

        Status = ExpenseStatus.Approved;
        ApprovedBy = string.IsNullOrWhiteSpace(approvedBy) ? "SYSTEM" : approvedBy;
        ApprovedAt = DateTime.UtcNow;
    }

    public void MarkAsPaid()
    {
        if (Status != ExpenseStatus.Approved && Status != ExpenseStatus.Draft)
            throw new InvalidOperationException($"Cannot mark expense as paid with status {Status}.");

        Status = ExpenseStatus.Paid;
    }

    public void Cancel(string reason, string cancelledBy)
    {
        if (Status == ExpenseStatus.Cancelled)
            throw new InvalidOperationException("Expense is already cancelled.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Cancellation reason is required.", nameof(reason));

        Status = ExpenseStatus.Cancelled;
        CancellationReason = reason.Trim();
        CancelledBy = string.IsNullOrWhiteSpace(cancelledBy) ? "SYSTEM" : cancelledBy;
        CancelledAt = DateTime.UtcNow;
    }
}
