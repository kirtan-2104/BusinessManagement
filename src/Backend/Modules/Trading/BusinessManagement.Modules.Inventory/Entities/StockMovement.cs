using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Inventory.Entities;

/// <summary>
/// Authoritative, immutable stock ledger movement entry.
/// Quantity is positive for stock additions (Receipt, TransferIn, Return)
/// and negative for stock subtractions (Issue, TransferOut).
/// Inventory balances are strictly derived from these records.
/// </summary>
public class StockMovement : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public MovementType MovementType { get; private set; }

    /// <summary>
    /// Signed quantity in the product's primary unit (e.g. KG).
    /// Positive for stock influx, negative for outflux.
    /// </summary>
    public decimal Quantity { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;

    /// <summary>
    /// Optional secondary quantity (e.g. Bags count) for dual-unit tracking.
    /// </summary>
    public decimal? SecondaryQuantity { get; private set; }
    public string? SecondaryUnitCode { get; private set; }

    public string? BatchNumber { get; private set; }

    /// <summary>
    /// Originating document type (e.g. "GoodsReceiptNote", "SalesDelivery", "WarehouseTransfer")
    /// </summary>
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid ReferenceId { get; private set; }
    public string ReferenceNumber { get; private set; } = string.Empty;

    public DateTime MovementDate { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? Notes { get; private set; }

    // Audit fields (Immutable once written)
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected StockMovement() { }

    public StockMovement(
        Guid id,
        Guid tenantId,
        Guid warehouseId,
        Guid productId,
        MovementType movementType,
        decimal quantity,
        string unitCode,
        string referenceType,
        Guid referenceId,
        string referenceNumber,
        DateTime movementDate,
        decimal unitCost = 0m,
        decimal? secondaryQuantity = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null,
        string? notes = null) : base(id)
    {
        if (warehouseId == Guid.Empty)
            throw new ArgumentException("WarehouseId cannot be empty.", nameof(warehouseId));
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (string.IsNullOrWhiteSpace(unitCode))
            throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));
        if (string.IsNullOrWhiteSpace(referenceType))
            throw new ArgumentException("ReferenceType cannot be empty.", nameof(referenceType));
        if (referenceId == Guid.Empty)
            throw new ArgumentException("ReferenceId cannot be empty.", nameof(referenceId));

        TenantId = tenantId;
        WarehouseId = warehouseId;
        ProductId = productId;
        MovementType = movementType;
        Quantity = quantity;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        SecondaryQuantity = secondaryQuantity;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
        BatchNumber = batchNumber?.Trim();
        ReferenceType = referenceType.Trim();
        ReferenceId = referenceId;
        ReferenceNumber = referenceNumber.Trim();
        MovementDate = movementDate;
        UnitCost = unitCost;
        Notes = notes?.Trim();
    }
}
