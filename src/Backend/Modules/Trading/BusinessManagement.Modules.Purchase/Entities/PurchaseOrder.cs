using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Purchase.Entities;

public class PurchaseOrder : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<PurchaseOrderItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid SupplierId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public DateTime OrderDate { get; private set; }
    public DateTime? ExpectedDeliveryDate { get; private set; }
    public string Currency { get; private set; } = "INR";
    public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;

    public decimal SubTotal { get; private set; }
    public decimal TotalTaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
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

    public IReadOnlyCollection<PurchaseOrderItem> Items => _items.AsReadOnly();

    protected PurchaseOrder() { }

    public PurchaseOrder(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid supplierId,
        string orderNumber,
        DateTime orderDate,
        DateTime? expectedDeliveryDate = null,
        string currency = "INR",
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (supplierId == Guid.Empty) throw new ArgumentException("SupplierId cannot be empty.", nameof(supplierId));
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("OrderNumber cannot be empty.", nameof(orderNumber));

        TenantId = tenantId;
        BranchId = branchId;
        SupplierId = supplierId;
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        OrderDate = orderDate;
        ExpectedDeliveryDate = expectedDeliveryDate;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        Status = PurchaseOrderStatus.Draft;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal orderedQty,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent = 0m,
        decimal taxPercent = 0m)
    {
        EnsureDraft("Cannot modify items on non-draft purchase order.");

        var item = new PurchaseOrderItem(
            id: Guid.NewGuid(),
            purchaseOrderId: Id,
            productId: productId,
            orderedQty: orderedQty,
            unitCode: unitCode,
            unitPrice: unitPrice,
            discountPercent: discountPercent,
            taxPercent: taxPercent
        );

        _items.Add(item);
        RecalculateTotals();
    }

    public void ClearItems()
    {
        EnsureDraft("Cannot clear items on non-draft purchase order.");
        _items.Clear();
        RecalculateTotals();
    }

    public void Submit()
    {
        EnsureDraft("Only draft orders can be submitted.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Purchase order must have at least one line item before submitting.");

        Status = PurchaseOrderStatus.Submitted;
    }

    public void Approve()
    {
        if (Status != PurchaseOrderStatus.Draft && Status != PurchaseOrderStatus.Submitted)
            throw new InvalidOperationException($"Cannot approve purchase order with status {Status}.");

        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot approve empty purchase order.");

        Status = PurchaseOrderStatus.Approved;
    }

    public void RecordItemReceipt(Guid productId, decimal receivedQty)
    {
        if (Status != PurchaseOrderStatus.Approved && Status != PurchaseOrderStatus.PartiallyReceived)
            throw new InvalidOperationException($"Cannot record receipt on purchase order with status {Status}.");

        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new InvalidOperationException($"Product {productId} not found on purchase order {OrderNumber}.");

        item.AddReceivedQty(receivedQty);

        bool allReceived = _items.All(i => i.ReceivedQty >= i.OrderedQty);
        Status = allReceived ? PurchaseOrderStatus.Received : PurchaseOrderStatus.PartiallyReceived;
    }

    public void Cancel(string reason)
    {
        if (Status == PurchaseOrderStatus.Received)
            throw new InvalidOperationException("Cannot cancel a fully received purchase order.");

        if (Status == PurchaseOrderStatus.Cancelled)
            throw new InvalidOperationException("Purchase order is already cancelled.");

        Status = PurchaseOrderStatus.Cancelled;
        Notes = string.IsNullOrWhiteSpace(Notes) ? $"Cancelled: {reason}" : $"{Notes} | Cancelled: {reason}";
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(i => i.LineTotalBeforeTax);
        TotalTaxAmount = _items.Sum(i => i.TaxAmount);
        TotalAmount = _items.Sum(i => i.LineTotal);
    }

    private void EnsureDraft(string message)
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException(message);
    }
}

public class PurchaseOrderItem : Entity<Guid>
{
    public Guid PurchaseOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal OrderedQty { get; private set; }
    public decimal ReceivedQty { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal TaxPercent { get; private set; }

    public decimal LineTotalBeforeTax { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    // Navigation
    public PurchaseOrder PurchaseOrder { get; private set; } = null!;

    protected PurchaseOrderItem() { }

    public PurchaseOrderItem(
        Guid id,
        Guid purchaseOrderId,
        Guid productId,
        decimal orderedQty,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent = 0m,
        decimal taxPercent = 0m) : base(id)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (orderedQty <= 0) throw new ArgumentException("OrderedQty must be positive.", nameof(orderedQty));
        if (unitPrice < 0) throw new ArgumentException("UnitPrice cannot be negative.", nameof(unitPrice));
        if (string.IsNullOrWhiteSpace(unitCode)) throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        PurchaseOrderId = purchaseOrderId;
        ProductId = productId;
        OrderedQty = orderedQty;
        ReceivedQty = 0m;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        TaxPercent = taxPercent;

        CalculateLineTotals();
    }

    public void AddReceivedQty(decimal qty)
    {
        if (qty < 0) throw new ArgumentException("Received quantity cannot be negative.", nameof(qty));
        ReceivedQty += qty;
    }

    private void CalculateLineTotals()
    {
        decimal gross = Math.Round(OrderedQty * UnitPrice, 2);
        decimal discountAmount = Math.Round(gross * (DiscountPercent / 100m), 2);
        LineTotalBeforeTax = gross - discountAmount;
        TaxAmount = Math.Round(LineTotalBeforeTax * (TaxPercent / 100m), 2);
        LineTotal = LineTotalBeforeTax + TaxAmount;
    }
}
