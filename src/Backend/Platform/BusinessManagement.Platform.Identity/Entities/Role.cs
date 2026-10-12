using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Identity.Entities;

/// <summary>
/// Tenant-scoped role (e.g. Owner, Purchase Manager, Sales Executive, Accountant, Inventory Clerk).
/// </summary>
public class Role : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsSystemRole { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation collections
    public ICollection<RolePermission> RolePermissions { get; private set; } = new List<RolePermission>();
    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();

    protected Role() { }

    public Role(
        Guid id,
        Guid tenantId,
        string name,
        string? description = null,
        bool isSystemRole = false) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Role name cannot be empty.", nameof(name));

        TenantId = tenantId;
        Name = name.Trim();
        Description = description?.Trim();
        IsSystemRole = isSystemRole;
    }

    public void Update(string name, string? description)
    {
        if (IsSystemRole)
            throw new InvalidOperationException("System roles cannot be renamed.");
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Role name cannot be empty.", nameof(name));

        Name = name.Trim();
        Description = description?.Trim();
    }
}
