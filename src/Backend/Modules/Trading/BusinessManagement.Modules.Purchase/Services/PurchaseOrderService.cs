using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Purchase.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly PurchaseDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public PurchaseOrderService(
        PurchaseDbContext db,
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

    public async Task<PurchaseOrderDto> CreateOrderAsync(CreatePurchaseOrderDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branchExists = await _tenancyDb.Branches.AnyAsync(b => b.Id == dto.BranchId, ct);
        if (!branchExists)
            throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var supplier = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.SupplierId, ct);
        if (supplier == null || (supplier.PartyType != PartyType.Supplier && supplier.PartyType != PartyType.Both))
            throw new ArgumentException($"Supplier with ID {dto.SupplierId} does not exist or is not a supplier.", nameof(dto.SupplierId));

        // Generate Order Number
        var orderNumber = await GenerateOrderNumberAsync(ct);

        var order = new PurchaseOrder(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            supplierId: dto.SupplierId,
            orderNumber: orderNumber,
            orderDate: dto.OrderDate,
            expectedDeliveryDate: dto.ExpectedDeliveryDate,
            currency: dto.Currency,
            notes: dto.Notes
        );

        if (dto.Items != null && dto.Items.Count > 0)
        {
            var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

            foreach (var item in dto.Items)
            {
                if (!products.TryGetValue(item.ProductId, out var product))
                    throw new ArgumentException($"Product with ID {item.ProductId} not found.");

                order.AddItem(
                    productId: item.ProductId,
                    orderedQty: item.OrderedQty,
                    unitCode: string.IsNullOrWhiteSpace(item.UnitCode) ? product.BaseUnitCode : item.UnitCode,
                    unitPrice: item.UnitPrice > 0 ? item.UnitPrice : product.PurchasePrice,
                    discountPercent: item.DiscountPercent,
                    taxPercent: item.TaxPercent > 0 ? item.TaxPercent : product.GstRatePercent
                );
            }
        }

        _db.PurchaseOrders.Add(order);
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<PurchaseOrderDto> UpdateOrderAsync(Guid id, UpdatePurchaseOrderDto dto, CancellationToken ct = default)
    {
        var order = await _db.PurchaseOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        order.ClearItems();

        if (dto.Items != null && dto.Items.Count > 0)
        {
            var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

            foreach (var item in dto.Items)
            {
                if (!products.TryGetValue(item.ProductId, out var product))
                    throw new ArgumentException($"Product with ID {item.ProductId} not found.");

                order.AddItem(
                    productId: item.ProductId,
                    orderedQty: item.OrderedQty,
                    unitCode: string.IsNullOrWhiteSpace(item.UnitCode) ? product.BaseUnitCode : item.UnitCode,
                    unitPrice: item.UnitPrice,
                    discountPercent: item.DiscountPercent,
                    taxPercent: item.TaxPercent
                );
            }
        }

        await _db.SaveChangesAsync(ct);
        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<PurchaseOrderDto> SubmitOrderAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.PurchaseOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        order.Submit();
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<PurchaseOrderDto> ApproveOrderAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.PurchaseOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        order.Approve();
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<PurchaseOrderDto> CancelOrderAsync(Guid id, string reason, CancellationToken ct = default)
    {
        var order = await _db.PurchaseOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        order.Cancel(reason);
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<PurchaseOrderDto> GetOrderByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.PurchaseOrders
            .Include(o => o.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == order.BranchId, ct);
        var supplier = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == order.SupplierId, ct);

        var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = order.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new PurchaseOrderItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                OrderedQty: i.OrderedQty,
                ReceivedQty: i.ReceivedQty,
                UnitCode: i.UnitCode,
                UnitPrice: i.UnitPrice,
                DiscountPercent: i.DiscountPercent,
                TaxPercent: i.TaxPercent,
                LineTotalBeforeTax: i.LineTotalBeforeTax,
                TaxAmount: i.TaxAmount,
                LineTotal: i.LineTotal
            );
        }).ToList();

        return new PurchaseOrderDto(
            Id: order.Id,
            BranchId: order.BranchId,
            BranchName: branch?.Name,
            SupplierId: order.SupplierId,
            SupplierName: supplier?.Name,
            OrderNumber: order.OrderNumber,
            OrderDate: order.OrderDate,
            ExpectedDeliveryDate: order.ExpectedDeliveryDate,
            Currency: order.Currency,
            Status: order.Status,
            StatusName: order.Status.ToString(),
            SubTotal: order.SubTotal,
            TotalTaxAmount: order.TotalTaxAmount,
            TotalAmount: order.TotalAmount,
            Notes: order.Notes,
            CreatedAt: order.CreatedAt,
            CreatedBy: order.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<PagedResult<PurchaseOrderDto>> GetOrdersAsync(
        Guid? supplierId,
        PurchaseOrderStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.PurchaseOrders.AsNoTracking();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(o => o.SupplierId == supplierId.Value);

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var total = await query.CountAsync(ct);
        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(o => o.Items)
            .ToListAsync(ct);

        var branchIds = orders.Select(o => o.BranchId).Distinct().ToList();
        var supplierIds = orders.Select(o => o.SupplierId).Distinct().ToList();
        var productIds = orders.SelectMany(o => o.Items.Select(i => i.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking()
            .Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, ct);

        var suppliers = await _masterDataDb.Parties.AsNoTracking()
            .Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, ct);

        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var dtos = orders.Select(order =>
        {
            branches.TryGetValue(order.BranchId, out var branch);
            suppliers.TryGetValue(order.SupplierId, out var supplier);

            var itemDtos = order.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new PurchaseOrderItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    OrderedQty: i.OrderedQty,
                    ReceivedQty: i.ReceivedQty,
                    UnitCode: i.UnitCode,
                    UnitPrice: i.UnitPrice,
                    DiscountPercent: i.DiscountPercent,
                    TaxPercent: i.TaxPercent,
                    LineTotalBeforeTax: i.LineTotalBeforeTax,
                    TaxAmount: i.TaxAmount,
                    LineTotal: i.LineTotal
                );
            }).ToList();

            return new PurchaseOrderDto(
                Id: order.Id,
                BranchId: order.BranchId,
                BranchName: branch?.Name,
                SupplierId: order.SupplierId,
                SupplierName: supplier?.Name,
                OrderNumber: order.OrderNumber,
                OrderDate: order.OrderDate,
                ExpectedDeliveryDate: order.ExpectedDeliveryDate,
                Currency: order.Currency,
                Status: order.Status,
                StatusName: order.Status.ToString(),
                SubTotal: order.SubTotal,
                TotalTaxAmount: order.TotalTaxAmount,
                TotalAmount: order.TotalAmount,
                Notes: order.Notes,
                CreatedAt: order.CreatedAt,
                CreatedBy: order.CreatedBy,
                Items: itemDtos
            );
        }).ToList();

        return new PagedResult<PurchaseOrderDto>(dtos, total, page, pageSize);
    }

    private async Task<string> GenerateOrderNumberAsync(CancellationToken ct)
    {
        var prefix = $"PO-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.PurchaseOrders
            .IgnoreQueryFilters()
            .Where(o => o.TenantId == _tenantContext.TenantId && o.OrderNumber.StartsWith(prefix))
            .OrderByDescending(o => o.OrderNumber)
            .Select(o => o.OrderNumber)
            .FirstOrDefaultAsync(ct);

        int seq = 1;
        if (!string.IsNullOrEmpty(last) && last.Length >= prefix.Length + 4)
        {
            var seqStr = last.Substring(prefix.Length);
            if (int.TryParse(seqStr, out var parsed))
                seq = parsed + 1;
        }

        return $"{prefix}{seq:D4}";
    }
}
