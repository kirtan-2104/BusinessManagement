using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Sales.Entities;

public class DeliveryNote : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<DeliveryNoteItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; } // Origin Godown
    public Guid CustomerId { get; private set; }
    public Guid? SalesOrderId { get; private set; }
    public string DeliveryNumber { get; private set; } = string.Empty;
    public DateTime DeliveryDate { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public string? VehicleNumber { get; private set; }
    public string? TransporterName { get; private set; }
    public string? Notes { get; private set; }

    public DateTime? DispatchedAt { get; private set; }
    public string? DispatchedBy { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public IReadOnlyCollection<DeliveryNoteItem> Items => _items.AsReadOnly();

    protected DeliveryNote() { }

    public DeliveryNote(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid customerId,
        string deliveryNumber,
        DateTime deliveryDate,
        Guid? salesOrderId = null,
        string? vehicleNumber = null,
        string? transporterName = null,
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (warehouseId == Guid.Empty) throw new ArgumentException("WarehouseId cannot be empty.", nameof(warehouseId));
        if (customerId == Guid.Empty) throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(deliveryNumber)) throw new ArgumentException("DeliveryNumber cannot be empty.", nameof(deliveryNumber));

        TenantId = tenantId;
        BranchId = branchId;
        WarehouseId = warehouseId;
        CustomerId = customerId;
        SalesOrderId = salesOrderId;
        DeliveryNumber = deliveryNumber.Trim().ToUpperInvariant();
        DeliveryDate = deliveryDate;
        Status = DeliveryStatus.Draft;
        VehicleNumber = vehicleNumber?.Trim();
        TransporterName = transporterName?.Trim();
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal dispatchedQty,
        string unitCode,
        decimal? secondaryQty = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null)
    {
        if (Status != DeliveryStatus.Draft)
            throw new InvalidOperationException("Cannot add items to a non-draft delivery note.");
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (dispatchedQty <= 0)
            throw new ArgumentException("Dispatched quantity must be positive.", nameof(dispatchedQty));
        if (string.IsNullOrWhiteSpace(unitCode))
            throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        var item = new DeliveryNoteItem(
            id: Guid.NewGuid(),
            tenantId: TenantId,
            deliveryNoteId: Id,
            productId: productId,
            dispatchedQty: dispatchedQty,
            unitCode: unitCode,
            secondaryQty: secondaryQty,
            secondaryUnitCode: secondaryUnitCode,
            batchNumber: batchNumber
        );

        _items.Add(item);
    }

    public void Dispatch(string dispatchedBy)
    {
        if (Status != DeliveryStatus.Draft)
            throw new InvalidOperationException("Only draft delivery notes can be dispatched.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot dispatch a delivery note without line items.");

        Status = DeliveryStatus.Dispatched;
        DispatchedAt = DateTime.UtcNow;
        DispatchedBy = string.IsNullOrWhiteSpace(dispatchedBy) ? "SYSTEM" : dispatchedBy.Trim();
    }

    public void Cancel()
    {
        if (Status == DeliveryStatus.Dispatched)
            throw new InvalidOperationException("Dispatched delivery notes cannot be cancelled directly. Use Sales Return.");

        Status = DeliveryStatus.Cancelled;
    }
}

public class DeliveryNoteItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid DeliveryNoteId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal DispatchedQty { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;

    public decimal? SecondaryQty { get; private set; }
    public string? SecondaryUnitCode { get; private set; }
    public string? BatchNumber { get; private set; }

    // Navigation
    public DeliveryNote DeliveryNote { get; private set; } = null!;

    protected DeliveryNoteItem() { }

    public DeliveryNoteItem(
        Guid id,
        Guid tenantId,
        Guid deliveryNoteId,
        Guid productId,
        decimal dispatchedQty,
        string unitCode,
        decimal? secondaryQty = null,
        string? secondaryUnitCode = null,
        string? batchNumber = null) : base(id)
    {
        TenantId = tenantId;
        DeliveryNoteId = deliveryNoteId;
        ProductId = productId;
        DispatchedQty = dispatchedQty;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        SecondaryQty = secondaryQty;
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
        BatchNumber = batchNumber?.Trim();
    }
}
