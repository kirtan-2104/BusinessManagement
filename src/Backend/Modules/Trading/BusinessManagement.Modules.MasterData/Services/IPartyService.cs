using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Services;

public interface IPartyService
{
    Task<Result<PagedResult<PartyDto>>> GetPagedAsync(
        PartyFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<PartyDetailDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<PartyDetailDto>> CreateAsync(
        CreatePartyRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PartyDetailDto>> UpdateAsync(
        Guid id,
        UpdatePartyRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PartyDetailDto>> UpdateCreditTermsAsync(
        Guid id,
        UpdateCreditTermsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ToggleStatusAsync(
        Guid id,
        bool activate,
        CancellationToken cancellationToken = default);
}
