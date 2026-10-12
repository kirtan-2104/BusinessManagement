using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Purchase.Entities;

public class GoodsReceiptNote : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<GoodsReceiptNoteItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid? PurchaseOrderId { get; private set; }
    public string GrnNumber { get; private set; } = string.Empty;
    public DateTime ReceivedDate { get; private set; }
    public string? ChallanNumber { get; private set; }
    public string? VehicleNumber { get; private set; }
    public GoodsReceiptStatus Status { get; private set; } = GoodsReceiptStatus.Draft;

    public string? InspectedBy { get; private set; }
    public string? InspectionNotes { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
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

    public IReadOnlyCollection<GoodsReceiptNoteItem> Items => _items.AsReadOnly();

    protected GoodsReceiptNote() { }

    public GoodsReceiptNote(
        Guid id,
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid supplierId,
        string grnNumber,
        DateTime receivedDate,
        Guid? purchaseOrderId = null,
        string? challanNumber = null,
        string? vehicleNumber = null,
        string? notes = null) : base(id)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (warehouseId == Guid.Empty) throw new ArgumentException("WarehouseId cannot be empty.", nameof(warehouseId));
        if (supplierId == Guid.Empty) throw new ArgumentException("SupplierId cannot be empty.", nameof(supplierId));
        if (string.IsNullOrWhiteSpace(grnNumber)) throw new ArgumentException("GrnNumber cannot be empty.", nameof(grnNumber));

        TenantId = tenantId;
        BranchId = branchId;
        WarehouseId = warehouseId;
        SupplierId = supplierId;
        PurchaseOrderId = purchaseOrderId;
        GrnNumber = grnNumber.Trim().ToUpperInvariant();
        ReceivedDate = receivedDate;
        ChallanNumber = challanNumber?.Trim();
        VehicleNumber = vehicleNumber?.Trim();
        Status = GoodsReceiptStatus.Draft;
        Notes = notes?.Trim();
    }

    public void AddItem(
        Guid productId,
        decimal receivedQty,
        string unitCode,
        decimal? receivedBags = null,
        string? batchNumber = null,
        string? remarks = null)
    {
        EnsureNotPosted("Cannot add items to a posted goods receipt.");

        var item = new GoodsReceiptNoteItem(
            id: Guid.NewGuid(),
            goodsReceiptNoteId: Id,
            productId: productId,
            receivedQty: receivedQty,
            unitCode: unitCode,
            receivedBags: receivedBags,
            batchNumber: batchNumber,
            remarks: remarks
        );

        _items.Add(item);
    }

    public void ClearItems()
    {
        EnsureNotPosted("Cannot modify items on a posted goods receipt.");
        _items.Clear();
    }

    public void Inspect(string inspectedBy, string? inspectionNotes)
    {
        EnsureNotPosted("Cannot inspect an already posted goods receipt.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Goods receipt must contain at least one item to inspect.");

        Status = GoodsReceiptStatus.Inspected;
        InspectedBy = inspectedBy;
        InspectionNotes = inspectionNotes?.Trim();
    }

    public void Post(string postedBy)
    {
        EnsureNotPosted("Goods receipt is already posted.");
        if (Status == GoodsReceiptStatus.Cancelled)
            throw new InvalidOperationException("Cannot post a cancelled goods receipt.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot post an empty goods receipt.");

        Status = GoodsReceiptStatus.Posted;
        PostedAt = DateTime.UtcNow;
        PostedBy = postedBy;
    }

    public void Cancel()
    {
        EnsureNotPosted("Cannot cancel a posted goods receipt. A reversal or debit note must be issued instead.");
        Status = GoodsReceiptStatus.Cancelled;
    }

    private void EnsureNotPosted(string message)
    {
        if (Status == GoodsReceiptStatus.Posted)
            throw new InvalidOperationException(message);
    }
}

public class GoodsReceiptNoteItem : Entity<Guid>
{
    public Guid GoodsReceiptNoteId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal ReceivedQty { get; private set; } // Weight KG or primary quantity
    public string UnitCode { get; private set; } = "KG";
    public decimal? ReceivedBags { get; private set; } // Dual-unit bag count
    public string? BatchNumber { get; private set; }
    public string? Remarks { get; private set; }

    // Navigation
    public GoodsReceiptNote GoodsReceiptNote { get; private set; } = null!;

    protected GoodsReceiptNoteItem() { }

    public GoodsReceiptNoteItem(
        Guid id,
        Guid goodsReceiptNoteId,
        Guid productId,
        decimal receivedQty,
        string unitCode,
        decimal? receivedBags = null,
        string? batchNumber = null,
        string? remarks = null) : base(id)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId cannot be empty.", nameof(productId));
        if (receivedQty <= 0) throw new ArgumentException("Received quantity must be positive.", nameof(receivedQty));
        if (string.IsNullOrWhiteSpace(unitCode)) throw new ArgumentException("UnitCode cannot be empty.", nameof(unitCode));

        GoodsReceiptNoteId = goodsReceiptNoteId;
        ProductId = productId;
        ReceivedQty = receivedQty;
        UnitCode = unitCode.Trim().ToUpperInvariant();
        ReceivedBags = receivedBags;
        BatchNumber = batchNumber?.Trim();
        Remarks = remarks?.Trim();
    }
}
