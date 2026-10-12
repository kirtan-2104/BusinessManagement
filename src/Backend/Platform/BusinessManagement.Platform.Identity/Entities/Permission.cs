using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Identity.Entities;

/// <summary>
/// System-wide permission definition following the standard "{module}.{resource}.{action}" format.
/// Examples: "purchase.orders.create", "purchase.invoices.post", "inventory.movements.adjust".
/// Not tenant-scoped — universal reference catalog.
/// </summary>
public class Permission : Entity<Guid>
{
    public string Code { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Module { get; private set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; private set; } = new List<RolePermission>();

    protected Permission() { }

    public Permission(Guid id, string code, string description, string module) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Permission code cannot be empty.", nameof(code));

        Code = code.Trim().ToLowerInvariant();
        Description = description.Trim();
        Module = module.Trim().ToLowerInvariant();
    }
}
