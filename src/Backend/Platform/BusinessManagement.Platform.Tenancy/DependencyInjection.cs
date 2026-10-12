using BusinessManagement.Platform.Tenancy.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Tenancy;

public static class DependencyInjection
{
    public static IServiceCollection AddTenancyPlatform(this IServiceCollection services)
    {
        services.AddScoped<ILocationService, LocationService>();
        return services;
    }
}
