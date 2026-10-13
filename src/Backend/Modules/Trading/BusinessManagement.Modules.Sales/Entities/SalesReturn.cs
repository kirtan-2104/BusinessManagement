using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Sales.Entities;

public class SalesReturn : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<SalesReturnItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; } // Destination Godown where returned stock is accepted
    public Guid CustomerId { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }
    public Guid? DeliveryNoteId { get; private set; }
    public string ReturnNumber { get; private set; } = string.Empty;
    public DateTime ReturnDate { get; private set; }
    public SalesReturnStatus Status { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal TotalTaxAmount { get; private set; }
    public decimal TotalCreditAmount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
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

    public IReadOnlyCollection<SalesReturnItem> Items => _items.AsReadOnly();

    protected SalesReturn() { }

    public SalesReturn(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid customerId,
        string returnNumber,
        DateTime returnDate,
        string reason,
        Guid? salesInvoiceId = null,
        Guid? deliveryNoteId = null,
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (warehouseId == Guid.Empty) throw new ArgumentException("WarehouseId cannot be empty.", nameof(warehouseId));
        if (customerId == Guid.Empty) throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(returnNumber)) throw new ArgumentException("ReturnNumber cannot be empty.", nameof(returnNumber));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Return reason is required.", nameof(reason));

        TenantId = tenantId;
        BranchId = branchId;
        WarehouseId = warehouseId;
        CustomerId = customerId;
        SalesInvoiceId = salesInvoiceId;
        DeliveryNoteId = deliveryNoteId;
        ReturnNumber = returnNumber.Trim().ToUpperInvariant();
        ReturnDate = returnDate;
        Reason = reason.Trim();
        Status = SalesReturnStatus.Draft;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal returnQty,
        string unitCode,
        decimal unitPrice,
        decimal taxPercent = 18m,
        decimal? secondaryQty = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null)
    {
        if (Status != SalesReturnStatus.Draft)
            throw new InvalidOperationException("Cannot add items to a non-draft return.");
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (returnQty <= 0)
            throw new ArgumentException("Return quantity must be positive.", nameof(returnQty));

        var lineTotalBeforeTax = returnQty * unitPrice;
        var taxAmount = lineTotalBeforeTax * (taxPercent / 100m);
        var creditAmount = lineTotalBeforeTax + taxAmount;

        var item = new SalesReturnItem(
            id: Guid.NewGuid(),
            tenantId: TenantId,
            salesReturnId: Id,
            productId: productId,
            returnQty: returnQty,
            unitCode: unitCode,
            unitPrice: unitPrice,
            taxPercent: taxPercent,
            creditAmount: creditAmount,
            secondaryQty: secondaryQty,
            secondaryUnitCode: secondaryUnitCode,
            batchNumber: batchNumber
        );

        _items.Add(item);
        RecalculateTotals();
    }

    public void Complete()
    {
        if (Status != SalesReturnStatus.Draft)
            throw new InvalidOperationException("Only draft returns can be completed.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot complete a return without line items.");

        Status = SalesReturnStatus.Completed;
    }

    public void Cancel()
    {
        if (Status == SalesReturnStatus.Completed)
            throw new InvalidOperationException("Completed returns cannot be cancelled directly.");

        Status = SalesReturnStatus.Cancelled;
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(i => i.ReturnQty * i.UnitPrice);
        TotalTaxAmount = _items.Sum(i => i.CreditAmount - (i.ReturnQty * i.UnitPrice));
        TotalCreditAmount = _items.Sum(i => i.CreditAmount);
    }
}

public class SalesReturnItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid SalesReturnId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal ReturnQty { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public decimal TaxPercent { get; private set; }
    public decimal CreditAmount { get; private set; }

    public decimal? SecondaryQty { get; private set; }
    public string? SecondaryUnitCode { get; private set; }
    public string? BatchNumber { get; private set; }

    // Navigation
    public SalesReturn SalesReturn { get; private set; } = null!;

    protected SalesReturnItem() { }

    public SalesReturnItem(
        Guid id,
        Guid tenantId,
        Guid salesReturnId,
        Guid productId,
        decimal returnQty,
        string unitCode,
        decimal unitPrice,
        decimal taxPercent,
        decimal creditAmount,
        decimal? secondaryQty = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null) : base(id)
    {
        TenantId = tenantId;
        SalesReturnId = salesReturnId;
        ProductId = productId;
        ReturnQty = returnQty;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        TaxPercent = taxPercent;
        CreditAmount = creditAmount;
        SecondaryQty = secondaryQty;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
        BatchNumber = batchNumber?.Trim();
    }
}
