using BusinessManagement.Modules.Inventory.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Inventory;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryServices(this IServiceCollection services)
    {
        services.AddScoped<IStockMovementService, StockMovementService>();
        services.AddScoped<IInventoryOperationService, InventoryOperationService>();
        return services;
    }
}
