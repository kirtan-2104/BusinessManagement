using BusinessManagement.Modules.Services.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddProfessionalServices(this IServiceCollection services)
    {
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ITimesheetService, TimesheetService>();
        services.AddScoped<IServiceBillingService, ServiceBillingService>();
        return services;
    }
}
