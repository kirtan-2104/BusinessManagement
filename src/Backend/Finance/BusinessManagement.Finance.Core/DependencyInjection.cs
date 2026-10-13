using BusinessManagement.Finance.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Finance.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceCore(this IServiceCollection services)
    {
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IPeriodService, PeriodService>();
        services.AddScoped<IJournalService, JournalService>();
        services.AddScoped<IGeneralLedgerService, GeneralLedgerService>();

        return services;
    }
}
