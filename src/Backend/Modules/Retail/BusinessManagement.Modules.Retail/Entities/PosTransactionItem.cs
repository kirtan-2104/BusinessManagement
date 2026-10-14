using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class PosTransactionItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid TransactionId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductCode { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public string? Barcode { get; private set; }
    public string UnitCode { get; private set; } = "PCS";

    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal LineSubTotal => UnitPrice * Quantity;
    public decimal DiscountAmount { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalPrice { get; private set; }

    // Navigation
    public PosTransaction? Transaction { get; private set; }

    protected PosTransactionItem() { }

    public PosTransactionItem(
        Guid id,
        Guid tenantId,
        Guid transactionId,
        Guid productId,
        string productCode,
        string productName,
        string? barcode,
        string unitCode,
        decimal unitPrice,
        decimal quantity,
        decimal discountAmount,
        decimal taxRate,
        decimal taxAmount) : base(id)
    {
        if (transactionId == Guid.Empty)
            throw new ArgumentException("TransactionId cannot be empty.", nameof(transactionId));
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("ProductName cannot be empty.", nameof(productName));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

        TenantId = tenantId;
        TransactionId = transactionId;
        ProductId = productId;
        ProductCode = productCode.Trim();
        ProductName = productName.Trim();
        Barcode = barcode?.Trim();
        UnitCode = string.IsNullOrWhiteSpace(unitCode) ? "PCS" : unitCode.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        Quantity = quantity;
        DiscountAmount = Math.Max(0m, discountAmount);
        TaxRate = Math.Max(0m, taxRate);
        TaxAmount = Math.Max(0m, taxAmount);
        TotalPrice = LineSubTotal - DiscountAmount + TaxAmount;
    }
}
