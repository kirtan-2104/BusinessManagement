using BusinessManagement.Finance.Tax.DTOs;

namespace BusinessManagement.Finance.Tax.Services;

public interface ITenantTaxConfigurationService
{
    Task<TenantTaxConfigurationDto> GetConfigurationAsync(CancellationToken ct = default);
    Task<TenantTaxConfigurationDto> UpdateConfigurationAsync(UpdateTaxConfigurationRequest request, CancellationToken ct = default);
    Task<bool> ValidateGstinAsync(string gstin, CancellationToken ct = default);
}
