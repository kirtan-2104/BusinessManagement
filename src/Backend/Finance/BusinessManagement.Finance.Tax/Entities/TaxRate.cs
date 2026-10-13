using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Tax.Entities;

public class TaxRate : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public TaxRegime Regime { get; set; } = TaxRegime.GST_India;
    public decimal RatePercent { get; set; }
    public decimal CgstRate { get; set; }
    public decimal SgstRate { get; set; }
    public decimal IgstRate { get; set; }
    public decimal VatRate { get; set; }
    public decimal CessRate { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSystem { get; set; } = false;
    public string? Description { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft Delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public TaxRate()
    {
        Id = Guid.NewGuid();
    }

    public TaxRate(
        Guid tenantId,
        string code,
        string name,
        TaxRegime regime,
        decimal ratePercent,
        decimal cgstRate,
        decimal sgstRate,
        decimal igstRate,
        DateTime effectiveFrom,
        DateTime? effectiveTo = null,
        decimal vatRate = 0m,
        decimal cessRate = 0m,
        bool isSystem = false,
        string? description = null,
        string createdBy = "SYSTEM")
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Regime = regime;
        RatePercent = ratePercent;
        CgstRate = cgstRate;
        SgstRate = sgstRate;
        IgstRate = igstRate;
        VatRate = vatRate;
        CessRate = cessRate;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsActive = true;
        IsSystem = isSystem;
        Description = description?.Trim();
        CreatedAt = DateTime.UtcNow;
        CreatedBy = createdBy;
    }

    public void Update(
        string name,
        decimal ratePercent,
        decimal cgstRate,
        decimal sgstRate,
        decimal igstRate,
        DateTime effectiveFrom,
        DateTime? effectiveTo,
        decimal vatRate,
        decimal cessRate,
        bool isActive,
        string? description,
        string updatedBy)
    {
        Name = name.Trim();
        RatePercent = ratePercent;
        CgstRate = cgstRate;
        SgstRate = sgstRate;
        IgstRate = igstRate;
        VatRate = vatRate;
        CessRate = cessRate;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsActive = isActive;
        Description = description?.Trim();
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }

    public bool IsEffectiveAt(DateTime date)
    {
        if (!IsActive || IsDeleted) return false;
        if (date < EffectiveFrom) return false;
        if (EffectiveTo.HasValue && date > EffectiveTo.Value) return false;
        return true;
    }
}
