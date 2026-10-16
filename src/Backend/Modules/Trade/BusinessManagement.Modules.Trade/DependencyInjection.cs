using BusinessManagement.Modules.Trade.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Trade;

public static class DependencyInjection
{
    public static IServiceCollection AddTradeModule(this IServiceCollection services)
    {
        services.AddScoped<ILetterOfCreditService, LetterOfCreditService>();
        services.AddScoped<ICustomsClearanceService, CustomsClearanceService>();
        services.AddScoped<IShippingAndContainerService, ShippingAndContainerService>();
        services.AddScoped<IForexHedgingService, ForexHedgingService>();

        return services;
    }
}
