using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payment.Entities;

public class ExpenseCategory : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string? Description { get; private set; }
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

    protected ExpenseCategory() { }

    public ExpenseCategory(
        Guid id,
        Guid tenantId,
        string name,
        string code,
        string? description = null,
        bool isActive = true) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Expense category name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Expense category code is required.", nameof(code));

        TenantId = tenantId;
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();
        IsActive = isActive;
    }

    public void Update(string name, string? description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Expense category name cannot be empty.", nameof(name));

        Name = name.Trim();
        Description = description?.Trim();
        IsActive = isActive;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }
}
