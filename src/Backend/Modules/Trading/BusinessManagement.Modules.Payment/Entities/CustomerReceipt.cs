using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payment.Entities;

public class CustomerReceipt : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<CustomerReceiptAllocation> _allocations = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public DateTime ReceiptDate { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "INR";
    public PaymentMethod PaymentMethod { get; private set; }
    public string? ReferenceNumber { get; private set; } // Cheque #, UTR, UPI Txn ID
    public string? Notes { get; private set; }

    public bool IsReversed { get; private set; }
    public string? ReversalReason { get; private set; }
    public DateTime? ReversedAt { get; private set; }
    public string? ReversedBy { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public IReadOnlyCollection<CustomerReceiptAllocation> Allocations => _allocations.AsReadOnly();

    public decimal AllocatedAmount => _allocations.Sum(a => a.AllocatedAmount);
    public decimal UnallocatedAmount => Amount - AllocatedAmount;

    protected CustomerReceipt() { }

    public CustomerReceipt(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid customerId,
        string receiptNumber,
        DateTime receiptDate,
        decimal amount,
        PaymentMethod paymentMethod,
        string currency = "INR",
        string? referenceNumber = null,
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (customerId == Guid.Empty) throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(receiptNumber)) throw new ArgumentException("ReceiptNumber cannot be empty.", nameof(receiptNumber));
        if (amount <= 0) throw new ArgumentException("Receipt amount must be positive.", nameof(amount));

        TenantId = tenantId;
        BranchId = branchId;
        CustomerId = customerId;
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        ReceiptDate = receiptDate;
        Amount = amount;
        PaymentMethod = paymentMethod;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        ReferenceNumber = referenceNumber?.Trim();
        Notes = notes?.Trim();
        IsReversed = false;
    }

    public void AddAllocation(Guid salesInvoiceId, decimal allocatedAmount)
    {
        if (IsReversed)
            throw new InvalidOperationException("Cannot allocate to a reversed customer receipt.");
        if (salesInvoiceId == Guid.Empty)
            throw new ArgumentException("SalesInvoiceId cannot be empty.", nameof(salesInvoiceId));
        if (allocatedAmount <= 0)
            throw new ArgumentException("Allocated amount must be positive.", nameof(allocatedAmount));

        var currentTotal = _allocations.Sum(a => a.AllocatedAmount);
        if (currentTotal + allocatedAmount > Amount)
            throw new InvalidOperationException($"Total allocated amount {currentTotal + allocatedAmount:F2} cannot exceed receipt amount {Amount:F2}.");

        var allocation = new CustomerReceiptAllocation(
            id: Guid.NewGuid(),
            tenantId: TenantId,
            customerReceiptId: Id,
            salesInvoiceId: salesInvoiceId,
            allocatedAmount: allocatedAmount
        );

        _allocations.Add(allocation);
    }

    public void Reverse(string reason, string reversedBy)
    {
        if (IsReversed)
            throw new InvalidOperationException("Customer receipt is already reversed.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reversal reason is required.", nameof(reason));

        IsReversed = true;
        ReversalReason = reason.Trim();
        ReversedAt = DateTime.UtcNow;
        ReversedBy = string.IsNullOrWhiteSpace(reversedBy) ? "SYSTEM" : reversedBy.Trim();
    }
}

public class CustomerReceiptAllocation : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid CustomerReceiptId { get; private set; }
    public Guid SalesInvoiceId { get; private set; }
    public decimal AllocatedAmount { get; private set; }

    // Navigation
    public CustomerReceipt CustomerReceipt { get; private set; } = null!;

    protected CustomerReceiptAllocation() { }

    public CustomerReceiptAllocation(
        Guid id,
        Guid tenantId,
        Guid customerReceiptId,
        Guid salesInvoiceId,
        decimal allocatedAmount) : base(id)
    {
        TenantId = tenantId;
        CustomerReceiptId = customerReceiptId;
        SalesInvoiceId = salesInvoiceId;
        AllocatedAmount = allocatedAmount;
    }
}
