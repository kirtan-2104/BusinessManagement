using Microsoft.Extensions.Logging;
using BusinessManagement.Mobile.Services;
using BusinessManagement.Mobile.ViewModels;
using BusinessManagement.Mobile.Views;

namespace BusinessManagement.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // HTTP Client & Auth Handler
        builder.Services.AddTransient<ApiAuthenticationHandler>();
        builder.Services.AddHttpClient("ApiClient")
            .AddHttpMessageHandler<ApiAuthenticationHandler>();
        builder.Services.AddTransient(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("ApiClient"));

        // Domain & Mobile Services
        builder.Services.AddSingleton<IAuthService, AuthService>();
        builder.Services.AddTransient<IStockService, StockService>();
        builder.Services.AddTransient<ISalesService, SalesService>();
        builder.Services.AddTransient<IPaymentService, PaymentService>();
        builder.Services.AddTransient<IExpenseService, ExpenseService>();
        builder.Services.AddTransient<IDashboardService, DashboardService>();

        // ViewModels
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<StockLookupViewModel>();
        builder.Services.AddTransient<QuickSaleViewModel>();
        builder.Services.AddTransient<CustomerReceiptViewModel>();
        builder.Services.AddTransient<ExpenseEntryViewModel>();

        // Views
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<StockLookupPage>();
        builder.Services.AddTransient<QuickSalePage>();
        builder.Services.AddTransient<CustomerReceiptPage>();
        builder.Services.AddTransient<ExpenseEntryPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
