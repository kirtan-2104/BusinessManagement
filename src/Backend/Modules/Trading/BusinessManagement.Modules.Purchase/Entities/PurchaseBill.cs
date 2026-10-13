using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Purchase.Entities;

public class PurchaseBill : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<PurchaseBillItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid? GoodsReceiptNoteId { get; private set; }
    public Guid? PurchaseOrderId { get; private set; }
    public string BillNumber { get; private set; } = string.Empty;
    public string SupplierInvoiceNumber { get; private set; } = string.Empty;
    public DateTime BillDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public string Currency { get; private set; } = "INR";
    public PurchaseBillStatus Status { get; private set; } = PurchaseBillStatus.Draft;

    public decimal SubTotal { get; private set; }
    public decimal CgstAmount { get; private set; }
    public decimal SgstAmount { get; private set; }
    public decimal IgstAmount { get; private set; }
    public decimal TotalTaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }

    public decimal PaidAmount { get; private set; }
    public decimal BalanceDue { get; private set; }

    public DateTime? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public string? Notes { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public IReadOnlyCollection<PurchaseBillItem> Items => _items.AsReadOnly();

    protected PurchaseBill() { }

    public PurchaseBill(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid supplierId,
        string billNumber,
        string supplierInvoiceNumber,
        DateTime billDate,
        DateTime dueDate,
        Guid? goodsReceiptNoteId = null,
        Guid? purchaseOrderId = null,
        string currency = "INR",
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (supplierId == Guid.Empty) throw new ArgumentException("SupplierId cannot be empty.", nameof(supplierId));
        if (string.IsNullOrWhiteSpace(billNumber)) throw new ArgumentException("BillNumber cannot be empty.", nameof(billNumber));
        if (string.IsNullOrWhiteSpace(supplierInvoiceNumber)) throw new ArgumentException("SupplierInvoiceNumber cannot be empty.", nameof(supplierInvoiceNumber));

        TenantId = tenantId;
        BranchId = branchId;
        SupplierId = supplierId;
        GoodsReceiptNoteId = goodsReceiptNoteId;
        PurchaseOrderId = purchaseOrderId;
        BillNumber = billNumber.Trim().ToUpperInvariant();
        SupplierInvoiceNumber = supplierInvoiceNumber.Trim();
        BillDate = billDate;
        DueDate = dueDate;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        Status = PurchaseBillStatus.Draft;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal quantity,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent,
        decimal taxPercent,
        decimal cgstAmount,
        decimal sgstAmount,
        decimal igstAmount)
    {
        EnsureDraft("Cannot modify items on a posted or processed purchase bill.");

        var item = new PurchaseBillItem(
            id: Guid.NewGuid(),
            purchaseBillId: Id,
            productId: productId,
            quantity: quantity,
            unitCode: unitCode,
            unitPrice: unitPrice,
            discountPercent: discountPercent,
            taxPercent: taxPercent,
            cgstAmount: cgstAmount,
            sgstAmount: sgstAmount,
            igstAmount: igstAmount
        );

        _items.Add(item);
        RecalculateTotals();
    }

    public void ClearItems()
    {
        EnsureDraft("Cannot clear items on a posted or processed purchase bill.");
        _items.Clear();
        RecalculateTotals();
    }

    public void Post(string postedBy)
    {
        EnsureDraft("Bill is already posted or processed.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot post a purchase bill without any items.");

        Status = PurchaseBillStatus.Posted;
        PostedAt = DateTime.UtcNow;
        PostedBy = postedBy;
    }

    public void RecordPayment(decimal amount)
    {
        if (Status != PurchaseBillStatus.Posted && Status != PurchaseBillStatus.PartiallyPaid)
            throw new InvalidOperationException($"Cannot record payment on purchase bill with status {Status}.");

        if (amount <= 0)
            throw new ArgumentException("Payment amount must be positive.", nameof(amount));

        if (amount > BalanceDue)
            throw new InvalidOperationException($"Payment amount {amount:F2} exceeds balance due {BalanceDue:F2}.");

        PaidAmount = Math.Round(PaidAmount + amount, 2);
        BalanceDue = Math.Round(TotalAmount - PaidAmount, 2);

        Status = BalanceDue <= 0m ? PurchaseBillStatus.Paid : PurchaseBillStatus.PartiallyPaid;
    }

    public void ReversePayment(decimal reversedAmount)
    {
        if (reversedAmount <= 0)
            throw new ArgumentException("Reversed amount must be positive.", nameof(reversedAmount));
        if (reversedAmount > PaidAmount)
            throw new InvalidOperationException($"Cannot reverse {reversedAmount:F2} which exceeds paid amount {PaidAmount:F2}.");

        PaidAmount = Math.Round(PaidAmount - reversedAmount, 2);
        BalanceDue = Math.Round(TotalAmount - PaidAmount, 2);

        if (PaidAmount == 0m)
        {
            Status = PurchaseBillStatus.Posted;
        }
        else
        {
            Status = PurchaseBillStatus.PartiallyPaid;
        }
    }

    public void Cancel()
    {
        if (Status == PurchaseBillStatus.Paid || Status == PurchaseBillStatus.PartiallyPaid)
            throw new InvalidOperationException("Cannot cancel a bill that has payments allocated. Reverse payments first.");

        if (Status == PurchaseBillStatus.Posted)
            throw new InvalidOperationException("Cannot silently cancel a posted bill. Issue a debit note or credit memo.");

        Status = PurchaseBillStatus.Cancelled;
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(i => i.LineTotalBeforeTax);
        CgstAmount = _items.Sum(i => i.CgstAmount);
        SgstAmount = _items.Sum(i => i.SgstAmount);
        IgstAmount = _items.Sum(i => i.IgstAmount);
        TotalTaxAmount = CgstAmount + SgstAmount + IgstAmount;
        TotalAmount = Math.Round(SubTotal + TotalTaxAmount, 2);
        BalanceDue = TotalAmount - PaidAmount;
    }

    private void EnsureDraft(string message)
    {
        if (Status != PurchaseBillStatus.Draft)
            throw new InvalidOperationException(message);
    }
}

public class PurchaseBillItem : Entity<Guid>
{
    public Guid PurchaseBillId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal TaxPercent { get; private set; }

    public decimal LineTotalBeforeTax { get; private set; }
    public decimal CgstAmount { get; private set; }
    public decimal SgstAmount { get; private set; }
    public decimal IgstAmount { get; private set; }
    public decimal TotalTaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    // Navigation
    public PurchaseBill PurchaseBill { get; private set; } = null!;

    protected PurchaseBillItem() { }

    public PurchaseBillItem(
        Guid id,
        Guid purchaseBillId,
        Guid productId,
        decimal quantity,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent,
        decimal taxPercent,
        decimal cgstAmount,
        decimal sgstAmount,
        decimal igstAmount) : base(id)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("UnitPrice cannot be negative.", nameof(unitPrice));
        if (string.IsNullOrWhiteSpace(unitCode)) throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        PurchaseBillId = purchaseBillId;
        ProductId = productId;
        Quantity = quantity;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        TaxPercent = taxPercent;
        CgstAmount = cgstAmount;
        SgstAmount = sgstAmount;
        IgstAmount = igstAmount;
        TotalTaxAmount = cgstAmount + sgstAmount + igstAmount;

        decimal gross = Math.Round(Quantity * UnitPrice, 2);
        decimal discountAmount = Math.Round(gross * (DiscountPercent / 100m), 2);
        LineTotalBeforeTax = gross - discountAmount;
        LineTotal = LineTotalBeforeTax + TotalTaxAmount;
    }
}
