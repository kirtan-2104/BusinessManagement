using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Inventory.Entities;

public class StockAdjustment : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<StockAdjustmentItem> _items = [];

    public Guid TenantId { get; private set; }
    public string AdjustmentNumber { get; private set; } = string.Empty;
    public Guid WarehouseId { get; private set; }
    public DateTime AdjustmentDate { get; private set; }
    public AdjustmentReason Reason { get; private set; }
    public AdjustmentStatus Status { get; private set; } = AdjustmentStatus.Completed;
    public string? ReasonDetails { get; private set; }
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

    public IReadOnlyCollection<StockAdjustmentItem> Items => _items.AsReadOnly();

    protected StockAdjustment() { }

    public StockAdjustment(
        Guid id,
        Guid tenantId,
        string adjustmentNumber,
        Guid warehouseId,
        DateTime adjustmentDate,
        AdjustmentReason reason,
        string? reasonDetails = null,
        string? notes = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(adjustmentNumber))
            throw new ArgumentException("AdjustmentNumber cannot be empty.", nameof(adjustmentNumber));
        if (warehouseId == Guid.Empty)
            throw new ArgumentException("WarehouseId cannot be empty.", nameof(warehouseId));
        if (string.IsNullOrWhiteSpace(reasonDetails))
            throw new ArgumentException("Reason details are mandatory for stock adjustments.", nameof(reasonDetails));

        TenantId = tenantId;
        AdjustmentNumber = adjustmentNumber.Trim().ToUpperInvariant();
        WarehouseId = warehouseId;
        AdjustmentDate = adjustmentDate;
        Reason = reason;
        ReasonDetails = reasonDetails?.Trim();
        Status = AdjustmentStatus.Completed;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal quantityChange,
        string unitCode,
        decimal? secondaryQuantityChange = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null,
        decimal unitCost = 0m,
        string? lineNotes = null)
    {
        var item = new StockAdjustmentItem(
            id: Guid.NewGuid(),
            stockAdjustmentId: Id,
            productId: productId,
            quantityChange: quantityChange,
            unitCode: unitCode,
            secondaryQuantityChange: secondaryQuantityChange,
            secondaryUnitCode: secondaryUnitCode,
            batchNumber: batchNumber,
            unitCost: unitCost,
            lineNotes: lineNotes
        );

        _items.Add(item);
    }
}

public class StockAdjustmentItem : Entity<Guid>
{
    public Guid StockAdjustmentId { get; private set; }
    public Guid ProductId { get; private set; }

    /// <summary>
    /// Signed quantity change: positive increases stock, negative decreases stock.
    /// </summary>
    public decimal QuantityChange { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public decimal? SecondaryQuantityChange { get; private set; }
    public string? SecondaryUnitCode { get; private set; }
    public string? BatchNumber { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? LineNotes { get; private set; }

    // Navigation
    public StockAdjustment StockAdjustment { get; private set; } = null!;

    protected StockAdjustmentItem() { }

    public StockAdjustmentItem(
        Guid id,
        Guid stockAdjustmentId,
        Guid productId,
        decimal quantityChange,
        string unitCode,
        decimal? secondaryQuantityChange = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null,
        decimal unitCost = 0m,
        string? lineNotes = null) : base(id)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (quantityChange == 0)
            throw new ArgumentException("QuantityChange cannot be zero.", nameof(quantityChange));
        if (string.IsNullOrWhiteSpace(unitCode))
            throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        StockAdjustmentId = stockAdjustmentId;
        ProductId = productId;
        QuantityChange = quantityChange;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        SecondaryQuantityChange = secondaryQuantityChange;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
        BatchNumber = batchNumber?.Trim();
        UnitCost = unitCost;
        LineNotes = lineNotes?.Trim();
    }
}
