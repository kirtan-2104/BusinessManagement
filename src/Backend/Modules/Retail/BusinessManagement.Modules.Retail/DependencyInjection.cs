using BusinessManagement.Modules.Retail.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Retail;

public static class DependencyInjection
{
    public static IServiceCollection AddRetailServices(this IServiceCollection services)
    {
        services.AddScoped<IPosShiftService, PosShiftService>();
        services.AddScoped<IPosCatalogService, PosCatalogService>();
        services.AddScoped<IPosTransactionService, PosTransactionService>();
        return services;
    }
}
