using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using BusinessManagement.Modules.Restaurant.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Restaurant.Services;

public class MenuService : IMenuService
{
    private readonly RestaurantDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public MenuService(RestaurantDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<MenuItemDto>> GetMenuItemsAsync(string? category = null, bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MenuItems
            .Include(m => m.Recipes)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(m => m.Category == category);
        }

        if (activeOnly)
        {
            query = query.Where(m => m.IsAvailable);
        }

        var items = await query.OrderBy(m => m.Category).ThenBy(m => m.Name).ToListAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<MenuItemDto> GetMenuItemByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.MenuItems
            .Include(m => m.Recipes)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Menu item with ID {id} was not found.");

        return MapToDto(item);
    }

    public async Task<MenuItemDto> CreateMenuItemAsync(CreateMenuItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = new MenuItem(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.ItemCode,
            request.Name,
            request.Category,
            request.SellingPrice,
            request.TaxRatePercent,
            request.PreparationStation,
            request.PreparationTimeMinutes,
            request.AllergenInfo,
            request.Description
        );

        if (request.Recipes != null && request.Recipes.Any())
        {
            foreach (var r in request.Recipes)
            {
                var recipe = item.AddOrUpdateRecipe(
                    r.InventoryProductId,
                    r.IngredientName,
                    r.QuantityRequired,
                    r.UnitOfMeasure,
                    r.EstimatedCostPerUnit
                );
                _dbContext.MenuItemRecipes.Add(recipe);
            }
        }

        _dbContext.MenuItems.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(item);
    }

    public async Task<MenuItemDto> UpdateMenuItemAsync(Guid id, UpdateMenuItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.MenuItems
            .Include(m => m.Recipes)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Menu item with ID {id} was not found.");

        item.UpdateDetails(
            request.Name,
            request.Category,
            request.SellingPrice,
            request.TaxRatePercent,
            request.PreparationStation,
            request.PreparationTimeMinutes,
            request.AllergenInfo,
            request.Description
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(item);
    }

    public async Task<MenuItemDto> AddOrUpdateRecipeAsync(Guid menuItemId, CreateMenuItemRecipeRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.MenuItems
            .Include(m => m.Recipes)
            .FirstOrDefaultAsync(m => m.Id == menuItemId, cancellationToken)
            ?? throw new NotFoundException($"Menu item with ID {menuItemId} was not found.");

        var existing = item.Recipes.FirstOrDefault(r => r.InventoryProductId == request.InventoryProductId);
        var recipe = item.AddOrUpdateRecipe(
            request.InventoryProductId,
            request.IngredientName,
            request.QuantityRequired,
            request.UnitOfMeasure,
            request.EstimatedCostPerUnit
        );

        if (existing == null)
        {
            _dbContext.MenuItemRecipes.Add(recipe);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(item);
    }

    public async Task<MenuItemDto> RemoveRecipeAsync(Guid menuItemId, Guid recipeId, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.MenuItems
            .Include(m => m.Recipes)
            .FirstOrDefaultAsync(m => m.Id == menuItemId, cancellationToken)
            ?? throw new NotFoundException($"Menu item with ID {menuItemId} was not found.");

        item.RemoveRecipe(recipeId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(item);
    }

    public async Task<MenuItemDto> ToggleAvailabilityAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.MenuItems
            .Include(m => m.Recipes)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Menu item with ID {id} was not found.");

        item.SetAvailability(!item.IsAvailable);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(item);
    }

    private static MenuItemDto MapToDto(MenuItem item)
    {
        return new MenuItemDto(
            item.Id,
            item.ItemCode,
            item.Name,
            item.Description,
            item.Category,
            item.SellingPrice,
            item.TaxRatePercent,
            item.PreparationStation,
            item.PreparationTimeMinutes,
            item.AllergenInfo,
            item.IsAvailable,
            item.CalculatedFoodCost,
            item.FoodCostPercentage,
            item.Recipes.Select(r => new MenuItemRecipeDto(
                r.Id,
                r.MenuItemId,
                r.InventoryProductId,
                r.IngredientName,
                r.QuantityRequired,
                r.UnitOfMeasure,
                r.EstimatedCostPerUnit
            )).ToList()
        );
    }
}
