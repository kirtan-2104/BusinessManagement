using BusinessManagement.Modules.Logistics.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Logistics;

public static class DependencyInjection
{
    public static IServiceCollection AddLogisticsModule(this IServiceCollection services)
    {
        services.AddScoped<IVehicleAndDriverService, VehicleAndDriverService>();
        services.AddScoped<ITripAndConsignmentService, TripAndConsignmentService>();
        services.AddScoped<IFreightAndExpenseService, FreightAndExpenseService>();

        return services;
    }
}
