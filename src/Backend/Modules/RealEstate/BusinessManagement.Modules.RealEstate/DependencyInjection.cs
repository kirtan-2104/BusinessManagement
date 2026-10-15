using BusinessManagement.Modules.RealEstate.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.RealEstate;

public static class DependencyInjection
{
    public static IServiceCollection AddRealEstateModule(this IServiceCollection services)
    {
        services.AddScoped<IPropertyService, PropertyService>();
        services.AddScoped<ILeaseService, LeaseService>();
        services.AddScoped<IMaintenanceAndUtilityService, MaintenanceAndUtilityService>();

        return services;
    }
}
