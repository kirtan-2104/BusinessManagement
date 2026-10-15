using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class KotItem : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid KotId { get; private set; }
    public Guid MenuItemId { get; private set; }
    public string ItemName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public string? SpecialInstructions { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected KotItem() : base(Guid.NewGuid()) { }

    public KotItem(
        Guid id,
        Guid tenantId,
        Guid kotId,
        Guid menuItemId,
        string itemName,
        int quantity,
        string? specialInstructions = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        KotId = kotId;
        MenuItemId = menuItemId;
        ItemName = itemName;
        Quantity = quantity > 0 ? quantity : 1;
        SpecialInstructions = specialInstructions;
    }
}
