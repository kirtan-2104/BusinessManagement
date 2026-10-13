using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Inventory.Services;

public class StockMovementService : IStockMovementService
{
    private readonly InventoryDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public StockMovementService(
        InventoryDbContext db,
        MasterDataDbContext masterDataDb,
        TenancyDbContext tenancyDb,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _masterDataDb = masterDataDb;
        _tenancyDb = tenancyDb;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<StockMovementDto> RecordMovementAsync(RecordStockMovementDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required to record stock movements.");

        var movement = new StockMovement(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            warehouseId: dto.WarehouseId,
            productId: dto.ProductId,
            movementType: dto.MovementType,
            quantity: dto.Quantity,
            unitCode: dto.UnitCode,
            referenceType: dto.ReferenceType,
            referenceId: dto.ReferenceId,
            referenceNumber: dto.ReferenceNumber,
            movementDate: dto.MovementDate,
            unitCost: dto.UnitCost,
            secondaryQuantity: dto.SecondaryQuantity,
            secondaryUnitCode: dto.SecondaryUnitCode,
            batchNumber: dto.BatchNumber,
            notes: dto.Notes
        );

        _db.StockMovements.Add(movement);
        await _db.SaveChangesAsync(ct);

        return ToDto(movement);
    }

    public async Task<decimal> GetProductStockAsync(Guid warehouseId, Guid productId, CancellationToken ct = default)
    {
        return await _db.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .SumAsync(m => m.Quantity, ct);
    }

    public async Task<WarehouseStockBalanceDto> GetProductBalanceAsync(Guid warehouseId, Guid productId, CancellationToken ct = default)
    {
        var movements = await _db.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .ToListAsync(ct);

        decimal balanceQty = movements.Sum(m => m.Quantity);
        string unitCode = movements.FirstOrDefault()?.UnitCode ?? "KG";
        decimal? secondaryBalance = movements.Any(m => m.SecondaryQuantity.HasValue)
            ? movements.Sum(m => m.SecondaryQuantity ?? 0m)
            : null;
        string? secondaryUnit = movements.FirstOrDefault(m => !string.IsNullOrEmpty(m.SecondaryUnitCode))?.SecondaryUnitCode;

        return new WarehouseStockBalanceDto(
            WarehouseId: warehouseId,
            ProductId: productId,
            BalanceQuantity: balanceQty,
            UnitCode: unitCode,
            SecondaryBalanceQuantity: secondaryBalance,
            SecondaryUnitCode: secondaryUnit
        );
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(
        Guid? warehouseId,
        Guid? productId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.StockMovements.AsNoTracking();

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
            query = query.Where(m => m.WarehouseId == warehouseId.Value);

        if (productId.HasValue && productId.Value != Guid.Empty)
            query = query.Where(m => m.ProductId == productId.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => ToDto(m))
            .ToListAsync(ct);

        return new PagedResult<StockMovementDto>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<ProductStockSummaryDto>> GetStockSummaryAsync(
        Guid? warehouseId,
        Guid? categoryId,
        string? search,
        CancellationToken ct = default)
    {
        var movementQuery = _db.StockMovements.AsNoTracking();
        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
        {
            movementQuery = movementQuery.Where(m => m.WarehouseId == warehouseId.Value);
        }

        // Aggregate grouped by (WarehouseId, ProductId)
        var groupedMovements = await movementQuery
            .GroupBy(m => new { m.WarehouseId, m.ProductId })
            .Select(g => new
            {
                g.Key.WarehouseId,
                g.Key.ProductId,
                TotalQuantity = g.Sum(m => m.Quantity),
                TotalSecondaryQuantity = g.Sum(m => m.SecondaryQuantity ?? 0m),
                HasSecondary = g.Any(m => m.SecondaryQuantity.HasValue)
            })
            .ToListAsync(ct);

        // Fetch products, categories, warehouses, branches
        var products = await _masterDataDb.Products.Include(p => p.Category).AsNoTracking().ToListAsync(ct);
        var warehouses = await _tenancyDb.Warehouses.Include(w => w.Branch).AsNoTracking().ToListAsync(ct);

        var productMap = products.ToDictionary(p => p.Id);
        var warehouseMap = warehouses.ToDictionary(w => w.Id);

        var summaries = new List<ProductStockSummaryDto>();

        foreach (var group in groupedMovements)
        {
            if (!productMap.TryGetValue(group.ProductId, out var product))
                continue;

            if (!warehouseMap.TryGetValue(group.WarehouseId, out var warehouse))
                continue;

            // Apply category filter if specified
            if (categoryId.HasValue && categoryId.Value != Guid.Empty && product.CategoryId != categoryId.Value)
                continue;

            // Apply search filter if specified
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                if (!product.Name.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                    !product.Code.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                    !(product.HsnCode?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                {
                    continue;
                }
            }

            decimal totalValuation = Math.Round(group.TotalQuantity * product.PurchasePrice, 2);

            summaries.Add(new ProductStockSummaryDto(
                ProductId: product.Id,
                ProductCode: product.Code,
                ProductName: product.Name,
                CategoryId: product.CategoryId,
                CategoryName: product.Category?.Name,
                WarehouseId: warehouse.Id,
                WarehouseName: warehouse.Name,
                BranchName: warehouse.Branch?.Name,
                Quantity: group.TotalQuantity,
                UnitCode: product.BaseUnitCode,
                SecondaryQuantity: group.HasSecondary ? group.TotalSecondaryQuantity : null,
                SecondaryUnitCode: product.SecondaryUnitCode,
                PurchasePrice: product.PurchasePrice,
                TotalValuation: totalValuation
            ));
        }

        return summaries
            .OrderBy(s => s.WarehouseName)
            .ThenBy(s => s.ProductName)
            .ToList();
    }

    public async Task<StockLedgerReportDto> GetStockLedgerReportAsync(
        Guid warehouseId,
        Guid productId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken ct = default)
    {
        var product = await _masterDataDb.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new KeyNotFoundException($"Product {productId} not found.");

        var warehouse = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == warehouseId, ct)
            ?? throw new KeyNotFoundException($"Warehouse {warehouseId} not found.");

        // Calculate opening balance before fromDate
        decimal openingBalance = 0m;
        if (fromDate.HasValue)
        {
            openingBalance = await _db.StockMovements
                .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId && m.MovementDate < fromDate.Value)
                .SumAsync(m => m.Quantity, ct);
        }

        var query = _db.StockMovements
            .AsNoTracking()
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId);

        if (fromDate.HasValue)
            query = query.Where(m => m.MovementDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(m => m.MovementDate <= toDate.Value);

        var movements = await query
            .OrderBy(m => m.MovementDate)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync(ct);

        decimal running = openingBalance;
        var entries = new List<StockLedgerEntryDto>();

        foreach (var m in movements)
        {
            running += m.Quantity;
            entries.Add(new StockLedgerEntryDto(
                Id: m.Id,
                MovementDate: m.MovementDate,
                MovementType: m.MovementType,
                MovementTypeName: m.MovementType.ToString(),
                Quantity: m.Quantity,
                UnitCode: m.UnitCode,
                SecondaryQuantity: m.SecondaryQuantity,
                SecondaryUnitCode: m.SecondaryUnitCode,
                BatchNumber: m.BatchNumber,
                ReferenceType: m.ReferenceType,
                ReferenceId: m.ReferenceId,
                ReferenceNumber: m.ReferenceNumber,
                RunningBalance: running,
                UnitCost: m.UnitCost,
                Notes: m.Notes,
                CreatedAt: m.CreatedAt,
                CreatedBy: m.CreatedBy
            ));
        }

        return new StockLedgerReportDto(
            WarehouseId: warehouse.Id,
            WarehouseName: warehouse.Name,
            ProductId: product.Id,
            ProductName: product.Name,
            ProductCode: product.Code,
            UnitCode: product.BaseUnitCode,
            OpeningBalance: openingBalance,
            ClosingBalance: running,
            Entries: entries
        );
    }

    public async Task<StockReconciliationReportDto> GetReconciliationReportAsync(
        Guid? warehouseId,
        DateTime? asOfDate,
        CancellationToken ct = default)
    {
        var effectiveDate = asOfDate ?? DateTime.UtcNow;

        var movementQuery = _db.StockMovements
            .AsNoTracking()
            .Where(m => m.MovementDate <= effectiveDate);

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
        {
            movementQuery = movementQuery.Where(m => m.WarehouseId == warehouseId.Value);
        }

        var movements = await movementQuery.ToListAsync(ct);

        var products = await _masterDataDb.Products.AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        var warehouses = await _tenancyDb.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id, ct);

        var grouped = movements
            .GroupBy(m => new { m.WarehouseId, m.ProductId })
            .ToList();

        var reportItems = new List<StockReconciliationItemDto>();
        decimal grandValuation = 0m;

        foreach (var group in grouped)
        {
            if (!products.TryGetValue(group.Key.ProductId, out var product) ||
                !warehouses.TryGetValue(group.Key.WarehouseId, out var warehouse))
            {
                continue;
            }

            decimal opening = group.Where(m => m.MovementType == MovementType.OpeningBalance).Sum(m => m.Quantity);
            decimal receipts = group.Where(m => m.MovementType == MovementType.PurchaseReceipt).Sum(m => m.Quantity);
            decimal xferIn = group.Where(m => m.MovementType == MovementType.TransferIn).Sum(m => m.Quantity);
            decimal xferOut = Math.Abs(group.Where(m => m.MovementType == MovementType.TransferOut).Sum(m => m.Quantity));
            decimal adjustments = group.Where(m => m.MovementType == MovementType.Adjustment).Sum(m => m.Quantity);
            decimal issues = Math.Abs(group.Where(m => m.MovementType == MovementType.SalesIssue).Sum(m => m.Quantity));
            decimal returns = group.Where(m => m.MovementType == MovementType.Return).Sum(m => m.Quantity);

            decimal totalNet = group.Sum(m => m.Quantity);
            decimal valuation = Math.Round(totalNet * product.PurchasePrice, 2);
            grandValuation += valuation;

            reportItems.Add(new StockReconciliationItemDto(
                WarehouseId: warehouse.Id,
                WarehouseName: warehouse.Name,
                ProductId: product.Id,
                ProductCode: product.Code,
                ProductName: product.Name,
                UnitCode: product.BaseUnitCode,
                OpeningBalance: opening,
                PurchaseReceipts: receipts,
                TransfersIn: xferIn,
                TransfersOut: xferOut,
                Adjustments: adjustments,
                SalesIssues: issues,
                Returns: returns,
                CalculatedStock: totalNet,
                Valuation: valuation
            ));
        }

        string? selectedWhName = null;
        if (warehouseId.HasValue && warehouses.TryGetValue(warehouseId.Value, out var wh))
        {
            selectedWhName = wh.Name;
        }

        return new StockReconciliationReportDto(
            AsOfDate: effectiveDate,
            WarehouseId: warehouseId,
            WarehouseName: selectedWhName,
            TotalInventoryValuation: grandValuation,
            Items: reportItems.OrderBy(i => i.WarehouseName).ThenBy(i => i.ProductName).ToList()
        );
    }

    private static StockMovementDto ToDto(StockMovement m) =>
        new(
            Id: m.Id,
            WarehouseId: m.WarehouseId,
            ProductId: m.ProductId,
            MovementType: m.MovementType,
            MovementTypeName: m.MovementType.ToString(),
            Quantity: m.Quantity,
            UnitCode: m.UnitCode,
            SecondaryQuantity: m.SecondaryQuantity,
            SecondaryUnitCode: m.SecondaryUnitCode,
            BatchNumber: m.BatchNumber,
            ReferenceType: m.ReferenceType,
            ReferenceId: m.ReferenceId,
            ReferenceNumber: m.ReferenceNumber,
            MovementDate: m.MovementDate,
            UnitCost: m.UnitCost,
            Notes: m.Notes,
            CreatedAt: m.CreatedAt,
            CreatedBy: m.CreatedBy
        );
}
