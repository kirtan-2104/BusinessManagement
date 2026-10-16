using BusinessManagement.Modules.AssetManagement.DTOs;
using BusinessManagement.Modules.AssetManagement.Entities;
using BusinessManagement.Modules.AssetManagement.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.AssetManagement.Services;

// ─── Asset Registration Service ───────────────────────────────────────────────

public interface IAssetRegistrationService
{
    Task<ApiResponse<AssetDto>> RegisterAssetAsync(RegisterAssetRequest request);
    Task<ApiResponse<AssetDto>> GetAssetAsync(Guid id);
    Task<ApiResponse<IEnumerable<AssetDto>>> ListAssetsAsync(AssetStatus? status = null, AssetCategory? category = null);
    Task<ApiResponse<bool>> UpdateAssetLocationAsync(Guid assetId, UpdateAssetLocationRequest request);
    Task<ApiResponse<bool>> UpdateAssetConditionAsync(Guid assetId, AssetCondition condition);
}

public class AssetRegistrationService : IAssetRegistrationService
{
    private readonly AssetManagementDbContext _db;
    private readonly ITenantContext _tenant;

    public AssetRegistrationService(AssetManagementDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<AssetDto>> RegisterAssetAsync(RegisterAssetRequest request)
    {
        var exists = await _db.FixedAssets.AnyAsync(a =>
            a.TenantId == _tenant.TenantId && a.AssetCode == request.AssetCode);
        if (exists)
            return ApiResponse<AssetDto>.Fail($"Asset code '{request.AssetCode}' already exists.");

        var asset = new FixedAsset
        {
            TenantId = _tenant.TenantId,
            AssetCode = request.AssetCode,
            Name = request.Name,
            Description = request.Description,
            Category = request.Category,
            SubCategory = request.SubCategory,
            LocationId = request.LocationId,
            LocationName = request.LocationName,
            DepartmentId = request.DepartmentId,
            DepartmentName = request.DepartmentName,
            CustodianEmployeeId = request.CustodianEmployeeId,
            CustodianName = request.CustodianName,
            PurchaseDate = request.PurchaseDate,
            PurchaseCost = request.PurchaseCost,
            AdditionalCost = request.AdditionalCost,
            SerialNumber = request.SerialNumber,
            ModelNumber = request.ModelNumber,
            ManufacturerName = request.ManufacturerName,
            WarrantyExpiry = request.WarrantyExpiry,
            DepreciationMethod = request.DepreciationMethod,
            DepreciationRate = request.DepreciationRate,
            UsefulLifeMonths = request.UsefulLifeMonths,
            SalvageValue = request.SalvageValue,
            DepreciationStartDate = request.DepreciationStartDate,
            InvoiceNumber = request.InvoiceNumber,
            InvoiceDate = request.InvoiceDate,
            SupplierName = request.SupplierName,
            AccumulatedDepreciation = 0m,
            Status = AssetStatus.Active,
            Condition = AssetCondition.New,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };

        _db.FixedAssets.Add(asset);
        await _db.SaveChangesAsync();
        return ApiResponse<AssetDto>.Ok(ToDto(asset));
    }

    public async Task<ApiResponse<AssetDto>> GetAssetAsync(Guid id)
    {
        var asset = await _db.FixedAssets.FindAsync(id);
        if (asset is null) return ApiResponse<AssetDto>.Fail("Asset not found.");
        return ApiResponse<AssetDto>.Ok(ToDto(asset));
    }

    public async Task<ApiResponse<IEnumerable<AssetDto>>> ListAssetsAsync(
        AssetStatus? status = null, AssetCategory? category = null)
    {
        var q = _db.FixedAssets.AsQueryable();
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (category.HasValue) q = q.Where(a => a.Category == category.Value);
        var assets = await q.OrderBy(a => a.AssetCode).ToListAsync();
        return ApiResponse<IEnumerable<AssetDto>>.Ok(assets.Select(ToDto));
    }

    public async Task<ApiResponse<bool>> UpdateAssetLocationAsync(Guid assetId, UpdateAssetLocationRequest request)
    {
        var asset = await _db.FixedAssets.FindAsync(assetId);
        if (asset is null) return ApiResponse<bool>.Fail("Asset not found.");
        asset.LocationId = request.LocationId;
        asset.LocationName = request.LocationName;
        asset.DepartmentId = request.DepartmentId;
        asset.DepartmentName = request.DepartmentName;
        asset.CustodianEmployeeId = request.CustodianEmployeeId;
        asset.CustodianName = request.CustodianName;
        asset.UpdatedAt = DateTime.UtcNow;
        asset.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> UpdateAssetConditionAsync(Guid assetId, AssetCondition condition)
    {
        var asset = await _db.FixedAssets.FindAsync(assetId);
        if (asset is null) return ApiResponse<bool>.Fail("Asset not found.");
        asset.Condition = condition;
        asset.UpdatedAt = DateTime.UtcNow;
        asset.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    private static AssetDto ToDto(FixedAsset a) => new(
        a.Id, a.AssetCode, a.Name, a.Category, a.LocationName,
        a.DepartmentName, a.CustodianName, a.PurchaseCost, a.TotalCost,
        a.AccumulatedDepreciation, a.NetBookValue, a.DepreciationMethod,
        a.DepreciationRate, a.SalvageValue, a.Status, a.Condition,
        a.IsFullyDepreciated, a.PurchaseDate, a.DepreciationStartDate);
}

// ─── Depreciation Service ─────────────────────────────────────────────────────

public interface IDepreciationService
{
    Task<ApiResponse<IEnumerable<DepreciationLedgerDto>>> RunDepreciationAsync(RunDepreciationRequest request);
    Task<ApiResponse<IEnumerable<DepreciationLedgerDto>>> GetDepreciationLedgerAsync(Guid assetId);
}

public class DepreciationService : IDepreciationService
{
    private readonly AssetManagementDbContext _db;
    private readonly ITenantContext _tenant;

    public DepreciationService(AssetManagementDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<IEnumerable<DepreciationLedgerDto>>> RunDepreciationAsync(RunDepreciationRequest request)
    {
        var assetsQ = _db.FixedAssets
            .Where(a => a.Status == AssetStatus.Active && !a.IsFullyDepreciated &&
                        a.DepreciationStartDate <= new DateTime(request.Year, request.Month, 1));

        if (request.AssetIds?.Count > 0)
            assetsQ = assetsQ.Where(a => request.AssetIds.Contains(a.Id));

        var assets = await assetsQ.ToListAsync();
        var entries = new List<DepreciationLedgerEntry>();

        foreach (var asset in assets)
        {
            // Check if already posted for this period
            var alreadyPosted = await _db.DepreciationLedger.AnyAsync(d =>
                d.FixedAssetId == asset.Id && d.Year == request.Year && d.Month == request.Month && !d.IsReversed);
            if (alreadyPosted) continue;

            decimal charge = asset.DepreciationMethod switch
            {
                DepreciationMethod.StraightLine => asset.CalculateSlmMonthlyDepreciation(),
                DepreciationMethod.WrittenDownValue => asset.CalculateWdvMonthlyDepreciation(),
                _ => asset.CalculateSlmMonthlyDepreciation()
            };

            if (charge <= 0m) continue;

            var entry = asset.PostDepreciation(charge, request.Year, request.Month,
                _tenant.CurrentUserId ?? "system");
            entries.Add(entry);
        }

        if (entries.Count > 0)
        {
            _db.DepreciationLedger.AddRange(entries);
            await _db.SaveChangesAsync();
        }

        var dtos = entries.Join(
            assets,
            e => e.FixedAssetId,
            a => a.Id,
            (e, a) => new DepreciationLedgerDto(
                a.Id, a.AssetCode, a.Name, e.Year, e.Month,
                e.DepreciationAmount, e.AccumulatedDepreciation,
                e.NetBookValue, e.PostedAt)).ToList();

        return ApiResponse<IEnumerable<DepreciationLedgerDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<IEnumerable<DepreciationLedgerDto>>> GetDepreciationLedgerAsync(Guid assetId)
    {
        var asset = await _db.FixedAssets.FindAsync(assetId);
        if (asset is null) return ApiResponse<IEnumerable<DepreciationLedgerDto>>.Fail("Asset not found.");

        var ledger = await _db.DepreciationLedger
            .Where(d => d.FixedAssetId == assetId && !d.IsReversed)
            .OrderBy(d => d.Year).ThenBy(d => d.Month)
            .ToListAsync();

        var dtos = ledger.Select(e => new DepreciationLedgerDto(
            asset.Id, asset.AssetCode, asset.Name, e.Year, e.Month,
            e.DepreciationAmount, e.AccumulatedDepreciation, e.NetBookValue, e.PostedAt));

        return ApiResponse<IEnumerable<DepreciationLedgerDto>>.Ok(dtos);
    }
}
