using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class PosRegister : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public string RegisterCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid DefaultWarehouseId { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected PosRegister() { }

    public PosRegister(
        Guid id,
        Guid tenantId,
        Guid branchId,
        string registerCode,
        string name,
        Guid defaultWarehouseId) : base(id)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("BranchId cannot be empty.", nameof(branchId));
        if (string.IsNullOrWhiteSpace(registerCode))
            throw new ArgumentException("RegisterCode cannot be empty.", nameof(registerCode));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (defaultWarehouseId == Guid.Empty)
            throw new ArgumentException("DefaultWarehouseId cannot be empty.", nameof(defaultWarehouseId));

        TenantId = tenantId;
        BranchId = branchId;
        RegisterCode = registerCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        DefaultWarehouseId = defaultWarehouseId;
        IsActive = true;
    }

    public void Update(string name, Guid defaultWarehouseId, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (defaultWarehouseId == Guid.Empty)
            throw new ArgumentException("DefaultWarehouseId cannot be empty.", nameof(defaultWarehouseId));

        Name = name.Trim();
        DefaultWarehouseId = defaultWarehouseId;
        IsActive = isActive;
    }
}
