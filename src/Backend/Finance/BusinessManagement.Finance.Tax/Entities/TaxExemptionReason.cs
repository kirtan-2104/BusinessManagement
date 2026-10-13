using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Tax.Entities;

public class TaxExemptionReason : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public string Code { get; set; } = string.Empty; // e.g. "NIL_RATED", "EXEMPT_SUPPLY", "SEZ_ZERO_RATED"
    public string Name { get; set; } = string.Empty;
    public string? LegalReference { get; set; }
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

    public TaxExemptionReason()
    {
        Id = Guid.NewGuid();
    }

    public TaxExemptionReason(
        Guid tenantId,
        string code,
        string name,
        string? legalReference = null,
        bool isSystem = false,
        string createdBy = "SYSTEM")
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        LegalReference = legalReference?.Trim();
        IsActive = true;
        IsSystem = isSystem;
        CreatedAt = DateTime.UtcNow;
        CreatedBy = createdBy;
    }
}
