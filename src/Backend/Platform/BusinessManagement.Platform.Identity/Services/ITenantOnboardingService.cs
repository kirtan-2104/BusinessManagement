using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Identity.Services;

public interface ITenantOnboardingService
{
    Task<Result<RegisterTenantResponse>> RegisterTenantAsync(
        RegisterTenantRequest request,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}
