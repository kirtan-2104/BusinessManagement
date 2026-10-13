using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Sales.Entities;

public class SalesOrder : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<SalesOrderItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public DateTime OrderDate { get; private set; }
    public DateTime? DeliveryDate { get; private set; }
    public string Currency { get; private set; } = "INR";
    public SalesOrderStatus Status { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal TotalTaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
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

    public IReadOnlyCollection<SalesOrderItem> Items => _items.AsReadOnly();

    protected SalesOrder() { }

    public SalesOrder(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid customerId,
        string orderNumber,
        DateTime orderDate,
        DateTime? deliveryDate = null,
        string currency = "INR",
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (customerId == Guid.Empty) throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("OrderNumber cannot be empty.", nameof(orderNumber));

        TenantId = tenantId;
        BranchId = branchId;
        CustomerId = customerId;
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        OrderDate = orderDate;
        DeliveryDate = deliveryDate;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        Status = SalesOrderStatus.Draft;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal orderedQty,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent = 0m,
        decimal taxPercent = 18m,
        decimal? secondaryQty = null,
        string? secondaryUnitCode = null)
    {
        if (Status != SalesOrderStatus.Draft)
            throw new InvalidOperationException("Cannot add items to a non-draft sales order.");
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (orderedQty <= 0)
            throw new ArgumentException("Ordered quantity must be positive.", nameof(orderedQty));
        if (unitPrice < 0)
            throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));
        if (string.IsNullOrWhiteSpace(unitCode))
            throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        var lineTotalBeforeTax = orderedQty * unitPrice * (1m - discountPercent / 100m);
        var taxAmount = lineTotalBeforeTax * (taxPercent / 100m);
        var lineTotal = lineTotalBeforeTax + taxAmount;

        var item = new SalesOrderItem(
            id: Guid.NewGuid(),
            tenantId: TenantId,
            salesOrderId: Id,
            productId: productId,
            orderedQty: orderedQty,
            unitCode: unitCode,
            unitPrice: unitPrice,
            discountPercent: discountPercent,
            taxPercent: taxPercent,
            lineTotalBeforeTax: lineTotalBeforeTax,
            taxAmount: taxAmount,
            lineTotal: lineTotal,
            secondaryQty: secondaryQty,
            secondaryUnitCode: secondaryUnitCode
        );

        _items.Add(item);
        RecalculateTotals();
    }

    public void Confirm()
    {
        if (Status != SalesOrderStatus.Draft)
            throw new InvalidOperationException("Only draft sales orders can be confirmed.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot confirm a sales order without line items.");

        Status = SalesOrderStatus.Confirmed;
    }

    public void RecordDelivery(Guid productId, decimal deliveredQty)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new ArgumentException($"Product {productId} not found on this sales order.");

        item.AddDeliveredQty(deliveredQty);

        var allDelivered = _items.All(i => i.DeliveredQty >= i.OrderedQty);
        var anyDelivered = _items.Any(i => i.DeliveredQty > 0);

        if (allDelivered)
        {
            Status = SalesOrderStatus.Delivered;
        }
        else if (anyDelivered)
        {
            Status = SalesOrderStatus.PartiallyDelivered;
        }
    }

    public void RecordInvoiced(Guid productId, decimal invoicedQty)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new ArgumentException($"Product {productId} not found on this sales order.");

        item.AddInvoicedQty(invoicedQty);

        var allInvoiced = _items.All(i => i.InvoicedQty >= i.OrderedQty);
        var anyInvoiced = _items.Any(i => i.InvoicedQty > 0);

        if (allInvoiced)
        {
            Status = SalesOrderStatus.Invoiced;
        }
        else if (anyInvoiced && Status != SalesOrderStatus.Delivered)
        {
            Status = SalesOrderStatus.PartiallyInvoiced;
        }
    }

    public void Cancel(string reason)
    {
        if (Status == SalesOrderStatus.Invoiced || Status == SalesOrderStatus.Delivered)
            throw new InvalidOperationException("Cannot cancel an order that is already fully delivered or invoiced.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Cancellation reason is required.", nameof(reason));

        Status = SalesOrderStatus.Cancelled;
        CancellationReason = reason.Trim();
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(i => i.LineTotalBeforeTax);
        TotalTaxAmount = _items.Sum(i => i.TaxAmount);
        TotalAmount = _items.Sum(i => i.LineTotal);
    }
}

public class SalesOrderItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid SalesOrderId { get; private set; }
    public Guid ProductId { get; private set; }

    public decimal OrderedQty { get; private set; }
    public decimal DeliveredQty { get; private set; }
    public decimal InvoicedQty { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;

    public decimal? SecondaryQty { get; private set; }
    public string? SecondaryUnitCode { get; private set; }

    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal TaxPercent { get; private set; }
    public decimal LineTotalBeforeTax { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    // Navigation
    public SalesOrder SalesOrder { get; private set; } = null!;

    protected SalesOrderItem() { }

    public SalesOrderItem(
        Guid id,
        Guid tenantId,
        Guid salesOrderId,
        Guid productId,
        decimal orderedQty,
        string unitCode,
        decimal unitPrice,
        decimal discountPercent,
        decimal taxPercent,
        decimal lineTotalBeforeTax,
        decimal taxAmount,
        decimal lineTotal,
        decimal? secondaryQty = null,
        string? secondaryUnitCode = null) : base(id)
    {
        TenantId = tenantId;
        SalesOrderId = salesOrderId;
        ProductId = productId;
        OrderedQty = orderedQty;
        DeliveredQty = 0m;
        InvoicedQty = 0m;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        TaxPercent = taxPercent;
        LineTotalBeforeTax = lineTotalBeforeTax;
        TaxAmount = taxAmount;
        LineTotal = lineTotal;
        SecondaryQty = secondaryQty;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
    }

    public void AddDeliveredQty(decimal qty)
    {
        if (qty <= 0) throw new ArgumentException("Delivered quantity must be positive.", nameof(qty));
        DeliveredQty += qty;
    }

    public void AddInvoicedQty(decimal qty)
    {
        if (qty <= 0) throw new ArgumentException("Invoiced quantity must be positive.", nameof(qty));
        InvoicedQty += qty;
    }
}
