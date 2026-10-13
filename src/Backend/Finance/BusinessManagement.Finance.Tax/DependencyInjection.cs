using BusinessManagement.Finance.Tax.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Finance.Tax;

public static class DependencyInjection
{
    public static IServiceCollection AddTaxServices(this IServiceCollection services)
    {
        services.AddSingleton<ITaxCalculator, GstTaxCalculator>();
        services.AddScoped<ITenantTaxConfigurationService, TenantTaxConfigurationService>();
        services.AddScoped<ITaxRateService, TaxRateService>();
        services.AddScoped<IHsnSacService, HsnSacService>();
        services.AddScoped<ITaxEngine, TaxEngine>();

        return services;
    }
}
