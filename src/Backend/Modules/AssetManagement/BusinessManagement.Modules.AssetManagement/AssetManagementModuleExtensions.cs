using BusinessManagement.Modules.AssetManagement.Persistence;
using BusinessManagement.Modules.AssetManagement.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.AssetManagement;

public static class AssetManagementModuleExtensions
{
    public static IServiceCollection AddAssetManagementModule(this IServiceCollection services)
    {
        services.AddScoped<IAssetRegistrationService, AssetRegistrationService>();
        services.AddScoped<IDepreciationService, DepreciationService>();
        services.AddScoped<IMaintenanceService, MaintenanceService>();
        services.AddScoped<IInsuranceService, InsuranceService>();
        services.AddScoped<IDisposalService, DisposalService>();
        return services;
    }
}
