using BusinessManagement.Modules.MasterData.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.MasterData;

public static class DependencyInjection
{
    public static IServiceCollection AddMasterDataServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IUnitOfMeasureService, UnitOfMeasureService>();
        services.AddScoped<IPartyService, PartyService>();

        return services;
    }
}
