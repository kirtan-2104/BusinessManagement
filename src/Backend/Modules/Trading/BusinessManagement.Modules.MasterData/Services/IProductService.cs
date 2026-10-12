using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Services;

public interface IProductService
{
    Task<Result<PagedResult<ProductDto>>> GetPagedAsync(
        ProductFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<ProductDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<ProductDto>> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ProductDto>> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ProductDto>> UpdatePricingAsync(
        Guid id,
        UpdatePricingRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ProductDto>> UpdateUnitConversionAsync(
        Guid id,
        UpdateUnitConversionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<UnitConversionCalculationResult>> CalculateConversionAsync(
        Guid id,
        decimal quantity,
        string fromUnitCode,
        CancellationToken cancellationToken = default);

    Task<Result> ToggleStatusAsync(
        Guid id,
        bool activate,
        CancellationToken cancellationToken = default);
}
