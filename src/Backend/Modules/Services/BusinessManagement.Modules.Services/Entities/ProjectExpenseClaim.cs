using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Services.Entities;

public class ProjectExpenseClaim : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; private set; }
    public Guid UserId { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public DateTime ExpenseDate { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public bool IsClientBillable { get; private set; } = true;
    public decimal MarkupPercent { get; private set; } = 0m;
    public string Description { get; private set; } = string.Empty;
    public string? ReceiptAttachmentUrl { get; private set; }
    public ExpenseClaimStatus Status { get; private set; } = ExpenseClaimStatus.Draft;
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }

    public decimal BilledAmount => IsClientBillable ? Math.Round(Amount * (1m + MarkupPercent / 100m), 2) : 0m;

    // Navigation
    public virtual Project Project { get; private set; } = null!;

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    private ProjectExpenseClaim() { }

    public ProjectExpenseClaim(
        Guid id,
        Guid tenantId,
        Guid projectId,
        Guid userId,
        string userName,
        DateTime expenseDate,
        string category,
        decimal amount,
        string currency,
        bool isClientBillable,
        decimal markupPercent,
        string description,
        string? receiptAttachmentUrl = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        UserId = userId;
        UserName = string.IsNullOrWhiteSpace(userName) ? throw new ArgumentException("User name required.", nameof(userName)) : userName.Trim();
        ExpenseDate = expenseDate;
        Category = string.IsNullOrWhiteSpace(category) ? throw new ArgumentException("Category required.", nameof(category)) : category.Trim();
        Amount = amount <= 0 ? throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.") : amount;
        Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
        IsClientBillable = isClientBillable;
        MarkupPercent = markupPercent < 0 ? 0 : markupPercent;
        Description = string.IsNullOrWhiteSpace(description) ? throw new ArgumentException("Description required.", nameof(description)) : description.Trim();
        ReceiptAttachmentUrl = receiptAttachmentUrl?.Trim();
        Status = ExpenseClaimStatus.Draft;
    }

    public void Submit()
    {
        if (Status != ExpenseClaimStatus.Draft && Status != ExpenseClaimStatus.Rejected)
            throw new InvalidOperationException($"Cannot submit expense in status {Status}.");

        Status = ExpenseClaimStatus.Submitted;
        RejectionReason = null;
    }

    public void Approve(Guid approverUserId)
    {
        if (Status != ExpenseClaimStatus.Submitted)
            throw new InvalidOperationException("Only submitted expenses can be approved.");

        Status = ExpenseClaimStatus.Approved;
        ApprovedByUserId = approverUserId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (Status != ExpenseClaimStatus.Submitted)
            throw new InvalidOperationException("Only submitted expenses can be rejected.");

        Status = ExpenseClaimStatus.Rejected;
        RejectionReason = reason?.Trim();
    }

    public void MarkBilled(Guid salesInvoiceId)
    {
        if (Status != ExpenseClaimStatus.Approved)
            throw new InvalidOperationException("Only approved expenses can be billed.");

        Status = ExpenseClaimStatus.Billed;
        SalesInvoiceId = salesInvoiceId;
    }
}
