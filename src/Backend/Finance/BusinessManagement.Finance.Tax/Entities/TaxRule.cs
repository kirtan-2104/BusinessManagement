using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Tax.Entities;

public class TaxRule : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public TaxRegime Regime { get; set; } = TaxRegime.GST_India;
    public string? OriginCountry { get; set; }
    public string? OriginStateCode { get; set; }
    public string? DestinationCountry { get; set; }
    public string? DestinationStateCode { get; set; }
    public Guid? HsnSacCodeId { get; set; }
    public Guid TaxRateId { get; set; }
    public TaxRate? TaxRate { get; set; }
    public bool IsReverseCharge { get; set; } = false;
    public int Priority { get; set; } = 0;
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft Delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public TaxRule()
    {
        Id = Guid.NewGuid();
    }

    public TaxRule(
        Guid tenantId,
        TaxRegime regime,
        Guid taxRateId,
        DateTime effectiveFrom,
        DateTime? effectiveTo = null,
        string? originCountry = null,
        string? originStateCode = null,
        string? destinationCountry = null,
        string? destinationStateCode = null,
        Guid? hsnSacCodeId = null,
        bool isReverseCharge = false,
        int priority = 0,
        string createdBy = "SYSTEM")
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        Regime = regime;
        TaxRateId = taxRateId;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        OriginCountry = originCountry?.Trim().ToUpperInvariant();
        OriginStateCode = originStateCode?.Trim();
        DestinationCountry = destinationCountry?.Trim().ToUpperInvariant();
        DestinationStateCode = destinationStateCode?.Trim();
        HsnSacCodeId = hsnSacCodeId;
        IsReverseCharge = isReverseCharge;
        Priority = priority;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        CreatedBy = createdBy;
    }
}
