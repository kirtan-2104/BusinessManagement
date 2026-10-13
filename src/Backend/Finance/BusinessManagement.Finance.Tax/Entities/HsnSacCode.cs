using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Tax.Entities;

public class HsnSacCode : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public string Code { get; set; } = string.Empty; // e.g. "3901"
    public HsnSacType Type { get; set; } = HsnSacType.HSN;
    public string Description { get; set; } = string.Empty;
    public string? Chapter { get; set; } // e.g. "39"
    public string? Heading { get; set; }
    public Guid? DefaultTaxRateId { get; set; }
    public decimal? DefaultRatePercent { get; set; }
    public bool IsReverseChargeDefault { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public bool IsSystem { get; set; } = false;

    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft Delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public HsnSacCode()
    {
        Id = Guid.NewGuid();
    }

    public HsnSacCode(
        Guid tenantId,
        string code,
        HsnSacType type,
        string description,
        string? chapter = null,
        string? heading = null,
        Guid? defaultTaxRateId = null,
        decimal? defaultRatePercent = null,
        bool isReverseChargeDefault = false,
        bool isSystem = false,
        string createdBy = "SYSTEM")
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Type = type;
        Description = description.Trim();
        Chapter = chapter?.Trim();
        Heading = heading?.Trim();
        DefaultTaxRateId = defaultTaxRateId;
        DefaultRatePercent = defaultRatePercent;
        IsReverseChargeDefault = isReverseChargeDefault;
        IsActive = true;
        IsSystem = isSystem;
        CreatedAt = DateTime.UtcNow;
        CreatedBy = createdBy;
    }

    public void Update(
        string description,
        string? chapter,
        string? heading,
        Guid? defaultTaxRateId,
        decimal? defaultRatePercent,
        bool isReverseChargeDefault,
        bool isActive,
        string updatedBy)
    {
        Description = description.Trim();
        Chapter = chapter?.Trim();
        Heading = heading?.Trim();
        DefaultTaxRateId = defaultTaxRateId;
        DefaultRatePercent = defaultRatePercent;
        IsReverseChargeDefault = isReverseChargeDefault;
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }
}
