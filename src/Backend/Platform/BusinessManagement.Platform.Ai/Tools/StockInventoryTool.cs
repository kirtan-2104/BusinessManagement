using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Platform.Ai.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Ai.Tools;

public class StockInventoryTool : IAiTool
{
    private readonly InventoryDbContext _inventoryDb;
    private readonly MasterDataDbContext _masterDataDb;

    public string Name => "query_stock_inventory";
    public string Description => "Queries current warehouse stock balances, product inventory levels, and low-stock replenishment alerts.";
    public string? RequiredPermission => "INVENTORY_VIEW";

    public Dictionary<string, string> ParameterDescriptions => new()
    {
        ["productSearch"] = "Optional product code or name substring filter.",
        ["lowStockOnly"] = "Optional boolean flag to return only products below minimum reorder thresholds.",
        ["limit"] = "Max number of items to return (default 10)."
    };

    public StockInventoryTool(InventoryDbContext inventoryDb, MasterDataDbContext masterDataDb)
    {
        _inventoryDb = inventoryDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default)
    {
        string? productSearch = arguments.TryGetValue("productSearch", out var pVal) ? pVal?.ToString() : null;
        bool lowStockOnly = arguments.TryGetValue("lowStockOnly", out var lVal) && (lVal is bool b ? b : bool.TryParse(lVal?.ToString(), out var parsed) && parsed);
        int limit = arguments.TryGetValue("limit", out var limVal) && int.TryParse(limVal?.ToString(), out var lInt) ? Math.Clamp(lInt, 1, 50) : 10;

        // Group stock movements by ProductId to get current balances
        var stockBalances = await _inventoryDb.StockMovements
            .AsNoTracking()
            .GroupBy(m => m.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                TotalQuantity = g.Sum(x => x.Quantity),
                LastMovement = g.Max(x => x.MovementDate)
            })
            .ToListAsync(cancellationToken);

        var productsQuery = _masterDataDb.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(productSearch))
        {
            var searchLower = productSearch.ToLower();
            productsQuery = productsQuery.Where(p => p.Code.ToLower().Contains(searchLower) || p.Name.ToLower().Contains(searchLower));
        }

        var products = await productsQuery.ToListAsync(cancellationToken);

        var items = new List<StockItemDto>();
        const decimal DefaultReorderThreshold = 10.0m;

        foreach (var p in products)
        {
            var bal = stockBalances.FirstOrDefault(b => b.ProductId == p.Id);
            var qty = bal?.TotalQuantity ?? 0m;
            var isLowStock = qty <= DefaultReorderThreshold;

            if (lowStockOnly && !isLowStock)
                continue;

            items.Add(new StockItemDto(
                p.Code,
                p.Name,
                qty,
                p.BaseUnitCode,
                DefaultReorderThreshold,
                isLowStock ? "REORDER REQUIRED" : (qty > 0 ? "IN STOCK" : "OUT OF STOCK")
            ));
        }

        var sortedItems = items.OrderBy(i => i.Quantity).Take(limit).ToList();
        var totalSkus = products.Count;
        var lowStockCount = items.Count(i => i.Status == "REORDER REQUIRED");

        var summary = $"Found {totalSkus} tracked product(s). {lowStockCount} item(s) are at or below reorder levels.";

        var dataCard = new AiDataCardDto(
            "Table",
            "Inventory Stock Levels",
            lowStockOnly ? "Items requiring replenishment" : "Current stock on hand",
            new
            {
                TotalTrackedProducts = totalSkus,
                LowStockAlertCount = lowStockCount,
                Items = sortedItems
            }
        );

        return new AiToolResult(true, summary, sortedItems, dataCard);
    }

    public record StockItemDto(
        string Code,
        string Name,
        decimal Quantity,
        string Unit,
        decimal? MinLevel,
        string Status
    );
}
