using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.Platform.Audit.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Audit;

public static class DependencyInjection
{
    public static IServiceCollection AddAuditPlatform(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AuditDbContext>((sp, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\mssqllocaldb;Database=BusinessManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true";
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<IAuditService, AuditService>();

        return services;
    }
}
