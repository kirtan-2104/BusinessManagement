using BusinessManagement.Platform.Tenancy.DTOs;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Tenancy.Services;

public class LocationService : ILocationService
{
    private readonly TenancyDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public LocationService(TenancyDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<BranchDto>>> GetBranchesAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Branches
            .AsNoTracking()
            .Include(b => b.Warehouses)
            .AsQueryable();

        if (activeOnly.HasValue)
        {
            query = query.Where(b => b.IsActive == activeOnly.Value);
        }

        var branches = await query
            .OrderBy(b => b.Name)
            .Select(b => new BranchDto(
                b.Id,
                b.Code,
                b.Name,
                b.GstNumber,
                b.AddressLine1,
                b.City,
                b.State,
                b.StateCode,
                b.PostalCode,
                b.Country,
                b.Phone,
                b.IsActive,
                b.Warehouses.Count))
            .ToListAsync(cancellationToken);

        return Result<List<BranchDto>>.Success(branches);
    }

    public async Task<Result<BranchDto>> GetBranchByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.Branches
            .AsNoTracking()
            .Include(b => b.Warehouses)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (branch == null)
            return Result<BranchDto>.Failure(Error.NotFound("Branch", $"Branch with ID '{id}' was not found."));

        return Result<BranchDto>.Success(new BranchDto(
            branch.Id,
            branch.Code,
            branch.Name,
            branch.GstNumber,
            branch.AddressLine1,
            branch.City,
            branch.State,
            branch.StateCode,
            branch.PostalCode,
            branch.Country,
            branch.Phone,
            branch.IsActive,
            branch.Warehouses.Count));
    }

    public async Task<Result<BranchDto>> CreateBranchAsync(CreateBranchRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Result<BranchDto>.Failure(Error.Validation("Code", "Branch code is required."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<BranchDto>.Failure(Error.Validation("Name", "Branch name is required."));

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Branches
            .AnyAsync(b => b.Code == normalizedCode, cancellationToken);

        if (codeExists)
            return Result<BranchDto>.Failure(Error.Conflict("BranchCodeExists", $"Branch with code '{normalizedCode}' already exists."));

        var branch = new Branch(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            normalizedCode,
            request.Name.Trim(),
            request.GstNumber?.Trim().ToUpperInvariant(),
            request.State?.Trim(),
            request.StateCode?.Trim());

        branch.UpdateAddress(
            request.AddressLine1?.Trim(),
            request.City?.Trim(),
            request.State?.Trim(),
            request.StateCode?.Trim(),
            request.PostalCode?.Trim(),
            string.IsNullOrWhiteSpace(request.Country) ? "IND" : request.Country.Trim().ToUpperInvariant(),
            request.Phone?.Trim());

        _dbContext.Branches.Add(branch);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetBranchByIdAsync(branch.Id, cancellationToken);
    }

    public async Task<Result<BranchDto>> UpdateBranchAsync(Guid id, UpdateBranchRequest request, CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (branch == null)
            return Result<BranchDto>.Failure(Error.NotFound("Branch", $"Branch with ID '{id}' was not found."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<BranchDto>.Failure(Error.Validation("Name", "Branch name is required."));

        branch.UpdateAddress(
            request.AddressLine1?.Trim(),
            request.City?.Trim(),
            request.State?.Trim(),
            request.StateCode?.Trim(),
            request.PostalCode?.Trim(),
            string.IsNullOrWhiteSpace(request.Country) ? "IND" : request.Country.Trim().ToUpperInvariant(),
            request.Phone?.Trim());

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetBranchByIdAsync(branch.Id, cancellationToken);
    }

    public async Task<Result> ToggleBranchStatusAsync(Guid id, bool activate, CancellationToken cancellationToken = default)
    {
        var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (branch == null)
            return Result.Failure(Error.NotFound("Branch", $"Branch with ID '{id}' was not found."));

        if (activate) branch.Activate();
        else branch.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<List<WarehouseDto>>> GetWarehousesAsync(
        Guid? branchId = null,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Warehouses
            .AsNoTracking()
            .Include(w => w.Branch)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(w => w.BranchId == branchId.Value);
        }

        if (activeOnly.HasValue)
        {
            query = query.Where(w => w.IsActive == activeOnly.Value);
        }

        var warehouses = await query
            .OrderBy(w => w.Name)
            .Select(w => new WarehouseDto(
                w.Id,
                w.BranchId,
                w.Branch.Name,
                w.Code,
                w.Name,
                w.Address,
                w.IsActive))
            .ToListAsync(cancellationToken);

        return Result<List<WarehouseDto>>.Success(warehouses);
    }

    public async Task<Result<WarehouseDto>> GetWarehouseByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _dbContext.Warehouses
            .AsNoTracking()
            .Include(w => w.Branch)
            .FirstOrDefaultAsync(w => w.Id == id, cancellationToken);

        if (warehouse == null)
            return Result<WarehouseDto>.Failure(Error.NotFound("Warehouse", $"Warehouse with ID '{id}' was not found."));

        return Result<WarehouseDto>.Success(new WarehouseDto(
            warehouse.Id,
            warehouse.BranchId,
            warehouse.Branch.Name,
            warehouse.Code,
            warehouse.Name,
            warehouse.Address,
            warehouse.IsActive));
    }

    public async Task<Result<WarehouseDto>> CreateWarehouseAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Result<WarehouseDto>.Failure(Error.Validation("Code", "Warehouse code is required."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<WarehouseDto>.Failure(Error.Validation("Name", "Warehouse name is required."));

        var branchExists = await _dbContext.Branches.AnyAsync(b => b.Id == request.BranchId, cancellationToken);
        if (!branchExists)
            return Result<WarehouseDto>.Failure(Error.NotFound("Branch", $"Branch with ID '{request.BranchId}' was not found."));

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Warehouses
            .AnyAsync(w => w.BranchId == request.BranchId && w.Code == normalizedCode, cancellationToken);

        if (codeExists)
            return Result<WarehouseDto>.Failure(Error.Conflict("WarehouseCodeExists", $"Warehouse with code '{normalizedCode}' already exists in this branch."));

        var warehouse = new Warehouse(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.BranchId,
            normalizedCode,
            request.Name.Trim(),
            request.Address?.Trim());

        _dbContext.Warehouses.Add(warehouse);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetWarehouseByIdAsync(warehouse.Id, cancellationToken);
    }

    public async Task<Result<WarehouseDto>> UpdateWarehouseAsync(Guid id, UpdateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await _dbContext.Warehouses.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse == null)
            return Result<WarehouseDto>.Failure(Error.NotFound("Warehouse", $"Warehouse with ID '{id}' was not found."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<WarehouseDto>.Failure(Error.Validation("Name", "Warehouse name is required."));

        warehouse.Update(request.Name.Trim(), request.Address?.Trim());
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetWarehouseByIdAsync(warehouse.Id, cancellationToken);
    }

    public async Task<Result> ToggleWarehouseStatusAsync(Guid id, bool activate, CancellationToken cancellationToken = default)
    {
        var warehouse = await _dbContext.Warehouses.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse == null)
            return Result.Failure(Error.NotFound("Warehouse", $"Warehouse with ID '{id}' was not found."));

        if (activate) warehouse.Activate();
        else warehouse.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
