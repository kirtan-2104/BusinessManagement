using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.Services;

public interface IHsnSacService
{
    Task<IReadOnlyList<HsnSacCodeDto>> GetCodesAsync(
        string? search = null,
        HsnSacType? type = null,
        string? chapter = null,
        bool activeOnly = false,
        CancellationToken ct = default);

    Task<HsnSacCodeDto?> GetCodeByCodeAsync(string code, CancellationToken ct = default);
    Task<HsnSacCodeDto> CreateCodeAsync(CreateHsnSacRequest request, CancellationToken ct = default);
    Task<HsnSacCodeDto> UpdateCodeAsync(Guid id, UpdateHsnSacRequest request, CancellationToken ct = default);
    Task<int> SeedPlasticsHsnCatalogAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TaxExemptionReasonDto>> GetExemptionReasonsAsync(CancellationToken ct = default);
}
