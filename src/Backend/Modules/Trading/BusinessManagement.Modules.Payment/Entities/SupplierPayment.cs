using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payment.Entities;

public class SupplierPayment : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<PaymentAllocation> _allocations = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid SupplierId { get; private set; }
    public string PaymentNumber { get; private set; } = string.Empty;
    public DateTime PaymentDate { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "INR";
    public PaymentMethod PaymentMethod { get; private set; }
    public string? ReferenceNumber { get; private set; }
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

    public IReadOnlyCollection<PaymentAllocation> Allocations => _allocations.AsReadOnly();

    public decimal AllocatedAmount => _allocations.Sum(a => a.AllocatedAmount);
    public decimal UnallocatedAmount => Amount - AllocatedAmount;

    protected SupplierPayment() { }

    public SupplierPayment(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid supplierId,
        string paymentNumber,
        DateTime paymentDate,
        decimal amount,
        PaymentMethod paymentMethod,
        string currency = "INR",
        string? referenceNumber = null,
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (supplierId == Guid.Empty) throw new ArgumentException("SupplierId cannot be empty.", nameof(supplierId));
        if (string.IsNullOrWhiteSpace(paymentNumber)) throw new ArgumentException("PaymentNumber cannot be empty.", nameof(paymentNumber));
        if (amount <= 0) throw new ArgumentException("Payment amount must be positive.", nameof(amount));

        TenantId = tenantId;
        BranchId = branchId;
        SupplierId = supplierId;
        PaymentNumber = paymentNumber.Trim().ToUpperInvariant();
        PaymentDate = paymentDate;
        Amount = amount;
        PaymentMethod = paymentMethod;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        ReferenceNumber = referenceNumber?.Trim();
        Notes = notes?.Trim();
        IsReversed = false;
    }

    public void AddAllocation(Guid purchaseBillId, decimal allocatedAmount)
    {
        if (IsReversed)
            throw new InvalidOperationException("Cannot allocate to a reversed supplier payment.");
        if (purchaseBillId == Guid.Empty)
            throw new ArgumentException("PurchaseBillId cannot be empty.", nameof(purchaseBillId));
        if (allocatedAmount <= 0)
            throw new ArgumentException("Allocated amount must be positive.", nameof(allocatedAmount));

        var currentTotal = _allocations.Sum(a => a.AllocatedAmount);
        if (currentTotal + allocatedAmount > Amount)
            throw new InvalidOperationException($"Total allocated amount {currentTotal + allocatedAmount:F2} cannot exceed payment amount {Amount:F2}.");

        var allocation = new PaymentAllocation(
            id: Guid.NewGuid(),
            tenantId: TenantId,
            supplierPaymentId: Id,
            purchaseBillId: purchaseBillId,
            allocatedAmount: allocatedAmount
        );

        _allocations.Add(allocation);
    }

    public void Reverse(string reason, string reversedBy)
    {
        if (IsReversed)
            throw new InvalidOperationException("Supplier payment is already reversed.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reversal reason is required.", nameof(reason));

        IsReversed = true;
        ReversalReason = reason.Trim();
        ReversedBy = string.IsNullOrWhiteSpace(reversedBy) ? "SYSTEM" : reversedBy;
        ReversedAt = DateTime.UtcNow;
    }
}

public class PaymentAllocation : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid SupplierPaymentId { get; private set; }
    public Guid PurchaseBillId { get; private set; }
    public decimal AllocatedAmount { get; private set; }

    // Navigation
    public SupplierPayment SupplierPayment { get; private set; } = null!;

    protected PaymentAllocation() { }

    public PaymentAllocation(
        Guid id,
        Guid tenantId,
        Guid supplierPaymentId,
        Guid purchaseBillId,
        decimal allocatedAmount) : base(id)
    {
        TenantId = tenantId;
        SupplierPaymentId = supplierPaymentId;
        PurchaseBillId = purchaseBillId;
        AllocatedAmount = allocatedAmount;
    }
}
