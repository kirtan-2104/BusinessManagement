using BusinessManagement.Modules.Manufacturing.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Manufacturing;

public static class DependencyInjection
{
    public static IServiceCollection AddManufacturingServices(this IServiceCollection services)
    {
        services.AddScoped<IBomService, BomService>();
        services.AddScoped<IProductionOrderService, ProductionOrderService>();
        return services;
    }
}
