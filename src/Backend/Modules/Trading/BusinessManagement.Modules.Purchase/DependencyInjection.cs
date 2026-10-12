using BusinessManagement.Modules.Purchase.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Purchase;

public static class DependencyInjection
{
    public static IServiceCollection AddPurchaseServices(this IServiceCollection services)
    {
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<IGoodsReceiptService, GoodsReceiptService>();
        services.AddScoped<IPurchaseBillService, PurchaseBillService>();
        return services;
    }
}
