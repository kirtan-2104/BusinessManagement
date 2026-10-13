using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.Services;

public interface ITaxRateService
{
    Task<IReadOnlyList<TaxRateDto>> GetRatesAsync(TaxRegime? regime = null, bool activeOnly = false, CancellationToken ct = default);
    Task<TaxRateDto?> GetRateByIdAsync(Guid id, CancellationToken ct = default);
    Task<TaxRateDto?> GetEffectiveRateAsync(string code, DateTime transactionDate, CancellationToken ct = default);
    Task<TaxRateDto> CreateRateAsync(CreateTaxRateRequest request, CancellationToken ct = default);
    Task<TaxRateDto> UpdateRateAsync(Guid id, UpdateTaxRateRequest request, CancellationToken ct = default);
    Task<int> SeedStandardRatesAsync(CancellationToken ct = default);
}
