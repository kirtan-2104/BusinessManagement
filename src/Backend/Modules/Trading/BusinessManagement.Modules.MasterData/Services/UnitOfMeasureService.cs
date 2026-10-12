using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.MasterData.Services;

public class UnitOfMeasureService : IUnitOfMeasureService
{
    private readonly MasterDataDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public UnitOfMeasureService(MasterDataDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<UnitOfMeasureDto>>> GetAllAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.UnitsOfMeasure.AsNoTracking().AsQueryable();

        if (activeOnly.HasValue)
        {
            query = query.Where(u => u.IsActive == activeOnly.Value);
        }

        var list = await query
            .OrderBy(u => u.Code)
            .Select(u => new UnitOfMeasureDto(
                u.Id,
                u.Code,
                u.Name,
                u.Symbol,
                u.IsBaseUnit,
                u.IsActive))
            .ToListAsync(cancellationToken);

        return Result<List<UnitOfMeasureDto>>.Success(list);
    }

    public async Task<Result<UnitOfMeasureDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var unit = await _dbContext.UnitsOfMeasure
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (unit == null)
            return Result<UnitOfMeasureDto>.Failure(Error.NotFound("UnitOfMeasure", $"Unit of measure with ID '{id}' was not found."));

        return Result<UnitOfMeasureDto>.Success(new UnitOfMeasureDto(
            unit.Id,
            unit.Code,
            unit.Name,
            unit.Symbol,
            unit.IsBaseUnit,
            unit.IsActive));
    }

    public async Task<Result<UnitOfMeasureDto>> CreateAsync(CreateUnitRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Result<UnitOfMeasureDto>.Failure(Error.Validation("Code", "Unit code is required."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<UnitOfMeasureDto>.Failure(Error.Validation("Name", "Unit name is required."));

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.UnitsOfMeasure
            .AnyAsync(u => u.Code == normalizedCode, cancellationToken);

        if (codeExists)
            return Result<UnitOfMeasureDto>.Failure(Error.Conflict("UnitCodeExists", $"Unit of measure with code '{normalizedCode}' already exists."));

        var unit = new UnitOfMeasure(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            normalizedCode,
            request.Name.Trim(),
            string.IsNullOrWhiteSpace(request.Symbol) ? normalizedCode : request.Symbol.Trim(),
            request.IsBaseUnit);

        _dbContext.UnitsOfMeasure.Add(unit);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(unit.Id, cancellationToken);
    }

    public async Task<Result<UnitOfMeasureDto>> UpdateAsync(Guid id, UpdateUnitRequest request, CancellationToken cancellationToken = default)
    {
        var unit = await _dbContext.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (unit == null)
            return Result<UnitOfMeasureDto>.Failure(Error.NotFound("UnitOfMeasure", $"Unit of measure with ID '{id}' was not found."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<UnitOfMeasureDto>.Failure(Error.Validation("Name", "Unit name is required."));

        unit.Update(request.Name, request.Symbol, request.IsBaseUnit);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(unit.Id, cancellationToken);
    }

    public async Task<Result> ToggleStatusAsync(Guid id, bool activate, CancellationToken cancellationToken = default)
    {
        var unit = await _dbContext.UnitsOfMeasure.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (unit == null)
            return Result.Failure(Error.NotFound("UnitOfMeasure", $"Unit of measure with ID '{id}' was not found."));

        if (activate) unit.Activate();
        else unit.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
