using BusinessManagement.Platform.Subscriptions.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Subscriptions;

public static class SubscriptionPlatformExtensions
{
    public static IServiceCollection AddSubscriptionPlatform(this IServiceCollection services)
    {
        services.AddScoped<IBillingGateway, SimulatedBillingGateway>();
        services.AddScoped<IFeatureEntitlementService, FeatureEntitlementService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ITenantLifecycleService, TenantLifecycleService>();

        return services;
    }
}
