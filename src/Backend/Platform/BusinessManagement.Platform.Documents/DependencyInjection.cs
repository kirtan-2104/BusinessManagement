using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.Platform.Documents.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Documents;

public static class DependencyInjection
{
    public static IServiceCollection AddDocumentsPlatform(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<DocumentsDbContext>((sp, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\mssqllocaldb;Database=BusinessManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true";
            options.UseSqlServer(connectionString);
        });

        services.AddSingleton<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IDocumentAttachmentService, DocumentAttachmentService>();
        services.AddSingleton<IPdfGenerationService, PdfGenerationService>();

        return services;
    }
}
