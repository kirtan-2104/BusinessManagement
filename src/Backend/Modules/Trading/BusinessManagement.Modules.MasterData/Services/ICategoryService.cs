using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Services;

public interface ICategoryService
{
    Task<Result<List<CategoryTreeDto>>> GetTreeAsync(CancellationToken cancellationToken = default);

    Task<Result<PagedResult<CategoryDto>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<CategoryDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<CategoryDto>> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<CategoryDto>> UpdateAsync(
        Guid id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ToggleStatusAsync(
        Guid id,
        bool activate,
        CancellationToken cancellationToken = default);
}
