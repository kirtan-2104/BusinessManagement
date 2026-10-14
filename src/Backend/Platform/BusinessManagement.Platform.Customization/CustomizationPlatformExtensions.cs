using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.Platform.Customization.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Customization;

public static class CustomizationPlatformExtensions
{
    public static IServiceCollection AddCustomizationPlatform(this IServiceCollection services)
    {
        services.AddScoped<ICustomFieldService, CustomFieldService>();
        services.AddScoped<ILabelService, LabelService>();
        services.AddScoped<IDocumentTemplateService, DocumentTemplateService>();
        services.AddScoped<IWorkflowEngineService, WorkflowEngineService>();

        return services;
    }
}
