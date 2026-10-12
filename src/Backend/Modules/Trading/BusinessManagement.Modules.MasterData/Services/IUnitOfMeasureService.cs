using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Services;

public interface IUnitOfMeasureService
{
    Task<Result<List<UnitOfMeasureDto>>> GetAllAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<Result<UnitOfMeasureDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<UnitOfMeasureDto>> CreateAsync(
        CreateUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<UnitOfMeasureDto>> UpdateAsync(
        Guid id,
        UpdateUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ToggleStatusAsync(
        Guid id,
        bool activate,
        CancellationToken cancellationToken = default);
}
