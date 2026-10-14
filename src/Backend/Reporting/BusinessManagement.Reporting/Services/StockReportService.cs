using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Reporting.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Reporting.Services;

public class StockReportService : IStockReportService
{
    private readonly InventoryDbContext _inventoryDb;
    private readonly MasterDataDbContext _masterDataDb;

    public StockReportService(InventoryDbContext inventoryDb, MasterDataDbContext masterDataDb)
    {
        _inventoryDb = inventoryDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<StockValuationReportDto> GetStockValuationReportAsync(
        Guid? warehouseId = null,
        Guid? categoryId = null,
        bool lowStockOnly = false,
        CancellationToken cancellationToken = default)
    {
        var movementsQuery = _inventoryDb.StockMovements.AsNoTracking();
        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
        {
            movementsQuery = movementsQuery.Where(m => m.WarehouseId == warehouseId.Value);
        }

        var stockSummary = await movementsQuery
            .GroupBy(m => m.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                TotalQty = g.Sum(x => x.Quantity),
                AvgCost = g.Where(x => x.Quantity > 0 && x.UnitCost > 0)
                           .Select(x => (decimal?)x.UnitCost)
                           .Average() ?? 0m
            })
            .ToListAsync(cancellationToken);

        var stockMap = stockSummary.ToDictionary(s => s.ProductId);

        var productsQuery = _masterDataDb.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => !p.IsDeleted && p.IsActive);

        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
        {
            productsQuery = productsQuery.Where(p => p.CategoryId == categoryId.Value);
        }

        var products = await productsQuery.ToListAsync(cancellationToken);

        var reportItems = new List<StockValuationItemDto>();
        const decimal defaultReorderLevel = 25m;

        foreach (var prod in products)
        {
            decimal qty = 0m;
            decimal avgCost = prod.PurchasePrice;

            if (stockMap.TryGetValue(prod.Id, out var stock))
            {
                qty = stock.TotalQty;
                if (stock.AvgCost > 0)
                {
                    avgCost = stock.AvgCost;
                }
            }

            var totalValuation = Math.Round(Math.Max(0m, qty * avgCost), 2);
            string status = qty <= 0 ? "OutOfStock" : (qty <= defaultReorderLevel ? "LowStock" : "Optimal");

            if (lowStockOnly && status == "Optimal")
            {
                continue;
            }

            reportItems.Add(new StockValuationItemDto
            {
                ProductId = prod.Id,
                ProductCode = prod.Code,
                ProductName = prod.Name,
                CategoryName = prod.Category?.Name,
                BaseUnit = prod.BaseUnitCode,
                CurrentStock = qty,
                AverageCost = avgCost,
                TotalValuation = totalValuation,
                ReorderLevel = defaultReorderLevel,
                Status = status
            });
        }

        return new StockValuationReportDto
        {
            TotalUniqueProducts = reportItems.Count,
            TotalQuantity = reportItems.Sum(i => i.CurrentStock),
            TotalValuation = reportItems.Sum(i => i.TotalValuation),
            LowStockCount = reportItems.Count(i => i.Status == "LowStock"),
            OutOfStockCount = reportItems.Count(i => i.Status == "OutOfStock"),
            Items = reportItems.OrderBy(i => i.CurrentStock).ToList()
        };
    }
}
