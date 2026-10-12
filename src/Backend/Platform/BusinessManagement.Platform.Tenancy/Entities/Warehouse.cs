using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Tenancy.Entities;

/// <summary>
/// Physical or virtual storage location belonging to a specific branch and tenant.
/// </summary>
public class Warehouse : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigation properties
    public Branch Branch { get; private set; } = null!;

    protected Warehouse() { }

    public Warehouse(
        Guid id,
        Guid tenantId,
        Guid branchId,
        string code,
        string name,
        string? address = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Warehouse code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Warehouse name cannot be empty.", nameof(name));

        TenantId = tenantId;
        BranchId = branchId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Address = address?.Trim();
        IsActive = true;
    }

    public void Update(string name, string? address)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Warehouse name cannot be empty.", nameof(name));

        Name = name.Trim();
        Address = address?.Trim();
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
