using BusinessManagement.Modules.Restaurant.Entities;

namespace BusinessManagement.Modules.Restaurant.DTOs;

public record CreateMenuItemRecipeRequest(
    Guid InventoryProductId,
    string IngredientName,
    decimal QuantityRequired,
    string UnitOfMeasure,
    decimal EstimatedCostPerUnit
);

public record CreateMenuItemRequest(
    string ItemCode,
    string Name,
    string Category,
    decimal SellingPrice,
    decimal TaxRatePercent = 0,
    PreparationStation PreparationStation = PreparationStation.HotKitchen,
    int PreparationTimeMinutes = 15,
    string? AllergenInfo = null,
    string? Description = null,
    List<CreateMenuItemRecipeRequest>? Recipes = null
);

public record UpdateMenuItemRequest(
    string Name,
    string Category,
    decimal SellingPrice,
    decimal TaxRatePercent,
    PreparationStation PreparationStation,
    int PreparationTimeMinutes,
    string? AllergenInfo,
    string? Description
);

public record MenuItemRecipeDto(
    Guid Id,
    Guid MenuItemId,
    Guid InventoryProductId,
    string IngredientName,
    decimal QuantityRequired,
    string UnitOfMeasure,
    decimal EstimatedCostPerUnit
);

public record MenuItemDto(
    Guid Id,
    string ItemCode,
    string Name,
    string? Description,
    string Category,
    decimal SellingPrice,
    decimal TaxRatePercent,
    PreparationStation PreparationStation,
    int PreparationTimeMinutes,
    string? AllergenInfo,
    bool IsAvailable,
    decimal CalculatedFoodCost,
    decimal FoodCostPercentage,
    List<MenuItemRecipeDto> Recipes
);
