using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Retail.DTOs;
using BusinessManagement.Modules.Retail.Entities;
using BusinessManagement.Modules.Retail.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Retail.Services;

public class PosCatalogService : IPosCatalogService
{
    private readonly RetailDbContext _retailDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly InventoryDbContext _inventoryDb;
    private readonly ITenantContext _tenantContext;

    public PosCatalogService(
        RetailDbContext retailDb,
        MasterDataDbContext masterDataDb,
        InventoryDbContext inventoryDb,
        ITenantContext tenantContext)
    {
        _retailDb = retailDb;
        _masterDataDb = masterDataDb;
        _inventoryDb = inventoryDb;
        _tenantContext = tenantContext;
    }

    public async Task<PosProductScanDto?> ScanProductAsync(string barcodeOrCode, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(barcodeOrCode)) return null;
        var cleanTerm = barcodeOrCode.Trim();

        var product = await _masterDataDb.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => !p.IsDeleted && p.IsActive &&
                (p.Code == cleanTerm || p.Name == cleanTerm || p.AttributesJson.Contains(cleanTerm)),
                cancellationToken);

        if (product == null) return null;

        var availableStock = await _inventoryDb.StockMovements
            .AsNoTracking()
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == product.Id)
            .SumAsync(m => (decimal?)m.Quantity, cancellationToken) ?? 0m;

        return new PosProductScanDto(
            product.Id,
            product.Code,
            product.Name,
            cleanTerm,
            product.BaseUnitCode,
            product.SellingPrice,
            availableStock,
            product.GstRatePercent,
            0m,
            product.SellingPrice);
    }

    public async Task<List<PosProductScanDto>> SearchProductsAsync(string? query, Guid warehouseId, int limit = 20, CancellationToken cancellationToken = default)
    {
        var prodQuery = _masterDataDb.Products
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.IsActive);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var cleanTerm = query.Trim().ToUpperInvariant();
            prodQuery = prodQuery.Where(p => p.Code.Contains(cleanTerm) || p.Name.ToUpper().Contains(cleanTerm));
        }

        var products = await prodQuery
            .OrderBy(p => p.Name)
            .Take(limit)
            .ToListAsync(cancellationToken);

        var productIds = products.Select(p => p.Id).ToList();

        var stocks = await _inventoryDb.StockMovements
            .AsNoTracking()
            .Where(m => m.WarehouseId == warehouseId && productIds.Contains(m.ProductId))
            .GroupBy(m => m.ProductId)
            .Select(g => new { ProductId = g.Key, Stock = g.Sum(m => m.Quantity) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Stock, cancellationToken);

        return products.Select(p => new PosProductScanDto(
            p.Id,
            p.Code,
            p.Name,
            p.Code,
            p.BaseUnitCode,
            p.SellingPrice,
            stocks.GetValueOrDefault(p.Id, 0m),
            p.GstRatePercent,
            0m,
            p.SellingPrice
        )).ToList();
    }

    public async Task<List<PosPromotionDto>> GetActivePromotionsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var promotions = await _retailDb.PosPromotions
            .AsNoTracking()
            .Where(p => p.IsActive && p.StartDate <= now && p.EndDate >= now)
            .OrderBy(p => p.PromoCode)
            .ToListAsync(cancellationToken);

        return promotions.Select(p => new PosPromotionDto(
            p.Id,
            p.PromoCode,
            p.Title,
            p.PromotionType,
            p.DiscountValue,
            p.MinimumSpend,
            p.StartDate,
            p.EndDate,
            p.IsActive
        )).ToList();
    }

    public async Task<PosPromotionDto> CreatePromotionAsync(CreatePosPromotionRequest request, CancellationToken cancellationToken = default)
    {
        var promo = new PosPromotion(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.PromoCode,
            request.Title,
            request.PromotionType,
            request.DiscountValue,
            request.MinimumSpend,
            request.StartDate,
            request.EndDate);

        _retailDb.PosPromotions.Add(promo);
        await _retailDb.SaveChangesAsync(cancellationToken);

        return new PosPromotionDto(
            promo.Id,
            promo.PromoCode,
            promo.Title,
            promo.PromotionType,
            promo.DiscountValue,
            promo.MinimumSpend,
            promo.StartDate,
            promo.EndDate,
            promo.IsActive);
    }

    public async Task<CustomerLoyaltyDto?> GetCustomerLoyaltyAsync(string phoneOrCustomerId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phoneOrCustomerId)) return null;
        var clean = phoneOrCustomerId.Trim();

        var query = _retailDb.CustomerLoyalties.AsNoTracking().AsQueryable();

        if (Guid.TryParse(clean, out var custId))
        {
            query = query.Where(l => l.CustomerId == custId);
        }
        else
        {
            query = query.Where(l => l.PhoneNumber == clean);
        }

        var loyalty = await query.FirstOrDefaultAsync(cancellationToken);
        if (loyalty == null) return null;

        return new CustomerLoyaltyDto(
            loyalty.CustomerId,
            loyalty.CustomerName,
            loyalty.PhoneNumber,
            loyalty.PointsBalance,
            loyalty.LifetimePointsEarned,
            loyalty.LifetimePointsRedeemed);
    }

    public async Task<CustomerLoyaltyDto> EnrollCustomerLoyaltyAsync(
        Guid customerId,
        string customerName,
        string phoneNumber,
        decimal initialPoints = 0m,
        CancellationToken cancellationToken = default)
    {
        var existing = await _retailDb.CustomerLoyalties
            .FirstOrDefaultAsync(l => l.CustomerId == customerId || l.PhoneNumber == phoneNumber.Trim(), cancellationToken);

        if (existing != null)
        {
            return new CustomerLoyaltyDto(
                existing.CustomerId,
                existing.CustomerName,
                existing.PhoneNumber,
                existing.PointsBalance,
                existing.LifetimePointsEarned,
                existing.LifetimePointsRedeemed);
        }

        var loyalty = new CustomerLoyalty(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            customerId,
            customerName,
            phoneNumber,
            initialPoints);

        _retailDb.CustomerLoyalties.Add(loyalty);
        await _retailDb.SaveChangesAsync(cancellationToken);

        return new CustomerLoyaltyDto(
            loyalty.CustomerId,
            loyalty.CustomerName,
            loyalty.PhoneNumber,
            loyalty.PointsBalance,
            loyalty.LifetimePointsEarned,
            loyalty.LifetimePointsRedeemed);
    }
}
