using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.MasterData.Services;

public class CategoryService : ICategoryService
{
    private readonly MasterDataDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CategoryService(MasterDataDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<CategoryTreeDto>>> GetTreeAsync(CancellationToken cancellationToken = default)
    {
        var allCategories = await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var lookup = allCategories.ToLookup(c => c.ParentId);

        List<CategoryTreeDto> BuildBranch(Guid? parentId)
        {
            return lookup[parentId]
                .Select(c => new CategoryTreeDto(
                    c.Id,
                    c.Code,
                    c.Name,
                    c.ParentId,
                    c.IsActive,
                    BuildBranch(c.Id)))
                .ToList();
        }

        var tree = BuildBranch(null);
        return Result<List<CategoryTreeDto>>.Success(tree);
    }

    public async Task<Result<PagedResult<CategoryDto>>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .Include(c => c.SubCategories)
            .Include(c => c.Products);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CategoryDto(
                c.Id,
                c.Code,
                c.Name,
                c.ParentId,
                c.Parent != null ? c.Parent.Name : null,
                c.IsActive,
                c.SubCategories.Count,
                c.Products.Count))
            .ToListAsync(cancellationToken);

        return Result<PagedResult<CategoryDto>>.Success(new PagedResult<CategoryDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<CategoryDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .Include(c => c.SubCategories)
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category == null)
            return Result<CategoryDto>.Failure(Error.NotFound("Category", $"Category with ID '{id}' was not found."));

        return Result<CategoryDto>.Success(new CategoryDto(
            category.Id,
            category.Code,
            category.Name,
            category.ParentId,
            category.Parent != null ? category.Parent.Name : null,
            category.IsActive,
            category.SubCategories.Count,
            category.Products.Count));
    }

    public async Task<Result<CategoryDto>> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Result<CategoryDto>.Failure(Error.Validation("Code", "Category code is required."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<CategoryDto>.Failure(Error.Validation("Name", "Category name is required."));

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Categories
            .AnyAsync(c => c.Code == normalizedCode, cancellationToken);

        if (codeExists)
            return Result<CategoryDto>.Failure(Error.Conflict("CategoryCodeExists", $"Category with code '{normalizedCode}' already exists."));

        if (request.ParentId.HasValue)
        {
            var parentExists = await _dbContext.Categories
                .AnyAsync(c => c.Id == request.ParentId.Value, cancellationToken);
            if (!parentExists)
                return Result<CategoryDto>.Failure(Error.NotFound("ParentCategory", $"Parent category with ID '{request.ParentId.Value}' does not exist."));
        }

        var category = new ProductCategory(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            normalizedCode,
            request.Name.Trim(),
            request.ParentId);

        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(category.Id, cancellationToken);
    }

    public async Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category == null)
            return Result<CategoryDto>.Failure(Error.NotFound("Category", $"Category with ID '{id}' was not found."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<CategoryDto>.Failure(Error.Validation("Name", "Category name is required."));

        if (request.ParentId == id)
            return Result<CategoryDto>.Failure(Error.Validation("ParentId", "A category cannot be its own parent."));

        if (request.ParentId.HasValue)
        {
            // Verify parent exists
            var parentExists = await _dbContext.Categories
                .AnyAsync(c => c.Id == request.ParentId.Value, cancellationToken);
            if (!parentExists)
                return Result<CategoryDto>.Failure(Error.NotFound("ParentCategory", $"Parent category with ID '{request.ParentId.Value}' does not exist."));

            // Check for cycle: traverse upward from new parent to ensure it doesn't lead back to current category
            var currentAncestorId = request.ParentId;
            while (currentAncestorId.HasValue)
            {
                if (currentAncestorId.Value == id)
                    return Result<CategoryDto>.Failure(Error.Validation("CyclicHierarchy", "Setting this parent would create a circular category hierarchy."));

                var ancestor = await _dbContext.Categories
                    .AsNoTracking()
                    .Where(c => c.Id == currentAncestorId.Value)
                    .Select(c => new { c.ParentId })
                    .FirstOrDefaultAsync(cancellationToken);

                currentAncestorId = ancestor?.ParentId;
            }
        }

        category.Update(request.Name, request.ParentId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(category.Id, cancellationToken);
    }

    public async Task<Result> ToggleStatusAsync(Guid id, bool activate, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category == null)
            return Result.Failure(Error.NotFound("Category", $"Category with ID '{id}' was not found."));

        if (activate) category.Activate();
        else category.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
