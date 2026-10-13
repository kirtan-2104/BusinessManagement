using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Inventory.Entities;

public class WarehouseTransfer : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<WarehouseTransferItem> _items = [];

    public Guid TenantId { get; private set; }
    public string TransferNumber { get; private set; } = string.Empty;
    public Guid SourceWarehouseId { get; private set; }
    public Guid DestinationWarehouseId { get; private set; }
    public DateTime TransferDate { get; private set; }
    public TransferStatus Status { get; private set; } = TransferStatus.Completed;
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

    public IReadOnlyCollection<WarehouseTransferItem> Items => _items.AsReadOnly();

    protected WarehouseTransfer() { }

    public WarehouseTransfer(
        Guid id,
        Guid tenantId,
        string transferNumber,
        Guid sourceWarehouseId,
        Guid destinationWarehouseId,
        DateTime transferDate,
        string? notes = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(transferNumber))
            throw new ArgumentException("TransferNumber cannot be empty.", nameof(transferNumber));
        if (sourceWarehouseId == Guid.Empty)
            throw new ArgumentException("SourceWarehouseId cannot be empty.", nameof(sourceWarehouseId));
        if (destinationWarehouseId == Guid.Empty)
            throw new ArgumentException("DestinationWarehouseId cannot be empty.", nameof(destinationWarehouseId));
        if (sourceWarehouseId == destinationWarehouseId)
            throw new ArgumentException("Source and Destination warehouses cannot be identical.", nameof(destinationWarehouseId));

        TenantId = tenantId;
        TransferNumber = transferNumber.Trim().ToUpperInvariant();
        SourceWarehouseId = sourceWarehouseId;
        DestinationWarehouseId = destinationWarehouseId;
        TransferDate = transferDate;
        Status = TransferStatus.Completed;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal quantity,
        string unitCode,
        decimal? secondaryQuantity = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null)
    {
        var item = new WarehouseTransferItem(
            id: Guid.NewGuid(),
            warehouseTransferId: Id,
            productId: productId,
            quantity: quantity,
            unitCode: unitCode,
            secondaryQuantity: secondaryQuantity,
            secondaryUnitCode: secondaryUnitCode,
            batchNumber: batchNumber
        );

        _items.Add(item);
    }
}

public class WarehouseTransferItem : Entity<Guid>
{
    public Guid WarehouseTransferId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public decimal? SecondaryQuantity { get; private set; }
    public string? SecondaryUnitCode { get; private set; }
    public string? BatchNumber { get; private set; }

    // Navigation
    public WarehouseTransfer WarehouseTransfer { get; private set; } = null!;

    protected WarehouseTransferItem() { }

    public WarehouseTransferItem(
        Guid id,
        Guid warehouseTransferId,
        Guid productId,
        decimal quantity,
        string unitCode,
        decimal? secondaryQuantity = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null) : base(id)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (quantity <= 0)
            throw new ArgumentException("Transfer quantity must be positive.", nameof(quantity));
        if (string.IsNullOrWhiteSpace(unitCode))
            throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        WarehouseTransferId = warehouseTransferId;
        ProductId = productId;
        Quantity = quantity;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        SecondaryQuantity = secondaryQuantity;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
        BatchNumber = batchNumber?.Trim();
    }
}
