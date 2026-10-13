using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Sales.Entities;

public class SalesInvoice : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<SalesInvoiceItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid? SalesOrderId { get; private set; }
    public Guid? DeliveryNoteId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public DateTime InvoiceDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public string Currency { get; private set; } = "INR";
    public string PlaceOfSupplyStateCode { get; private set; } = string.Empty;
    public string? CustomerGstNumber { get; private set; }
    public bool IsInterState { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal CgstAmount { get; private set; }
    public decimal SgstAmount { get; private set; }
    public decimal IgstAmount { get; private set; }
    public decimal TotalTaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal OutstandingBalance { get; private set; }

    public SalesInvoiceStatus Status { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public string? Notes { get; private set; }
    public string? CancellationReason { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public IReadOnlyCollection<SalesInvoiceItem> Items => _items.AsReadOnly();

    protected SalesInvoice() { }

    public SalesInvoice(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid customerId,
        string invoiceNumber,
        DateTime invoiceDate,
        DateTime dueDate,
        string placeOfSupplyStateCode,
        bool isInterState,
        string? customerGstNumber = null,
        Guid? salesOrderId = null,
        Guid? deliveryNoteId = null,
        string currency = "INR",
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (customerId == Guid.Empty) throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(invoiceNumber)) throw new ArgumentException("InvoiceNumber cannot be empty.", nameof(invoiceNumber));
        if (string.IsNullOrWhiteSpace(placeOfSupplyStateCode)) throw new ArgumentException("PlaceOfSupplyStateCode cannot be empty.", nameof(placeOfSupplyStateCode));

        TenantId = tenantId;
        BranchId = branchId;
        CustomerId = customerId;
        SalesOrderId = salesOrderId;
        DeliveryNoteId = deliveryNoteId;
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        PlaceOfSupplyStateCode = placeOfSupplyStateCode.Trim();
        IsInterState = isInterState;
        CustomerGstNumber = customerGstNumber?.Trim().ToUpperInvariant();
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        Status = SalesInvoiceStatus.Draft;
        Notes = notes?.Trim();
        PaidAmount = 0m;
        OutstandingBalance = 0m;
    }

    public void AddItem(
        Guid productId,
        decimal quantity,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent,
        decimal taxPercent,
        string? hsnCode,
        decimal taxableAmount,
        decimal cgstRate,
        decimal cgstAmount,
        decimal sgstRate,
        decimal sgstAmount,
        decimal igstRate,
        decimal igstAmount,
        decimal lineTotal,
        decimal? secondaryQuantity = null,
        string? secondaryUnitCode = null)
    {
        if (Status != SalesInvoiceStatus.Draft)
            throw new InvalidOperationException("Cannot add items to a non-draft sales invoice.");
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.", nameof(quantity));

        var item = new SalesInvoiceItem(
            id: Guid.NewGuid(),
            tenantId: TenantId,
            salesInvoiceId: Id,
            productId: productId,
            quantity: quantity,
            unitCode: unitCode,
            unitPrice: unitPrice,
            discountPercent: discountPercent,
            taxPercent: taxPercent,
            hsnCode: hsnCode,
            taxableAmount: taxableAmount,
            cgstRate: cgstRate,
            cgstAmount: cgstAmount,
            sgstRate: sgstRate,
            sgstAmount: sgstAmount,
            igstRate: igstRate,
            igstAmount: igstAmount,
            lineTotal: lineTotal,
            secondaryQuantity: secondaryQuantity,
            secondaryUnitCode: secondaryUnitCode
        );

        _items.Add(item);
        RecalculateTotals();
    }

    public void Post(string postedBy)
    {
        if (Status != SalesInvoiceStatus.Draft)
            throw new InvalidOperationException("Only draft sales invoices can be posted.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot post a sales invoice without line items.");

        Status = SalesInvoiceStatus.Posted;
        PostedAt = DateTime.UtcNow;
        PostedBy = string.IsNullOrWhiteSpace(postedBy) ? "SYSTEM" : postedBy.Trim();
    }

    public void RecordPayment(decimal allocatedAmount)
    {
        if (Status != SalesInvoiceStatus.Posted && Status != SalesInvoiceStatus.PartiallyPaid)
            throw new InvalidOperationException($"Cannot apply payment to an invoice in status {Status}.");
        if (allocatedAmount <= 0)
            throw new ArgumentException("Allocated payment must be positive.", nameof(allocatedAmount));
        if (allocatedAmount > OutstandingBalance)
            throw new InvalidOperationException($"Allocated payment {allocatedAmount:F2} cannot exceed outstanding balance {OutstandingBalance:F2}.");

        PaidAmount += allocatedAmount;
        OutstandingBalance = TotalAmount - PaidAmount;

        if (OutstandingBalance == 0m)
        {
            Status = SalesInvoiceStatus.Paid;
        }
        else
        {
            Status = SalesInvoiceStatus.PartiallyPaid;
        }
    }

    public void ReversePayment(decimal reversedAmount)
    {
        if (reversedAmount <= 0)
            throw new ArgumentException("Reversed amount must be positive.", nameof(reversedAmount));
        if (reversedAmount > PaidAmount)
            throw new InvalidOperationException($"Cannot reverse {reversedAmount:F2} which exceeds paid amount {PaidAmount:F2}.");

        PaidAmount -= reversedAmount;
        OutstandingBalance = TotalAmount - PaidAmount;

        if (PaidAmount == 0m)
        {
            Status = SalesInvoiceStatus.Posted;
        }
        else
        {
            Status = SalesInvoiceStatus.PartiallyPaid;
        }
    }

    public void Cancel(string reason)
    {
        if (Status == SalesInvoiceStatus.Paid || Status == SalesInvoiceStatus.PartiallyPaid)
            throw new InvalidOperationException("Cannot cancel an invoice with allocated payments. Reverse payments first.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Cancellation reason is required.", nameof(reason));

        Status = SalesInvoiceStatus.Cancelled;
        CancellationReason = reason.Trim();
        OutstandingBalance = 0m;
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(i => i.TaxableAmount);
        CgstAmount = _items.Sum(i => i.CgstAmount);
        SgstAmount = _items.Sum(i => i.SgstAmount);
        IgstAmount = _items.Sum(i => i.IgstAmount);
        TotalTaxAmount = CgstAmount + SgstAmount + IgstAmount;
        TotalAmount = _items.Sum(i => i.LineTotal);
        OutstandingBalance = TotalAmount - PaidAmount;
    }
}

public class SalesInvoiceItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid SalesInvoiceId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public decimal? SecondaryQuantity { get; private set; }
    public string? SecondaryUnitCode { get; private set; }

    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal TaxPercent { get; private set; }
    public string? HsnCode { get; private set; }

    public decimal TaxableAmount { get; private set; }
    public decimal CgstRate { get; private set; }
    public decimal CgstAmount { get; private set; }
    public decimal SgstRate { get; private set; }
    public decimal SgstAmount { get; private set; }
    public decimal IgstRate { get; private set; }
    public decimal IgstAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    // Navigation
    public SalesInvoice SalesInvoice { get; private set; } = null!;

    protected SalesInvoiceItem() { }

    public SalesInvoiceItem(
        Guid id,
        Guid tenantId,
        Guid salesInvoiceId,
        Guid productId,
        decimal quantity,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent,
        decimal taxPercent,
        string? hsnCode,
        decimal taxableAmount,
        decimal cgstRate,
        decimal cgstAmount,
        decimal sgstRate,
        decimal sgstAmount,
        decimal igstRate,
        decimal igstAmount,
        decimal lineTotal,
        decimal? secondaryQuantity = null,
        string? secondaryUnitCode = null) : base(id)
    {
        TenantId = tenantId;
        SalesInvoiceId = salesInvoiceId;
        ProductId = productId;
        Quantity = quantity;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        TaxPercent = taxPercent;
        HsnCode = hsnCode?.Trim();
        TaxableAmount = taxableAmount;
        CgstRate = cgstRate;
        CgstAmount = cgstAmount;
        SgstRate = sgstRate;
        SgstAmount = sgstAmount;
        IgstRate = igstRate;
        IgstAmount = igstAmount;
        LineTotal = lineTotal;
        SecondaryQuantity = secondaryQuantity;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
    }
}
