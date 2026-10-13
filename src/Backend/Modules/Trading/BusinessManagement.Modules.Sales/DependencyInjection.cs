using BusinessManagement.Modules.Sales.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Sales;

public static class DependencyInjection
{
    public static IServiceCollection AddSalesServices(this IServiceCollection services)
    {
        services.AddScoped<ISalesOrderService, SalesOrderService>();
        services.AddScoped<IDeliveryNoteService, DeliveryNoteService>();
        services.AddScoped<ISalesInvoiceService, SalesInvoiceService>();
        services.AddScoped<ISalesReturnService, SalesReturnService>();
        return services;
    }
}
