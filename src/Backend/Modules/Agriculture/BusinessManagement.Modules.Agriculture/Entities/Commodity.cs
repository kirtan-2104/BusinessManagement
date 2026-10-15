using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class Commodity : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string CommodityCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public CommodityCategory Category { get; private set; } = CommodityCategory.Grains;
    public string StandardUnit { get; private set; } = "MT"; // Metric Ton, Quintal, KG
    public decimal MoistureTolerancePercentage { get; private set; } // e.g. 12.0%
    public decimal ForeignMatterTolerancePercentage { get; private set; } // e.g. 2.0%
    public bool IsPerishable { get; private set; }
    public string? Description { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected Commodity() : base(Guid.NewGuid()) { }

    public Commodity(
        Guid id,
        Guid tenantId,
        string commodityCode,
        string name,
        CommodityCategory category,
        string standardUnit,
        decimal moistureTolerancePercentage,
        decimal foreignMatterTolerancePercentage,
        bool isPerishable,
        string? description = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        CommodityCode = commodityCode;
        Name = name;
        Category = category;
        StandardUnit = standardUnit;
        MoistureTolerancePercentage = moistureTolerancePercentage;
        ForeignMatterTolerancePercentage = foreignMatterTolerancePercentage;
        IsPerishable = isPerishable;
        Description = description;
    }

    public void UpdateDetails(
        string name,
        CommodityCategory category,
        string standardUnit,
        decimal moistureTolerance,
        decimal foreignMatterTolerance,
        bool isPerishable,
        string? description)
    {
        Name = name;
        Category = category;
        StandardUnit = standardUnit;
        MoistureTolerancePercentage = moistureTolerance;
        ForeignMatterTolerancePercentage = foreignMatterTolerance;
        IsPerishable = isPerishable;
        Description = description;
    }
}
