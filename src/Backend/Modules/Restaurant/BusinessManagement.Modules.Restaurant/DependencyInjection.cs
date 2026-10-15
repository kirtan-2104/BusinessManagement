using BusinessManagement.Modules.Restaurant.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Restaurant;

public static class DependencyInjection
{
    public static IServiceCollection AddRestaurantModule(this IServiceCollection services)
    {
        services.AddScoped<ITableService, TableService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IRestaurantOrderService, RestaurantOrderService>();

        return services;
    }
}
