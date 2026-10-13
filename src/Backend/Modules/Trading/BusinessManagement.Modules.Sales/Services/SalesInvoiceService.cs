using BusinessManagement.Finance.Tax;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Sales.Services;

public class SalesInvoiceService : ISalesInvoiceService
{
    private readonly SalesDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITaxCalculator _taxCalculator;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public SalesInvoiceService(
        SalesDbContext db,
        MasterDataDbContext masterDataDb,
        TenancyDbContext tenancyDb,
        ITaxCalculator taxCalculator,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _masterDataDb = masterDataDb;
        _tenancyDb = tenancyDb;
        _taxCalculator = taxCalculator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<SalesInvoiceDto> CreateInvoiceAsync(CreateSalesInvoiceDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branch = await _tenancyDb.Branches.FirstOrDefaultAsync(b => b.Id == dto.BranchId, ct)
            ?? throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var customer = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.CustomerId, ct);
        if (customer == null || (customer.PartyType != PartyType.Customer && customer.PartyType != PartyType.Both))
            throw new ArgumentException($"Customer with ID {dto.CustomerId} does not exist or is not a customer.", nameof(dto.CustomerId));

        if (dto.SalesOrderId.HasValue && dto.SalesOrderId.Value != Guid.Empty)
        {
            var orderExists = await _db.SalesOrders.AnyAsync(o => o.Id == dto.SalesOrderId.Value, ct);
            if (!orderExists)
                throw new ArgumentException($"Sales order with ID {dto.SalesOrderId.Value} not found.", nameof(dto.SalesOrderId));
        }

        if (dto.DeliveryNoteId.HasValue && dto.DeliveryNoteId.Value != Guid.Empty)
        {
            var deliveryExists = await _db.DeliveryNotes.AnyAsync(d => d.Id == dto.DeliveryNoteId.Value, ct);
            if (!deliveryExists)
                throw new ArgumentException($"Delivery note with ID {dto.DeliveryNoteId.Value} not found.", nameof(dto.DeliveryNoteId));
        }

        var placeOfSupply = !string.IsNullOrWhiteSpace(customer.StateCode)
            ? customer.StateCode.Trim()
            : (!string.IsNullOrWhiteSpace(branch.StateCode) ? branch.StateCode.Trim() : "27");

        var branchState = branch.StateCode?.Trim();
        var isInterstate = !string.IsNullOrEmpty(placeOfSupply)
            && !string.IsNullOrEmpty(branchState)
            && !string.Equals(placeOfSupply, branchState, StringComparison.OrdinalIgnoreCase);

        var invoiceNumber = await GenerateInvoiceNumberAsync(ct);

        var invoice = new SalesInvoice(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            customerId: dto.CustomerId,
            invoiceNumber: invoiceNumber,
            invoiceDate: dto.InvoiceDate,
            dueDate: dto.DueDate,
            placeOfSupplyStateCode: placeOfSupply,
            isInterState: isInterstate,
            customerGstNumber: customer.GstNumber,
            salesOrderId: dto.SalesOrderId,
            deliveryNoteId: dto.DeliveryNoteId,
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

                var lineDiscount = Math.Clamp(itemDto.DiscountPercent, 0m, 100m);
                var taxableAmount = Math.Round(itemDto.Quantity * itemDto.UnitPrice * (1m - lineDiscount / 100m), 2);

                var taxResult = _taxCalculator.CalculateTax(
                    taxableAmount: taxableAmount,
                    gstRatePercent: itemDto.TaxPercent,
                    partyStateCode: placeOfSupply,
                    branchStateCode: branch.StateCode
                );

                var lineTotal = taxableAmount + taxResult.TotalTaxAmount;

                invoice.AddItem(
                    productId: itemDto.ProductId,
                    quantity: itemDto.Quantity,
                    unitCode: itemDto.UnitCode,
                    unitPrice: itemDto.UnitPrice,
                    discountPercent: lineDiscount,
                    taxPercent: itemDto.TaxPercent,
                    hsnCode: product.HsnCode,
                    taxableAmount: taxableAmount,
                    cgstRate: taxResult.CgstRate,
                    cgstAmount: taxResult.CgstAmount,
                    sgstRate: taxResult.SgstRate,
                    sgstAmount: taxResult.SgstAmount,
                    igstRate: taxResult.IgstRate,
                    igstAmount: taxResult.IgstAmount,
                    lineTotal: lineTotal,
                    secondaryQuantity: itemDto.SecondaryQuantity,
                    secondaryUnitCode: itemDto.SecondaryUnitCode ?? product.SecondaryUnitCode
                );
            }
        }

        _db.SalesInvoices.Add(invoice);
        await _db.SaveChangesAsync(ct);

        return await GetInvoiceByIdAsync(invoice.Id, ct);
    }

    public async Task<SalesInvoiceDto> PostInvoiceAsync(Guid id, CancellationToken ct = default)
    {
        var invoice = await _db.SalesInvoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales invoice {id} not found.");

        if (invoice.Status != SalesInvoiceStatus.Draft)
            throw new InvalidOperationException("Only draft sales invoices can be posted.");

        var customer = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == invoice.CustomerId, ct)
            ?? throw new InvalidOperationException($"Customer {invoice.CustomerId} not found.");

        // Credit limit check on posting (BR-SALE-04)
        if (customer.CreditLimit > 0m)
        {
            var outstandingBalance = await _db.SalesInvoices
                .Where(i => i.CustomerId == invoice.CustomerId && i.Id != invoice.Id && (i.Status == SalesInvoiceStatus.Posted || i.Status == SalesInvoiceStatus.PartiallyPaid))
                .SumAsync(i => i.OutstandingBalance, ct);

            var pendingOrders = await _db.SalesOrders
                .Where(o => o.CustomerId == invoice.CustomerId && (o.Status == SalesOrderStatus.Confirmed || o.Status == SalesOrderStatus.PartiallyDelivered || o.Status == SalesOrderStatus.PartiallyInvoiced))
                .SumAsync(o => o.TotalAmount, ct);

            var totalExposure = outstandingBalance + pendingOrders + invoice.TotalAmount;
            if (totalExposure > customer.CreditLimit)
            {
                throw new InvalidOperationException(
                    $"Credit limit exceeded for customer '{customer.Name}'. Limit: {customer.CreditLimit:N2}, Total exposure: {totalExposure:N2}.");
            }
        }

        // Post the invoice (immutability starts here)
        invoice.Post(_currentUserContext.UserId?.ToString() ?? "SYSTEM");

        // Update SalesOrder invoiced quantity if linked
        if (invoice.SalesOrderId.HasValue)
        {
            var salesOrder = await _db.SalesOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == invoice.SalesOrderId.Value, ct);

            if (salesOrder != null)
            {
                foreach (var item in invoice.Items)
                {
                    var orderItem = salesOrder.Items.FirstOrDefault(i => i.ProductId == item.ProductId);
                    if (orderItem != null)
                    {
                        salesOrder.RecordInvoiced(item.ProductId, item.Quantity);
                    }
                }
            }
        }

        await _db.SaveChangesAsync(ct);

        return await GetInvoiceByIdAsync(invoice.Id, ct);
    }

    public async Task<SalesInvoiceDto> CancelInvoiceAsync(Guid id, string reason, CancellationToken ct = default)
    {
        var invoice = await _db.SalesInvoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales invoice {id} not found.");

        invoice.Cancel(reason);
        await _db.SaveChangesAsync(ct);

        return await GetInvoiceByIdAsync(invoice.Id, ct);
    }

    public async Task<SalesInvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken ct = default)
    {
        var invoice = await _db.SalesInvoices
            .Include(i => i.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales invoice {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == invoice.BranchId, ct);
        var customer = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == invoice.CustomerId, ct);

        string? soNumber = null;
        if (invoice.SalesOrderId.HasValue)
        {
            soNumber = await _db.SalesOrders.AsNoTracking()
                .Where(o => o.Id == invoice.SalesOrderId.Value)
                .Select(o => o.OrderNumber)
                .FirstOrDefaultAsync(ct);
        }

        string? dnNumber = null;
        if (invoice.DeliveryNoteId.HasValue)
        {
            dnNumber = await _db.DeliveryNotes.AsNoTracking()
                .Where(d => d.Id == invoice.DeliveryNoteId.Value)
                .Select(d => d.DeliveryNumber)
                .FirstOrDefaultAsync(ct);
        }

        var productIds = invoice.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = invoice.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new SalesInvoiceItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                Quantity: i.Quantity,
                UnitCode: i.UnitCode,
                SecondaryQuantity: i.SecondaryQuantity,
                SecondaryUnitCode: i.SecondaryUnitCode,
                UnitPrice: i.UnitPrice,
                DiscountPercent: i.DiscountPercent,
                TaxPercent: i.TaxPercent,
                HsnCode: i.HsnCode,
                TaxableAmount: i.TaxableAmount,
                CgstRate: i.CgstRate,
                CgstAmount: i.CgstAmount,
                SgstRate: i.SgstRate,
                SgstAmount: i.SgstAmount,
                IgstRate: i.IgstRate,
                IgstAmount: i.IgstAmount,
                LineTotal: i.LineTotal
            );
        }).ToList();

        return new SalesInvoiceDto(
            Id: invoice.Id,
            BranchId: invoice.BranchId,
            BranchName: branch?.Name,
            CustomerId: invoice.CustomerId,
            CustomerName: customer?.Name,
            SalesOrderId: invoice.SalesOrderId,
            SalesOrderNumber: soNumber,
            DeliveryNoteId: invoice.DeliveryNoteId,
            DeliveryNumber: dnNumber,
            InvoiceNumber: invoice.InvoiceNumber,
            InvoiceDate: invoice.InvoiceDate,
            DueDate: invoice.DueDate,
            Currency: invoice.Currency,
            PlaceOfSupplyStateCode: invoice.PlaceOfSupplyStateCode,
            CustomerGstNumber: invoice.CustomerGstNumber,
            IsInterState: invoice.IsInterState,
            SubTotal: invoice.SubTotal,
            CgstAmount: invoice.CgstAmount,
            SgstAmount: invoice.SgstAmount,
            IgstAmount: invoice.IgstAmount,
            TotalTaxAmount: invoice.TotalTaxAmount,
            TotalAmount: invoice.TotalAmount,
            PaidAmount: invoice.PaidAmount,
            OutstandingBalance: invoice.OutstandingBalance,
            Status: invoice.Status,
            StatusName: invoice.Status.ToString(),
            PostedAt: invoice.PostedAt,
            PostedBy: invoice.PostedBy,
            Notes: invoice.Notes,
            CancellationReason: invoice.CancellationReason,
            CreatedAt: invoice.CreatedAt,
            CreatedBy: invoice.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<List<SalesInvoiceDto>> GetInvoicesAsync(
        Guid? customerId = null,
        SalesInvoiceStatus? status = null,
        CancellationToken ct = default)
    {
        var query = _db.SalesInvoices
            .Include(i => i.Items)
            .AsNoTracking()
            .AsQueryable();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(i => i.CustomerId == customerId.Value);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        var invoices = await query.OrderByDescending(i => i.CreatedAt).ToListAsync(ct);
        if (invoices.Count == 0) return [];

        var branchIds = invoices.Select(i => i.BranchId).Distinct().ToList();
        var customerIds = invoices.Select(i => i.CustomerId).Distinct().ToList();
        var soIds = invoices.Where(i => i.SalesOrderId.HasValue).Select(i => i.SalesOrderId!.Value).Distinct().ToList();
        var dnIds = invoices.Where(i => i.DeliveryNoteId.HasValue).Select(i => i.DeliveryNoteId!.Value).Distinct().ToList();
        var productIds = invoices.SelectMany(i => i.Items.Select(item => item.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var customers = await _masterDataDb.Parties.AsNoTracking().Where(p => customerIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var orders = await _db.SalesOrders.AsNoTracking().Where(o => soIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, ct);
        var deliveries = await _db.DeliveryNotes.AsNoTracking().Where(d => dnIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, ct);
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        return invoices.Select(invoice =>
        {
            branches.TryGetValue(invoice.BranchId, out var branch);
            customers.TryGetValue(invoice.CustomerId, out var customer);
            string? soNumber = null;
            if (invoice.SalesOrderId.HasValue && orders.TryGetValue(invoice.SalesOrderId.Value, out var order))
                soNumber = order.OrderNumber;

            string? dnNumber = null;
            if (invoice.DeliveryNoteId.HasValue && deliveries.TryGetValue(invoice.DeliveryNoteId.Value, out var delivery))
                dnNumber = delivery.DeliveryNumber;

            var itemDtos = invoice.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new SalesInvoiceItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    Quantity: i.Quantity,
                    UnitCode: i.UnitCode,
                    SecondaryQuantity: i.SecondaryQuantity,
                    SecondaryUnitCode: i.SecondaryUnitCode,
                    UnitPrice: i.UnitPrice,
                    DiscountPercent: i.DiscountPercent,
                    TaxPercent: i.TaxPercent,
                    HsnCode: i.HsnCode,
                    TaxableAmount: i.TaxableAmount,
                    CgstRate: i.CgstRate,
                    CgstAmount: i.CgstAmount,
                    SgstRate: i.SgstRate,
                    SgstAmount: i.SgstAmount,
                    IgstRate: i.IgstRate,
                    IgstAmount: i.IgstAmount,
                    LineTotal: i.LineTotal
                );
            }).ToList();

            return new SalesInvoiceDto(
                Id: invoice.Id,
                BranchId: invoice.BranchId,
                BranchName: branch?.Name,
                CustomerId: invoice.CustomerId,
                CustomerName: customer?.Name,
                SalesOrderId: invoice.SalesOrderId,
                SalesOrderNumber: soNumber,
                DeliveryNoteId: invoice.DeliveryNoteId,
                DeliveryNumber: dnNumber,
                InvoiceNumber: invoice.InvoiceNumber,
                InvoiceDate: invoice.InvoiceDate,
                DueDate: invoice.DueDate,
                Currency: invoice.Currency,
                PlaceOfSupplyStateCode: invoice.PlaceOfSupplyStateCode,
                CustomerGstNumber: invoice.CustomerGstNumber,
                IsInterState: invoice.IsInterState,
                SubTotal: invoice.SubTotal,
                CgstAmount: invoice.CgstAmount,
                SgstAmount: invoice.SgstAmount,
                IgstAmount: invoice.IgstAmount,
                TotalTaxAmount: invoice.TotalTaxAmount,
                TotalAmount: invoice.TotalAmount,
                PaidAmount: invoice.PaidAmount,
                OutstandingBalance: invoice.OutstandingBalance,
                Status: invoice.Status,
                StatusName: invoice.Status.ToString(),
                PostedAt: invoice.PostedAt,
                PostedBy: invoice.PostedBy,
                Notes: invoice.Notes,
                CancellationReason: invoice.CancellationReason,
                CreatedAt: invoice.CreatedAt,
                CreatedBy: invoice.CreatedBy,
                Items: itemDtos
            );
        }).ToList();
    }

    private async Task<string> GenerateInvoiceNumberAsync(CancellationToken ct)
    {
        var count = await _db.SalesInvoices.CountAsync(ct);
        return $"INV-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";
    }
}
