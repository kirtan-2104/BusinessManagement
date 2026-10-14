using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Manufacturing.Entities;

public class ProductionOrder : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public Guid BomId { get; private set; }
    public Guid FinishedGoodProductId { get; private set; }
    public string FinishedGoodProductCode { get; private set; } = string.Empty;
    public string FinishedGoodProductName { get; private set; } = string.Empty;

    public decimal PlannedQuantity { get; private set; }
    public decimal CompletedQuantity { get; private set; }
    public decimal ScrappedQuantity { get; private set; }
    public string UnitCode { get; private set; } = "PCS";

    public Guid SourceRawWarehouseId { get; private set; }
    public Guid TargetFinishedWarehouseId { get; private set; }

    public DateTime ScheduledStartDate { get; private set; }
    public DateTime ScheduledEndDate { get; private set; }
    public DateTime? ActualStartDate { get; private set; }
    public DateTime? ActualEndDate { get; private set; }

    public ProductionOrderStatus Status { get; private set; } = ProductionOrderStatus.Draft;
    public string? Notes { get; private set; }

    // Navigation
    public BillOfMaterials? BillOfMaterials { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected ProductionOrder() { }

    public ProductionOrder(
        Guid id,
        Guid tenantId,
        string orderNumber,
        Guid bomId,
        Guid finishedGoodProductId,
        string finishedGoodProductCode,
        string finishedGoodProductName,
        decimal plannedQuantity,
        string unitCode,
        Guid sourceRawWarehouseId,
        Guid targetFinishedWarehouseId,
        DateTime scheduledStartDate,
        DateTime scheduledEndDate,
        string? notes = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
            throw new ArgumentException("OrderNumber cannot be empty.", nameof(orderNumber));
        if (bomId == Guid.Empty)
            throw new ArgumentException("BomId cannot be empty.", nameof(bomId));
        if (finishedGoodProductId == Guid.Empty)
            throw new ArgumentException("FinishedGoodProductId cannot be empty.", nameof(finishedGoodProductId));
        if (plannedQuantity <= 0)
            throw new ArgumentException("PlannedQuantity must be greater than zero.", nameof(plannedQuantity));
        if (sourceRawWarehouseId == Guid.Empty)
            throw new ArgumentException("SourceRawWarehouseId cannot be empty.", nameof(sourceRawWarehouseId));
        if (targetFinishedWarehouseId == Guid.Empty)
            throw new ArgumentException("TargetFinishedWarehouseId cannot be empty.", nameof(targetFinishedWarehouseId));

        TenantId = tenantId;
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        BomId = bomId;
        FinishedGoodProductId = finishedGoodProductId;
        FinishedGoodProductCode = finishedGoodProductCode.Trim();
        FinishedGoodProductName = finishedGoodProductName.Trim();
        PlannedQuantity = plannedQuantity;
        CompletedQuantity = 0m;
        ScrappedQuantity = 0m;
        UnitCode = string.IsNullOrWhiteSpace(unitCode) ? "PCS" : unitCode.Trim().ToUpperInvariant();
        SourceRawWarehouseId = sourceRawWarehouseId;
        TargetFinishedWarehouseId = targetFinishedWarehouseId;
        ScheduledStartDate = scheduledStartDate;
        ScheduledEndDate = scheduledEndDate;
        Status = ProductionOrderStatus.Draft;
        Notes = notes?.Trim();
    }

    public void Plan()
    {
        if (Status != ProductionOrderStatus.Draft)
            throw new InvalidOperationException($"Cannot plan an order in status {Status}.");

        Status = ProductionOrderStatus.Planned;
    }

    public void Release()
    {
        if (Status != ProductionOrderStatus.Draft && Status != ProductionOrderStatus.Planned)
            throw new InvalidOperationException($"Cannot release an order in status {Status}.");

        Status = ProductionOrderStatus.Released;
    }

    public void StartProduction()
    {
        if (Status != ProductionOrderStatus.Released)
            throw new InvalidOperationException($"Cannot start production when order is {Status}. Must be Released first.");

        Status = ProductionOrderStatus.InProduction;
        ActualStartDate ??= DateTime.UtcNow;
    }

    public void RecordOutput(decimal completedQty, decimal scrappedQty = 0m)
    {
        if (Status != ProductionOrderStatus.InProduction)
            throw new InvalidOperationException("Can only record output when order is InProduction.");
        if (completedQty < 0)
            throw new ArgumentException("Completed quantity cannot be negative.", nameof(completedQty));

        CompletedQuantity += completedQty;
        ScrappedQuantity += Math.Max(0m, scrappedQty);

        if (CompletedQuantity >= PlannedQuantity)
        {
            Status = ProductionOrderStatus.Completed;
            ActualEndDate = DateTime.UtcNow;
        }
    }

    public void Cancel(string reason)
    {
        if (Status == ProductionOrderStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed production order.");

        Status = ProductionOrderStatus.Cancelled;
        Notes = string.IsNullOrWhiteSpace(Notes) ? $"Cancelled: {reason}" : $"{Notes} | Cancelled: {reason}";
    }
}
