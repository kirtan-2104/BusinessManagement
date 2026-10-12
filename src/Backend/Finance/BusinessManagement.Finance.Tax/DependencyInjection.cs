using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Finance.Tax;

public static class DependencyInjection
{
    public static IServiceCollection AddTaxServices(this IServiceCollection services)
    {
        services.AddSingleton<ITaxCalculator, GstTaxCalculator>();
        return services;
    }
}
