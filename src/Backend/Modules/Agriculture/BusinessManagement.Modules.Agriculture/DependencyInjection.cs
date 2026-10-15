using BusinessManagement.Modules.Agriculture.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Agriculture;

public static class DependencyInjection
{
    public static IServiceCollection AddAgricultureModule(this IServiceCollection services)
    {
        services.AddScoped<ICommodityAndSeasonService, CommodityAndSeasonService>();
        services.AddScoped<IHarvestAndProcurementService, HarvestAndProcurementService>();
        services.AddScoped<IStorageAndColdChainService, StorageAndColdChainService>();

        return services;
    }
}
