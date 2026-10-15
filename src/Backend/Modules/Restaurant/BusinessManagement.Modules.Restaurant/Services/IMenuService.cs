using BusinessManagement.Modules.Restaurant.DTOs;

namespace BusinessManagement.Modules.Restaurant.Services;

public interface IMenuService
{
    Task<List<MenuItemDto>> GetMenuItemsAsync(string? category = null, bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<MenuItemDto> GetMenuItemByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MenuItemDto> CreateMenuItemAsync(CreateMenuItemRequest request, CancellationToken cancellationToken = default);
    Task<MenuItemDto> UpdateMenuItemAsync(Guid id, UpdateMenuItemRequest request, CancellationToken cancellationToken = default);
    Task<MenuItemDto> AddOrUpdateRecipeAsync(Guid menuItemId, CreateMenuItemRecipeRequest request, CancellationToken cancellationToken = default);
    Task<MenuItemDto> RemoveRecipeAsync(Guid menuItemId, Guid recipeId, CancellationToken cancellationToken = default);
    Task<MenuItemDto> ToggleAvailabilityAsync(Guid id, CancellationToken cancellationToken = default);
}
