using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Manufacturing.Entities;

public class BillOfMaterials : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid FinishedGoodProductId { get; private set; }
    public string FinishedGoodProductCode { get; private set; } = string.Empty;
    public string FinishedGoodProductName { get; private set; } = string.Empty;

    public string BomCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal OutputQuantity { get; private set; } = 1m;
    public string UnitCode { get; private set; } = "PCS";

    public decimal LaborCostPerBatch { get; private set; }
    public decimal OverheadCostPerBatch { get; private set; }
    public BomStatus Status { get; private set; } = BomStatus.Draft;
    public string? Notes { get; private set; }

    private readonly List<BomItem> _items = new();
    public IReadOnlyCollection<BomItem> Items => _items.AsReadOnly();

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected BillOfMaterials() { }

    public BillOfMaterials(
        Guid id,
        Guid tenantId,
        Guid finishedGoodProductId,
        string finishedGoodProductCode,
        string finishedGoodProductName,
        string bomCode,
        string name,
        decimal outputQuantity,
        string unitCode,
        decimal laborCostPerBatch = 0m,
        decimal overheadCostPerBatch = 0m,
        string? notes = null) : base(id)
    {
        if (finishedGoodProductId == Guid.Empty)
            throw new ArgumentException("FinishedGoodProductId cannot be empty.", nameof(finishedGoodProductId));
        if (string.IsNullOrWhiteSpace(bomCode))
            throw new ArgumentException("BomCode cannot be empty.", nameof(bomCode));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (outputQuantity <= 0)
            throw new ArgumentException("OutputQuantity must be greater than zero.", nameof(outputQuantity));

        TenantId = tenantId;
        FinishedGoodProductId = finishedGoodProductId;
        FinishedGoodProductCode = finishedGoodProductCode.Trim();
        FinishedGoodProductName = finishedGoodProductName.Trim();
        BomCode = bomCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        OutputQuantity = outputQuantity;
        UnitCode = string.IsNullOrWhiteSpace(unitCode) ? "PCS" : unitCode.Trim().ToUpperInvariant();
        LaborCostPerBatch = Math.Max(0m, laborCostPerBatch);
        OverheadCostPerBatch = Math.Max(0m, overheadCostPerBatch);
        Status = BomStatus.Draft;
        Notes = notes?.Trim();
    }

    public BomItem AddItem(
        Guid rawMaterialProductId,
        string rawMaterialProductCode,
        string rawMaterialProductName,
        decimal quantityPerBatch,
        string unitCode,
        decimal scrapPercent = 0m,
        decimal estimatedUnitCost = 0m)
    {
        var item = new BomItem(
            Guid.NewGuid(),
            TenantId,
            Id,
            rawMaterialProductId,
            rawMaterialProductCode,
            rawMaterialProductName,
            quantityPerBatch,
            unitCode,
            scrapPercent,
            estimatedUnitCost);

        _items.Add(item);
        return item;
    }

    public decimal CalculateTotalBatchCost()
    {
        var rawMaterialTotal = _items.Sum(i => i.LineCost);
        return rawMaterialTotal + LaborCostPerBatch + OverheadCostPerBatch;
    }

    public decimal CalculateUnitCost()
    {
        if (OutputQuantity <= 0) return 0m;
        return Math.Round(CalculateTotalBatchCost() / OutputQuantity, 2, MidpointRounding.AwayFromZero);
    }

    public void Activate()
    {
        if (!_items.Any())
            throw new InvalidOperationException("Cannot activate a BOM with no raw material components.");

        Status = BomStatus.Active;
    }

    public void Deprecate()
    {
        Status = BomStatus.Obsolete;
    }
}
