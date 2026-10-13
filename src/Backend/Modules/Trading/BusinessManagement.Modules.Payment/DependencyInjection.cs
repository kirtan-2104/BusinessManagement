using BusinessManagement.Modules.Payment.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Modules.Payment;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentServices(this IServiceCollection services)
    {
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ICustomerReceiptService, CustomerReceiptService>();
        return services;
    }
}
