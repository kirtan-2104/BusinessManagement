using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Notifications.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Notifications;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsPlatform(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<NotificationsDbContext>((sp, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\mssqllocaldb;Database=BusinessManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true";
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<INotificationService, NotificationService>();
        services.AddSingleton<IEmailNotificationService, MockEmailNotificationService>();

        return services;
    }
}
