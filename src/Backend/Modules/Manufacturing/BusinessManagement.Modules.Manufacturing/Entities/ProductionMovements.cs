using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Manufacturing.Entities;

public class ProductionIssueItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid IssueId { get; private set; }
    public Guid RawMaterialProductId { get; private set; }
    public string RawMaterialProductCode { get; private set; } = string.Empty;
    public string RawMaterialProductName { get; private set; } = string.Empty;

    public decimal QuantityIssued { get; private set; }
    public string UnitCode { get; private set; } = "KG";
    public decimal UnitCost { get; private set; }
    public decimal TotalCost => QuantityIssued * UnitCost;

    // Navigation
    public ProductionIssue? ProductionIssue { get; private set; }

    protected ProductionIssueItem() { }

    public ProductionIssueItem(
        Guid id,
        Guid tenantId,
        Guid issueId,
        Guid rawMaterialProductId,
        string rawMaterialProductCode,
        string rawMaterialProductName,
        decimal quantityIssued,
        string unitCode,
        decimal unitCost) : base(id)
    {
        if (issueId == Guid.Empty)
            throw new ArgumentException("IssueId cannot be empty.", nameof(issueId));
        if (rawMaterialProductId == Guid.Empty)
            throw new ArgumentException("RawMaterialProductId cannot be empty.", nameof(rawMaterialProductId));
        if (quantityIssued <= 0)
            throw new ArgumentException("QuantityIssued must be greater than zero.", nameof(quantityIssued));

        TenantId = tenantId;
        IssueId = issueId;
        RawMaterialProductId = rawMaterialProductId;
        RawMaterialProductCode = rawMaterialProductCode.Trim();
        RawMaterialProductName = rawMaterialProductName.Trim();
        QuantityIssued = quantityIssued;
        UnitCode = string.IsNullOrWhiteSpace(unitCode) ? "KG" : unitCode.Trim().ToUpperInvariant();
        UnitCost = Math.Max(0m, unitCost);
    }
}

public class ProductionIssue : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string IssueNumber { get; private set; } = string.Empty;
    public Guid ProductionOrderId { get; private set; }
    public Guid SourceWarehouseId { get; private set; }
    public DateTime IssueDate { get; private set; }
    public IssueStatus Status { get; private set; } = IssueStatus.Issued;
    public string? Notes { get; private set; }

    private readonly List<ProductionIssueItem> _items = new();
    public IReadOnlyCollection<ProductionIssueItem> Items => _items.AsReadOnly();

    public decimal TotalMaterialCost => _items.Sum(i => i.TotalCost);

    // Navigation
    public ProductionOrder? ProductionOrder { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected ProductionIssue() { }

    public ProductionIssue(
        Guid id,
        Guid tenantId,
        string issueNumber,
        Guid productionOrderId,
        Guid sourceWarehouseId,
        DateTime issueDate,
        string? notes = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(issueNumber))
            throw new ArgumentException("IssueNumber cannot be empty.", nameof(issueNumber));
        if (productionOrderId == Guid.Empty)
            throw new ArgumentException("ProductionOrderId cannot be empty.", nameof(productionOrderId));
        if (sourceWarehouseId == Guid.Empty)
            throw new ArgumentException("SourceWarehouseId cannot be empty.", nameof(sourceWarehouseId));

        TenantId = tenantId;
        IssueNumber = issueNumber.Trim().ToUpperInvariant();
        ProductionOrderId = productionOrderId;
        SourceWarehouseId = sourceWarehouseId;
        IssueDate = issueDate;
        Status = IssueStatus.Issued;
        Notes = notes?.Trim();
    }

    public ProductionIssueItem AddItem(
        Guid rawMaterialProductId,
        string rawMaterialProductCode,
        string rawMaterialProductName,
        decimal quantityIssued,
        string unitCode,
        decimal unitCost)
    {
        var item = new ProductionIssueItem(
            Guid.NewGuid(),
            TenantId,
            Id,
            rawMaterialProductId,
            rawMaterialProductCode,
            rawMaterialProductName,
            quantityIssued,
            unitCode,
            unitCost);

        _items.Add(item);
        return item;
    }
}

public class ProductionReceipt : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public Guid ProductionOrderId { get; private set; }
    public Guid FinishedGoodProductId { get; private set; }
    public string FinishedGoodProductCode { get; private set; } = string.Empty;
    public string FinishedGoodProductName { get; private set; } = string.Empty;

    public decimal QuantityProduced { get; private set; }
    public string UnitCode { get; private set; } = "PCS";
    public decimal UnitCost { get; private set; }
    public decimal TotalCost => QuantityProduced * UnitCost;

    public string? BatchNumber { get; private set; }
    public Guid TargetWarehouseId { get; private set; }
    public DateTime ReceiptDate { get; private set; }
    public string? Notes { get; private set; }

    // Navigation
    public ProductionOrder? ProductionOrder { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected ProductionReceipt() { }

    public ProductionReceipt(
        Guid id,
        Guid tenantId,
        string receiptNumber,
        Guid productionOrderId,
        Guid finishedGoodProductId,
        string finishedGoodProductCode,
        string finishedGoodProductName,
        decimal quantityProduced,
        string unitCode,
        decimal unitCost,
        Guid targetWarehouseId,
        string? batchNumber = null,
        string? notes = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(receiptNumber))
            throw new ArgumentException("ReceiptNumber cannot be empty.", nameof(receiptNumber));
        if (productionOrderId == Guid.Empty)
            throw new ArgumentException("ProductionOrderId cannot be empty.", nameof(productionOrderId));
        if (finishedGoodProductId == Guid.Empty)
            throw new ArgumentException("FinishedGoodProductId cannot be empty.", nameof(finishedGoodProductId));
        if (quantityProduced <= 0)
            throw new ArgumentException("QuantityProduced must be greater than zero.", nameof(quantityProduced));
        if (targetWarehouseId == Guid.Empty)
            throw new ArgumentException("TargetWarehouseId cannot be empty.", nameof(targetWarehouseId));

        TenantId = tenantId;
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        ProductionOrderId = productionOrderId;
        FinishedGoodProductId = finishedGoodProductId;
        FinishedGoodProductCode = finishedGoodProductCode.Trim();
        FinishedGoodProductName = finishedGoodProductName.Trim();
        QuantityProduced = quantityProduced;
        UnitCode = string.IsNullOrWhiteSpace(unitCode) ? "PCS" : unitCode.Trim().ToUpperInvariant();
        UnitCost = Math.Max(0m, unitCost);
        TargetWarehouseId = targetWarehouseId;
        BatchNumber = batchNumber?.Trim();
        ReceiptDate = DateTime.UtcNow;
        Notes = notes?.Trim();
    }
}
