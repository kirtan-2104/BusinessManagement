using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class MenuItem : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<MenuItemRecipe> _recipes = new();

    public Guid TenantId { get; set; }
    public string ItemCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public decimal SellingPrice { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public PreparationStation PreparationStation { get; private set; } = PreparationStation.HotKitchen;
    public int PreparationTimeMinutes { get; private set; }
    public string? AllergenInfo { get; private set; }
    public bool IsAvailable { get; private set; } = true;
    public decimal CalculatedFoodCost { get; private set; }
    public decimal FoodCostPercentage { get; private set; }

    public IReadOnlyCollection<MenuItemRecipe> Recipes => _recipes.AsReadOnly();

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected MenuItem() : base(Guid.NewGuid()) { }

    public MenuItem(
        Guid id,
        Guid tenantId,
        string itemCode,
        string name,
        string category,
        decimal sellingPrice,
        decimal taxRatePercent = 0,
        PreparationStation preparationStation = PreparationStation.HotKitchen,
        int preparationTimeMinutes = 15,
        string? allergenInfo = null,
        string? description = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ItemCode = itemCode;
        Name = name;
        Category = category;
        SellingPrice = sellingPrice;
        TaxRatePercent = taxRatePercent;
        PreparationStation = preparationStation;
        PreparationTimeMinutes = preparationTimeMinutes;
        AllergenInfo = allergenInfo;
        Description = description;
        IsAvailable = true;
    }

    public MenuItemRecipe AddOrUpdateRecipe(
        Guid inventoryProductId,
        string ingredientName,
        decimal quantityRequired,
        string unitOfMeasure,
        decimal estimatedCostPerUnit,
        Guid? existingRecipeId = null)
    {
        var recipe = _recipes.FirstOrDefault(r => r.InventoryProductId == inventoryProductId);
        if (recipe != null)
        {
            recipe.UpdateRecipe(quantityRequired, unitOfMeasure, estimatedCostPerUnit);
        }
        else
        {
            recipe = new MenuItemRecipe(
                existingRecipeId ?? Guid.NewGuid(),
                TenantId,
                Id,
                inventoryProductId,
                ingredientName,
                quantityRequired,
                unitOfMeasure,
                estimatedCostPerUnit
            );
            _recipes.Add(recipe);
        }

        RecalculateFoodCost();
        return recipe;
    }

    public void RemoveRecipe(Guid recipeId)
    {
        var recipe = _recipes.FirstOrDefault(r => r.Id == recipeId);
        if (recipe != null)
        {
            _recipes.Remove(recipe);
            RecalculateFoodCost();
        }
    }

    public void RecalculateFoodCost()
    {
        CalculatedFoodCost = _recipes.Sum(r => r.QuantityRequired * r.EstimatedCostPerUnit);
        FoodCostPercentage = SellingPrice > 0
            ? Math.Round((CalculatedFoodCost / SellingPrice) * 100m, 2)
            : 0;
    }

    public void UpdateDetails(
        string name,
        string category,
        decimal sellingPrice,
        decimal taxRatePercent,
        PreparationStation preparationStation,
        int preparationTimeMinutes,
        string? allergenInfo,
        string? description)
    {
        Name = name;
        Category = category;
        SellingPrice = sellingPrice;
        TaxRatePercent = taxRatePercent;
        PreparationStation = preparationStation;
        PreparationTimeMinutes = preparationTimeMinutes;
        AllergenInfo = allergenInfo;
        Description = description;

        RecalculateFoodCost();
    }

    public void SetAvailability(bool isAvailable)
    {
        IsAvailable = isAvailable;
    }
}
