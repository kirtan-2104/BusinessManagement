using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Entities;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Customization.Services;

public interface ILabelService
{
    Task<Result<List<LabelOverrideDto>>> GetLabelsAsync(string? category = null, CancellationToken cancellationToken = default);
    Task<Result<LabelDictionaryDto>> GetLabelDictionaryAsync(CancellationToken cancellationToken = default);
    Task<Result<LabelOverrideDto>> SetLabelOverrideAsync(SetLabelOverrideRequest request, CancellationToken cancellationToken = default);
    Task<Result<bool>> ResetLabelOverrideAsync(string key, CancellationToken cancellationToken = default);
}

public class LabelService : ILabelService
{
    private readonly CustomizationDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public LabelService(CustomizationDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<LabelOverrideDto>>> GetLabelsAsync(string? category = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.LabelOverrides.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(l => l.Category == category.Trim());
        }

        var list = await query
            .OrderBy(l => l.Key)
            .Select(l => new LabelOverrideDto(
                l.Id,
                l.Category,
                l.Key,
                l.DefaultValue,
                l.CustomValue))
            .ToListAsync(cancellationToken);

        return Result<List<LabelOverrideDto>>.Success(list);
    }

    public async Task<Result<LabelDictionaryDto>> GetLabelDictionaryAsync(CancellationToken cancellationToken = default)
    {
        var dict = await _dbContext.LabelOverrides
            .ToDictionaryAsync(l => l.Key, l => l.CustomValue, cancellationToken);

        return Result<LabelDictionaryDto>.Success(new LabelDictionaryDto(dict));
    }

    public async Task<Result<LabelOverrideDto>> SetLabelOverrideAsync(SetLabelOverrideRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var normalizedKey = request.Key.Trim().ToLowerInvariant();

        var existing = await _dbContext.LabelOverrides
            .FirstOrDefaultAsync(l => l.Key == normalizedKey, cancellationToken);

        if (existing != null)
        {
            existing.Update(request.CustomValue);
        }
        else
        {
            existing = new LabelOverride(
                Guid.NewGuid(),
                tenantId,
                request.Category,
                normalizedKey,
                request.DefaultValue,
                request.CustomValue);

            await _dbContext.LabelOverrides.AddAsync(existing, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new LabelOverrideDto(
            existing.Id,
            existing.Category,
            existing.Key,
            existing.DefaultValue,
            existing.CustomValue);

        return Result<LabelOverrideDto>.Success(dto);
    }

    public async Task<Result<bool>> ResetLabelOverrideAsync(string key, CancellationToken cancellationToken = default)
    {
        var normalizedKey = key.Trim().ToLowerInvariant();
        var existing = await _dbContext.LabelOverrides
            .FirstOrDefaultAsync(l => l.Key == normalizedKey, cancellationToken);

        if (existing == null)
        {
            return Result<bool>.Failure(Error.NotFound("LabelOverride", normalizedKey));
        }

        _dbContext.LabelOverrides.Remove(existing);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
