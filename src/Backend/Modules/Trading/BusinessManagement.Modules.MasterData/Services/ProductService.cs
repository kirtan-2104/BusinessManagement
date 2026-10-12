using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.MasterData.Services;

public class ProductService : IProductService
{
    private readonly MasterDataDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public ProductService(MasterDataDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<PagedResult<ProductDto>>> GetPagedAsync(
        ProductFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToUpperInvariant();
            query = query.Where(p => p.Code.Contains(search) || p.Name.ToUpper().Contains(search) || (p.HsnCode != null && p.HsnCode.Contains(search)));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.BaseUnit))
        {
            var unit = filter.BaseUnit.Trim().ToUpperInvariant();
            query = query.Where(p => p.BaseUnitCode == unit || p.SecondaryUnitCode == unit);
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == filter.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto(
                p.Id,
                p.Code,
                p.Name,
                p.Description,
                p.CategoryId,
                p.Category != null ? p.Category.Name : null,
                p.HsnCode,
                p.BaseUnitCode,
                p.SecondaryUnitCode,
                p.ConversionFactor,
                p.PurchasePrice,
                p.PurchaseCurrency,
                p.SellingPrice,
                p.SellingCurrency,
                p.GstRatePercent,
                p.AllowNegativeStock,
                p.IsActive,
                p.AttributesJson,
                p.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<PagedResult<ProductDto>>.Success(new PagedResult<ProductDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<ProductDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
            return Result<ProductDto>.Failure(Error.NotFound("Product", $"Product with ID '{id}' was not found."));

        return Result<ProductDto>.Success(new ProductDto(
            product.Id,
            product.Code,
            product.Name,
            product.Description,
            product.CategoryId,
            product.Category != null ? product.Category.Name : null,
            product.HsnCode,
            product.BaseUnitCode,
            product.SecondaryUnitCode,
            product.ConversionFactor,
            product.PurchasePrice,
            product.PurchaseCurrency,
            product.SellingPrice,
            product.SellingCurrency,
            product.GstRatePercent,
            product.AllowNegativeStock,
            product.IsActive,
            product.AttributesJson,
            product.CreatedAt));
    }

    public async Task<Result<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Result<ProductDto>.Failure(Error.Validation("Code", "Product code is required."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<ProductDto>.Failure(Error.Validation("Name", "Product name is required."));

        if (string.IsNullOrWhiteSpace(request.BaseUnitCode))
            return Result<ProductDto>.Failure(Error.Validation("BaseUnitCode", "Base unit code is required."));

        if (request.PurchasePrice < 0)
            return Result<ProductDto>.Failure(Error.Validation("PurchasePrice", "Purchase price cannot be negative."));

        if (request.SellingPrice < 0)
            return Result<ProductDto>.Failure(Error.Validation("SellingPrice", "Selling price cannot be negative."));

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Products
            .AnyAsync(p => p.Code == normalizedCode, cancellationToken);

        if (codeExists)
            return Result<ProductDto>.Failure(Error.Conflict("ProductCodeExists", $"Product with code '{normalizedCode}' already exists."));

        if (request.CategoryId.HasValue)
        {
            var categoryExists = await _dbContext.Categories
                .AnyAsync(c => c.Id == request.CategoryId.Value, cancellationToken);
            if (!categoryExists)
                return Result<ProductDto>.Failure(Error.NotFound("Category", $"Category with ID '{request.CategoryId.Value}' does not exist."));
        }

        if (!string.IsNullOrWhiteSpace(request.SecondaryUnitCode))
        {
            if (!request.ConversionFactor.HasValue || request.ConversionFactor.Value <= 0)
                return Result<ProductDto>.Failure(Error.Validation("ConversionFactor", "Conversion factor must be greater than zero when secondary unit is defined."));
        }

        var product = new Product(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            normalizedCode,
            request.Name.Trim(),
            request.BaseUnitCode.Trim().ToUpperInvariant(),
            request.PurchasePrice,
            request.SellingPrice,
            string.IsNullOrWhiteSpace(request.CurrencyCode) ? "INR" : request.CurrencyCode.Trim().ToUpperInvariant(),
            request.CategoryId,
            request.HsnCode?.Trim(),
            request.GstRatePercent,
            request.AllowNegativeStock);

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            product.UpdateDetails(
                request.Name.Trim(),
                request.Description.Trim(),
                request.CategoryId,
                request.HsnCode?.Trim(),
                request.GstRatePercent,
                request.AllowNegativeStock);
        }

        if (!string.IsNullOrWhiteSpace(request.SecondaryUnitCode))
        {
            product.SetSecondaryUnit(request.SecondaryUnitCode, request.ConversionFactor);
        }

        if (!string.IsNullOrWhiteSpace(request.AttributesJson))
        {
            product.SetAttributes(request.AttributesJson);
        }

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<Result<ProductDto>> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null)
            return Result<ProductDto>.Failure(Error.NotFound("Product", $"Product with ID '{id}' was not found."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<ProductDto>.Failure(Error.Validation("Name", "Product name is required."));

        if (request.CategoryId.HasValue)
        {
            var categoryExists = await _dbContext.Categories
                .AnyAsync(c => c.Id == request.CategoryId.Value, cancellationToken);
            if (!categoryExists)
                return Result<ProductDto>.Failure(Error.NotFound("Category", $"Category with ID '{request.CategoryId.Value}' does not exist."));
        }

        if (!string.IsNullOrWhiteSpace(request.SecondaryUnitCode))
        {
            if (!request.ConversionFactor.HasValue || request.ConversionFactor.Value <= 0)
                return Result<ProductDto>.Failure(Error.Validation("ConversionFactor", "Conversion factor must be greater than zero when secondary unit is defined."));
        }

        product.UpdateDetails(
            request.Name,
            request.Description,
            request.CategoryId,
            request.HsnCode,
            request.GstRatePercent,
            request.AllowNegativeStock);

        product.SetSecondaryUnit(request.SecondaryUnitCode, request.ConversionFactor);

        if (request.AttributesJson != null)
        {
            product.SetAttributes(request.AttributesJson);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<Result<ProductDto>> UpdatePricingAsync(Guid id, UpdatePricingRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null)
            return Result<ProductDto>.Failure(Error.NotFound("Product", $"Product with ID '{id}' was not found."));

        if (request.PurchasePrice < 0)
            return Result<ProductDto>.Failure(Error.Validation("PurchasePrice", "Purchase price cannot be negative."));

        if (request.SellingPrice < 0)
            return Result<ProductDto>.Failure(Error.Validation("SellingPrice", "Selling price cannot be negative."));

        product.UpdatePrices(request.PurchasePrice, request.SellingPrice, request.CurrencyCode);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<Result<ProductDto>> UpdateUnitConversionAsync(Guid id, UpdateUnitConversionRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null)
            return Result<ProductDto>.Failure(Error.NotFound("Product", $"Product with ID '{id}' was not found."));

        if (!string.IsNullOrWhiteSpace(request.SecondaryUnitCode))
        {
            if (!request.ConversionFactor.HasValue || request.ConversionFactor.Value <= 0)
                return Result<ProductDto>.Failure(Error.Validation("ConversionFactor", "Conversion factor must be greater than zero when secondary unit is defined."));
        }

        product.SetSecondaryUnit(request.SecondaryUnitCode, request.ConversionFactor);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<Result<UnitConversionCalculationResult>> CalculateConversionAsync(
        Guid id,
        decimal quantity,
        string fromUnitCode,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null)
            return Result<UnitConversionCalculationResult>.Failure(Error.NotFound("Product", $"Product with ID '{id}' was not found."));

        var normalizedUnit = fromUnitCode.Trim().ToUpperInvariant();

        if (normalizedUnit == product.BaseUnitCode)
        {
            var secondaryQty = product.ConvertToSecondaryUnit(quantity);
            return Result<UnitConversionCalculationResult>.Success(new UnitConversionCalculationResult(
                quantity,
                product.BaseUnitCode,
                secondaryQty,
                product.SecondaryUnitCode));
        }

        if (product.SecondaryUnitCode != null && normalizedUnit == product.SecondaryUnitCode)
        {
            var baseQty = product.ConvertToBaseUnit(quantity) ?? quantity;
            return Result<UnitConversionCalculationResult>.Success(new UnitConversionCalculationResult(
                baseQty,
                product.BaseUnitCode,
                quantity,
                product.SecondaryUnitCode));
        }

        return Result<UnitConversionCalculationResult>.Failure(Error.Validation(
            "UnitMismatch",
            $"Unit '{fromUnitCode}' is neither the base unit ({product.BaseUnitCode}) nor the secondary unit ({product.SecondaryUnitCode ?? "none"}) for this product."));
    }

    public async Task<Result> ToggleStatusAsync(Guid id, bool activate, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null)
            return Result.Failure(Error.NotFound("Product", $"Product with ID '{id}' was not found."));

        if (activate) product.Activate();
        else product.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
