using BusinessManagement.Reporting.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Reporting;

public static class DependencyInjection
{
    public static IServiceCollection AddReportingServices(this IServiceCollection services)
    {
        services.AddScoped<IOwnerDashboardService, OwnerDashboardService>();
        services.AddScoped<IStockReportService, StockReportService>();
        services.AddScoped<ISalesReportService, SalesReportService>();
        services.AddScoped<IPurchaseReportService, PurchaseReportService>();
        services.AddScoped<IAgingReportService, AgingReportService>();
        services.AddScoped<ITaxReportService, TaxReportService>();

        return services;
    }
}
