using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Manufacturing.Entities;

public class BomItem : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid BomId { get; private set; }
    public Guid RawMaterialProductId { get; private set; }
    public string RawMaterialProductCode { get; private set; } = string.Empty;
    public string RawMaterialProductName { get; private set; } = string.Empty;

    public decimal QuantityPerBatch { get; private set; }
    public string UnitCode { get; private set; } = "KG";
    public decimal ScrapPercent { get; private set; }
    public decimal EstimatedUnitCost { get; private set; }

    public decimal EffectiveQuantityPerBatch => QuantityPerBatch * (1m + (ScrapPercent / 100m));
    public decimal LineCost => EffectiveQuantityPerBatch * EstimatedUnitCost;

    // Navigation
    public BillOfMaterials? BillOfMaterials { get; private set; }

    protected BomItem() { }

    public BomItem(
        Guid id,
        Guid tenantId,
        Guid bomId,
        Guid rawMaterialProductId,
        string rawMaterialProductCode,
        string rawMaterialProductName,
        decimal quantityPerBatch,
        string unitCode,
        decimal scrapPercent = 0m,
        decimal estimatedUnitCost = 0m) : base(id)
    {
        if (bomId == Guid.Empty)
            throw new ArgumentException("BomId cannot be empty.", nameof(bomId));
        if (rawMaterialProductId == Guid.Empty)
            throw new ArgumentException("RawMaterialProductId cannot be empty.", nameof(rawMaterialProductId));
        if (string.IsNullOrWhiteSpace(rawMaterialProductName))
            throw new ArgumentException("RawMaterialProductName cannot be empty.", nameof(rawMaterialProductName));
        if (quantityPerBatch <= 0)
            throw new ArgumentException("QuantityPerBatch must be greater than zero.", nameof(quantityPerBatch));

        TenantId = tenantId;
        BomId = bomId;
        RawMaterialProductId = rawMaterialProductId;
        RawMaterialProductCode = rawMaterialProductCode.Trim();
        RawMaterialProductName = rawMaterialProductName.Trim();
        QuantityPerBatch = quantityPerBatch;
        UnitCode = string.IsNullOrWhiteSpace(unitCode) ? "KG" : unitCode.Trim().ToUpperInvariant();
        ScrapPercent = Math.Max(0m, scrapPercent);
        EstimatedUnitCost = Math.Max(0m, estimatedUnitCost);
    }
}
