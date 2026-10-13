using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Sales.Services;

public class SalesOrderService : ISalesOrderService
{
    private readonly SalesDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public SalesOrderService(
        SalesDbContext db,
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

    public async Task<SalesOrderDto> CreateOrderAsync(CreateSalesOrderDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branchExists = await _tenancyDb.Branches.AnyAsync(b => b.Id == dto.BranchId, ct);
        if (!branchExists)
            throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var customer = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.CustomerId, ct);
        if (customer == null || (customer.PartyType != PartyType.Customer && customer.PartyType != PartyType.Both))
            throw new ArgumentException($"Customer with ID {dto.CustomerId} does not exist or is not a customer.", nameof(dto.CustomerId));

        var orderNumber = await GenerateOrderNumberAsync(ct);

        var order = new SalesOrder(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            customerId: dto.CustomerId,
            orderNumber: orderNumber,
            orderDate: dto.OrderDate,
            deliveryDate: dto.DeliveryDate,
            currency: dto.Currency,
            notes: dto.Notes
        );

        if (dto.Items != null && dto.Items.Count > 0)
        {
            var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

            foreach (var itemDto in dto.Items)
            {
                if (!products.TryGetValue(itemDto.ProductId, out var product))
                    throw new ArgumentException($"Product with ID {itemDto.ProductId} not found.");

                order.AddItem(
                    productId: itemDto.ProductId,
                    orderedQty: itemDto.OrderedQty,
                    unitCode: itemDto.UnitCode,
                    unitPrice: itemDto.UnitPrice,
                    discountPercent: itemDto.DiscountPercent,
                    taxPercent: itemDto.TaxPercent,
                    secondaryQty: itemDto.SecondaryQty,
                    secondaryUnitCode: itemDto.SecondaryUnitCode ?? product.SecondaryUnitCode
                );
            }
        }

        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<SalesOrderDto> ConfirmOrderAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.SalesOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales order {id} not found.");

        var customer = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == order.CustomerId, ct)
            ?? throw new InvalidOperationException($"Customer {order.CustomerId} not found.");

        // Credit check BR-SALE-04
        if (customer.CreditLimit > 0m)
        {
            var outstandingBalance = await _db.SalesInvoices
                .Where(i => i.CustomerId == order.CustomerId && (i.Status == SalesInvoiceStatus.Posted || i.Status == SalesInvoiceStatus.PartiallyPaid))
                .SumAsync(i => i.OutstandingBalance, ct);

            var pendingOrders = await _db.SalesOrders
                .Where(o => o.CustomerId == order.CustomerId && o.Id != order.Id && (o.Status == SalesOrderStatus.Confirmed || o.Status == SalesOrderStatus.PartiallyDelivered || o.Status == SalesOrderStatus.PartiallyInvoiced))
                .SumAsync(o => o.TotalAmount, ct);

            var totalExposure = outstandingBalance + pendingOrders + order.TotalAmount;
            if (totalExposure > customer.CreditLimit)
            {
                throw new InvalidOperationException(
                    $"Credit limit exceeded for customer '{customer.Name}'. Limit: {customer.CreditLimit:N2}, Total exposure with this order: {totalExposure:N2}.");
            }
        }

        order.Confirm();
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<SalesOrderDto> CancelOrderAsync(Guid id, string reason, CancellationToken ct = default)
    {
        var order = await _db.SalesOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales order {id} not found.");

        order.Cancel(reason);
        await _db.SaveChangesAsync(ct);

        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<SalesOrderDto> GetOrderByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.SalesOrders
            .Include(o => o.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales order {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == order.BranchId, ct);
        var customer = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == order.CustomerId, ct);

        var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = order.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new SalesOrderItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                OrderedQty: i.OrderedQty,
                DeliveredQty: i.DeliveredQty,
                InvoicedQty: i.InvoicedQty,
                UnitCode: i.UnitCode,
                SecondaryQty: i.SecondaryQty,
                SecondaryUnitCode: i.SecondaryUnitCode,
                UnitPrice: i.UnitPrice,
                DiscountPercent: i.DiscountPercent,
                TaxPercent: i.TaxPercent,
                LineTotalBeforeTax: i.LineTotalBeforeTax,
                TaxAmount: i.TaxAmount,
                LineTotal: i.LineTotal
            );
        }).ToList();

        return new SalesOrderDto(
            Id: order.Id,
            BranchId: order.BranchId,
            BranchName: branch?.Name,
            CustomerId: order.CustomerId,
            CustomerName: customer?.Name,
            OrderNumber: order.OrderNumber,
            OrderDate: order.OrderDate,
            DeliveryDate: order.DeliveryDate,
            Currency: order.Currency,
            Status: order.Status,
            StatusName: order.Status.ToString(),
            SubTotal: order.SubTotal,
            TotalTaxAmount: order.TotalTaxAmount,
            TotalAmount: order.TotalAmount,
            Notes: order.Notes,
            CancellationReason: order.CancellationReason,
            CreatedAt: order.CreatedAt,
            CreatedBy: order.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<List<SalesOrderDto>> GetOrdersAsync(Guid? customerId = null, SalesOrderStatus? status = null, CancellationToken ct = default)
    {
        var query = _db.SalesOrders
            .Include(o => o.Items)
            .AsNoTracking()
            .AsQueryable();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(o => o.CustomerId == customerId.Value);

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        if (orders.Count == 0) return [];

        var branchIds = orders.Select(o => o.BranchId).Distinct().ToList();
        var customerIds = orders.Select(o => o.CustomerId).Distinct().ToList();
        var productIds = orders.SelectMany(o => o.Items.Select(i => i.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var customers = await _masterDataDb.Parties.AsNoTracking().Where(p => customerIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        return orders.Select(order =>
        {
            branches.TryGetValue(order.BranchId, out var branch);
            customers.TryGetValue(order.CustomerId, out var customer);

            var itemDtos = order.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new SalesOrderItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    OrderedQty: i.OrderedQty,
                    DeliveredQty: i.DeliveredQty,
                    InvoicedQty: i.InvoicedQty,
                    UnitCode: i.UnitCode,
                    SecondaryQty: i.SecondaryQty,
                    SecondaryUnitCode: i.SecondaryUnitCode,
                    UnitPrice: i.UnitPrice,
                    DiscountPercent: i.DiscountPercent,
                    TaxPercent: i.TaxPercent,
                    LineTotalBeforeTax: i.LineTotalBeforeTax,
                    TaxAmount: i.TaxAmount,
                    LineTotal: i.LineTotal
                );
            }).ToList();

            return new SalesOrderDto(
                Id: order.Id,
                BranchId: order.BranchId,
                BranchName: branch?.Name,
                CustomerId: order.CustomerId,
                CustomerName: customer?.Name,
                OrderNumber: order.OrderNumber,
                OrderDate: order.OrderDate,
                DeliveryDate: order.DeliveryDate,
                Currency: order.Currency,
                Status: order.Status,
                StatusName: order.Status.ToString(),
                SubTotal: order.SubTotal,
                TotalTaxAmount: order.TotalTaxAmount,
                TotalAmount: order.TotalAmount,
                Notes: order.Notes,
                CancellationReason: order.CancellationReason,
                CreatedAt: order.CreatedAt,
                CreatedBy: order.CreatedBy,
                Items: itemDtos
            );
        }).ToList();
    }

    public async Task<CustomerCreditStatusDto> GetCustomerCreditStatusAsync(Guid customerId, CancellationToken ct = default)
    {
        var customer = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == customerId, ct)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        var totalOutstanding = await _db.SalesInvoices
            .Where(i => i.CustomerId == customerId && (i.Status == SalesInvoiceStatus.Posted || i.Status == SalesInvoiceStatus.PartiallyPaid))
            .SumAsync(i => i.OutstandingBalance, ct);

        var pendingOrdersTotal = await _db.SalesOrders
            .Where(o => o.CustomerId == customerId && (o.Status == SalesOrderStatus.Confirmed || o.Status == SalesOrderStatus.PartiallyDelivered || o.Status == SalesOrderStatus.PartiallyInvoiced))
            .SumAsync(o => o.TotalAmount, ct);

        var totalExposure = totalOutstanding + pendingOrdersTotal;
        var availableCredit = customer.CreditLimit > 0m ? Math.Max(0m, customer.CreditLimit - totalExposure) : 0m;
        var isLimitExceeded = customer.CreditLimit > 0m && totalExposure > customer.CreditLimit;

        return new CustomerCreditStatusDto(
            CustomerId: customer.Id,
            CustomerName: customer.Name,
            CreditLimit: customer.CreditLimit,
            TotalOutstanding: totalOutstanding,
            PendingOrdersTotal: pendingOrdersTotal,
            TotalExposure: totalExposure,
            AvailableCredit: availableCredit,
            IsLimitExceeded: isLimitExceeded
        );
    }

    private async Task<string> GenerateOrderNumberAsync(CancellationToken ct)
    {
        var count = await _db.SalesOrders.CountAsync(ct);
        return $"SO-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";
    }
}
