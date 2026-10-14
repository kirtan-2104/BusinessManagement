using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class PosTransaction : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid RegisterId { get; private set; }
    public Guid ShiftId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;

    public Guid? CustomerId { get; private set; }
    public string CustomerName { get; private set; } = "Walk-in Customer";
    public string? CustomerPhone { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal GrandTotal { get; private set; }
    public decimal RoundedAdjustment { get; private set; }

    public PosTransactionStatus Status { get; private set; } = PosTransactionStatus.Completed;
    public DateTime TransactionDate { get; private set; }
    public string? Notes { get; private set; }

    // Navigation collections
    private readonly List<PosTransactionItem> _items = new();
    public IReadOnlyCollection<PosTransactionItem> Items => _items.AsReadOnly();

    private readonly List<PosPayment> _payments = new();
    public IReadOnlyCollection<PosPayment> Payments => _payments.AsReadOnly();

    public PosRegister? Register { get; private set; }
    public PosShift? Shift { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected PosTransaction() { }

    public PosTransaction(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid registerId,
        Guid shiftId,
        string receiptNumber,
        Guid? customerId = null,
        string? customerName = null,
        string? customerPhone = null,
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (registerId == Guid.Empty)
            throw new ArgumentException("RegisterId cannot be empty.", nameof(registerId));
        if (shiftId == Guid.Empty)
            throw new ArgumentException("ShiftId cannot be empty.", nameof(shiftId));
        if (string.IsNullOrWhiteSpace(receiptNumber))
            throw new ArgumentException("ReceiptNumber cannot be empty.", nameof(receiptNumber));

        TenantId = tenantId;
        BranchId = branchId;
        RegisterId = registerId;
        ShiftId = shiftId;
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        CustomerId = customerId;
        CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Walk-in Customer" : customerName.Trim();
        CustomerPhone = customerPhone?.Trim();
        TransactionDate = DateTime.UtcNow;
        Status = PosTransactionStatus.Completed;
        Notes = notes?.Trim();
    }

    public PosTransactionItem AddItem(
        Guid productId,
        string productCode,
        string productName,
        string? barcode,
        string unitCode,
        decimal unitPrice,
        decimal quantity,
        decimal discountAmount = 0m,
        decimal taxRate = 0m,
        decimal taxAmount = 0m)
    {
        if (Status != PosTransactionStatus.Completed)
            throw new InvalidOperationException("Cannot modify items on a voided transaction.");

        var item = new PosTransactionItem(
            Guid.NewGuid(),
            TenantId,
            Id,
            productId,
            productCode,
            productName,
            barcode,
            unitCode,
            unitPrice,
            quantity,
            discountAmount,
            taxRate,
            taxAmount);

        _items.Add(item);
        RecalculateTotals();
        return item;
    }

    public PosPayment AddPayment(PosPaymentMethod paymentMethod, decimal amount, string? referenceNumber = null)
    {
        if (Status != PosTransactionStatus.Completed)
            throw new InvalidOperationException("Cannot add payment to a voided transaction.");

        var payment = new PosPayment(
            Guid.NewGuid(),
            TenantId,
            Id,
            paymentMethod,
            amount,
            referenceNumber);

        _payments.Add(payment);
        return payment;
    }

    public void RecalculateTotals(decimal promoDiscount = 0m)
    {
        SubTotal = _items.Sum(i => i.LineSubTotal);
        var itemDiscounts = _items.Sum(i => i.DiscountAmount);
        DiscountAmount = itemDiscounts + promoDiscount;
        TaxAmount = _items.Sum(i => i.TaxAmount);

        var netBeforeRounding = SubTotal - DiscountAmount + TaxAmount;
        var rounded = Math.Round(netBeforeRounding, 2, MidpointRounding.AwayFromZero);
        RoundedAdjustment = rounded - netBeforeRounding;
        GrandTotal = rounded;
    }

    public void Void(string reason)
    {
        if (Status == PosTransactionStatus.Voided)
            throw new InvalidOperationException("Transaction is already voided.");

        Status = PosTransactionStatus.Voided;
        Notes = string.IsNullOrWhiteSpace(Notes) ? $"Voided: {reason}" : $"{Notes} | Voided: {reason}";
    }
}
