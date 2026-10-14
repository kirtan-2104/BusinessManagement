using BusinessManagement.Modules.Manufacturing.DTOs;
using BusinessManagement.Modules.Manufacturing.Entities;
using BusinessManagement.Modules.Manufacturing.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Manufacturing.Services;

public class BomService : IBomService
{
    private readonly ManufacturingDbContext _manufacturingDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly ITenantContext _tenantContext;

    public BomService(
        ManufacturingDbContext manufacturingDb,
        MasterDataDbContext masterDataDb,
        ITenantContext tenantContext)
    {
        _manufacturingDb = manufacturingDb;
        _masterDataDb = masterDataDb;
        _tenantContext = tenantContext;
    }

    public async Task<List<BomDto>> GetBomsAsync(Guid? finishedGoodProductId = null, CancellationToken cancellationToken = default)
    {
        var query = _manufacturingDb.BillOfMaterials
            .Include(b => b.Items)
            .AsNoTracking()
            .AsQueryable();

        if (finishedGoodProductId.HasValue && finishedGoodProductId.Value != Guid.Empty)
        {
            query = query.Where(b => b.FinishedGoodProductId == finishedGoodProductId.Value);
        }

        var boms = await query.OrderBy(b => b.BomCode).ToListAsync(cancellationToken);
        return boms.Select(MapToDto).ToList();
    }

    public async Task<BomDto?> GetBomByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bom = await _manufacturingDb.BillOfMaterials
            .Include(b => b.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        return bom == null ? null : MapToDto(bom);
    }

    public async Task<BomDto> CreateBomAsync(CreateBomRequest request, CancellationToken cancellationToken = default)
    {
        var finishedGood = await _masterDataDb.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.FinishedGoodProductId, cancellationToken);

        if (finishedGood == null)
            throw new KeyNotFoundException($"Finished good product {request.FinishedGoodProductId} not found.");

        var exists = await _manufacturingDb.BillOfMaterials
            .AnyAsync(b => b.BomCode == request.BomCode.Trim().ToUpperInvariant(), cancellationToken);

        if (exists)
            throw new InvalidOperationException($"BOM code '{request.BomCode}' already exists.");

        var bom = new BillOfMaterials(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            finishedGood.Id,
            finishedGood.Code,
            finishedGood.Name,
            request.BomCode,
            request.Name,
            request.OutputQuantity,
            request.UnitCode,
            request.LaborCostPerBatch,
            request.OverheadCostPerBatch,
            request.Notes);

        var rawMaterialIds = request.Items.Select(i => i.RawMaterialProductId).Distinct().ToList();
        var rawMaterials = await _masterDataDb.Products
            .AsNoTracking()
            .Where(p => rawMaterialIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var itemReq in request.Items)
        {
            if (!rawMaterials.TryGetValue(itemReq.RawMaterialProductId, out var rawProd))
                throw new KeyNotFoundException($"Raw material product {itemReq.RawMaterialProductId} not found.");

            var unitCost = itemReq.EstimatedUnitCost > 0
                ? itemReq.EstimatedUnitCost
                : rawProd.PurchasePrice;

            bom.AddItem(
                rawProd.Id,
                rawProd.Code,
                rawProd.Name,
                itemReq.QuantityPerBatch,
                itemReq.UnitCode,
                itemReq.ScrapPercent,
                unitCost);
        }

        _manufacturingDb.BillOfMaterials.Add(bom);
        await _manufacturingDb.SaveChangesAsync(cancellationToken);

        return MapToDto(bom);
    }

    public async Task<BomDto> ActivateBomAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bom = await _manufacturingDb.BillOfMaterials
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (bom == null)
            throw new KeyNotFoundException($"BOM {id} not found.");

        bom.Activate();
        await _manufacturingDb.SaveChangesAsync(cancellationToken);

        return MapToDto(bom);
    }

    public async Task<BomDto> DeprecateBomAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bom = await _manufacturingDb.BillOfMaterials
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (bom == null)
            throw new KeyNotFoundException($"BOM {id} not found.");

        bom.Deprecate();
        await _manufacturingDb.SaveChangesAsync(cancellationToken);

        return MapToDto(bom);
    }

    private static BomDto MapToDto(BillOfMaterials b)
    {
        return new BomDto(
            b.Id,
            b.FinishedGoodProductId,
            b.FinishedGoodProductCode,
            b.FinishedGoodProductName,
            b.BomCode,
            b.Name,
            b.OutputQuantity,
            b.UnitCode,
            b.LaborCostPerBatch,
            b.OverheadCostPerBatch,
            b.CalculateTotalBatchCost(),
            b.CalculateUnitCost(),
            b.Status,
            b.Notes,
            b.Items.Select(i => new BomItemDto(
                i.Id,
                i.RawMaterialProductId,
                i.RawMaterialProductCode,
                i.RawMaterialProductName,
                i.QuantityPerBatch,
                i.UnitCode,
                i.ScrapPercent,
                i.EstimatedUnitCost,
                i.EffectiveQuantityPerBatch,
                i.LineCost
            )).ToList()
        );
    }
}
