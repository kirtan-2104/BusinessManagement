using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class MenuItemRecipe : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid MenuItemId { get; private set; }
    public Guid InventoryProductId { get; private set; }
    public string IngredientName { get; private set; } = string.Empty;
    public decimal QuantityRequired { get; private set; }
    public string UnitOfMeasure { get; private set; } = string.Empty;
    public decimal EstimatedCostPerUnit { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected MenuItemRecipe() : base(Guid.NewGuid()) { }

    public MenuItemRecipe(
        Guid id,
        Guid tenantId,
        Guid menuItemId,
        Guid inventoryProductId,
        string ingredientName,
        decimal quantityRequired,
        string unitOfMeasure,
        decimal estimatedCostPerUnit) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        MenuItemId = menuItemId;
        InventoryProductId = inventoryProductId;
        IngredientName = ingredientName;
        QuantityRequired = quantityRequired;
        UnitOfMeasure = unitOfMeasure;
        EstimatedCostPerUnit = estimatedCostPerUnit;
    }

    public void UpdateRecipe(decimal quantityRequired, string unitOfMeasure, decimal estimatedCostPerUnit)
    {
        QuantityRequired = quantityRequired;
        UnitOfMeasure = unitOfMeasure;
        EstimatedCostPerUnit = estimatedCostPerUnit;
    }
}
