using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Entities;

/// <summary>
/// Hierarchical product category entity.
/// Supports multi-level categorization (e.g. Polymers -> Polyethylene -> HDPE).
/// </summary>
public class ProductCategory : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid? ParentId { get; private set; }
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

    // Navigation
    public ProductCategory? Parent { get; private set; }
    public ICollection<ProductCategory> SubCategories { get; private set; } = new List<ProductCategory>();
    public ICollection<Product> Products { get; private set; } = new List<Product>();

    protected ProductCategory() { }

    public ProductCategory(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        Guid? parentId = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Category code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name cannot be empty.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        ParentId = parentId;
        IsActive = true;
    }

    public void Update(string name, Guid? parentId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name cannot be empty.", nameof(name));
        if (parentId == Id)
            throw new InvalidOperationException("A category cannot be its own parent.");

        Name = name.Trim();
        ParentId = parentId;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
