using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Services;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Sales.Services;

public class SalesReturnService : ISalesReturnService
{
    private readonly SalesDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly IStockMovementService _stockMovementService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public SalesReturnService(
        SalesDbContext db,
        MasterDataDbContext masterDataDb,
        TenancyDbContext tenancyDb,
        IStockMovementService stockMovementService,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _masterDataDb = masterDataDb;
        _tenancyDb = tenancyDb;
        _stockMovementService = stockMovementService;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<SalesReturnDto> CreateReturnAsync(CreateSalesReturnDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branchExists = await _tenancyDb.Branches.AnyAsync(b => b.Id == dto.BranchId, ct);
        if (!branchExists)
            throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var warehouseExists = await _tenancyDb.Warehouses.AnyAsync(w => w.Id == dto.WarehouseId, ct);
        if (!warehouseExists)
            throw new ArgumentException($"Warehouse with ID {dto.WarehouseId} does not exist.", nameof(dto.WarehouseId));

        var customer = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.CustomerId, ct);
        if (customer == null || (customer.PartyType != PartyType.Customer && customer.PartyType != PartyType.Both))
            throw new ArgumentException($"Customer with ID {dto.CustomerId} does not exist or is not a customer.", nameof(dto.CustomerId));

        if (dto.SalesInvoiceId.HasValue && dto.SalesInvoiceId.Value != Guid.Empty)
        {
            var invoiceExists = await _db.SalesInvoices.AnyAsync(i => i.Id == dto.SalesInvoiceId.Value, ct);
            if (!invoiceExists)
                throw new ArgumentException($"Sales invoice with ID {dto.SalesInvoiceId.Value} not found.", nameof(dto.SalesInvoiceId));
        }

        if (dto.DeliveryNoteId.HasValue && dto.DeliveryNoteId.Value != Guid.Empty)
        {
            var deliveryExists = await _db.DeliveryNotes.AnyAsync(d => d.Id == dto.DeliveryNoteId.Value, ct);
            if (!deliveryExists)
                throw new ArgumentException($"Delivery note with ID {dto.DeliveryNoteId.Value} not found.", nameof(dto.DeliveryNoteId));
        }

        var returnNumber = await GenerateReturnNumberAsync(ct);

        var salesReturn = new SalesReturn(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            warehouseId: dto.WarehouseId,
            customerId: dto.CustomerId,
            returnNumber: returnNumber,
            returnDate: dto.ReturnDate,
            reason: dto.Reason,
            salesInvoiceId: dto.SalesInvoiceId,
            deliveryNoteId: dto.DeliveryNoteId,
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

                salesReturn.AddItem(
                    productId: itemDto.ProductId,
                    returnQty: itemDto.ReturnQty,
                    unitCode: itemDto.UnitCode,
                    unitPrice: itemDto.UnitPrice,
                    taxPercent: itemDto.TaxPercent,
                    secondaryQty: itemDto.SecondaryQty,
                    secondaryUnitCode: itemDto.SecondaryUnitCode ?? product.SecondaryUnitCode,
                    batchNumber: itemDto.BatchNumber
                );
            }
        }

        _db.SalesReturns.Add(salesReturn);
        await _db.SaveChangesAsync(ct);

        return await GetReturnByIdAsync(salesReturn.Id, ct);
    }

    public async Task<SalesReturnDto> CompleteReturnAsync(Guid id, CancellationToken ct = default)
    {
        var salesReturn = await _db.SalesReturns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales return {id} not found.");

        if (salesReturn.Status != SalesReturnStatus.Draft)
            throw new InvalidOperationException("Only draft returns can be completed.");

        salesReturn.Complete();
        await _db.SaveChangesAsync(ct);

        // Record stock restoration in Inventory module (BR-SALE-10)
        var productIds = salesReturn.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        foreach (var item in salesReturn.Items)
        {
            products.TryGetValue(item.ProductId, out var product);
            decimal unitCost = item.UnitPrice > 0m ? item.UnitPrice : (product?.PurchasePrice ?? 0m);

            await _stockMovementService.RecordMovementAsync(new RecordStockMovementDto(
                WarehouseId: salesReturn.WarehouseId,
                ProductId: item.ProductId,
                MovementType: MovementType.Return,
                Quantity: Math.Abs(item.ReturnQty),
                UnitCode: item.UnitCode,
                ReferenceType: "SalesReturn",
                ReferenceId: salesReturn.Id,
                ReferenceNumber: salesReturn.ReturnNumber,
                MovementDate: salesReturn.ReturnDate,
                UnitCost: unitCost,
                SecondaryQuantity: item.SecondaryQty.HasValue ? Math.Abs(item.SecondaryQty.Value) : null,
                SecondaryUnitCode: item.SecondaryUnitCode,
                BatchNumber: item.BatchNumber,
                Notes: $"Restocked via Sales Return {salesReturn.ReturnNumber}. Reason: {salesReturn.Reason}"
            ), ct);
        }

        return await GetReturnByIdAsync(salesReturn.Id, ct);
    }

    public async Task<SalesReturnDto> CancelReturnAsync(Guid id, CancellationToken ct = default)
    {
        var salesReturn = await _db.SalesReturns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales return {id} not found.");

        salesReturn.Cancel();
        await _db.SaveChangesAsync(ct);

        return await GetReturnByIdAsync(salesReturn.Id, ct);
    }

    public async Task<SalesReturnDto> GetReturnByIdAsync(Guid id, CancellationToken ct = default)
    {
        var salesReturn = await _db.SalesReturns
            .Include(r => r.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Sales return {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == salesReturn.BranchId, ct);
        var warehouse = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == salesReturn.WarehouseId, ct);
        var customer = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == salesReturn.CustomerId, ct);

        string? invoiceNumber = null;
        if (salesReturn.SalesInvoiceId.HasValue)
        {
            invoiceNumber = await _db.SalesInvoices.AsNoTracking()
                .Where(i => i.Id == salesReturn.SalesInvoiceId.Value)
                .Select(i => i.InvoiceNumber)
                .FirstOrDefaultAsync(ct);
        }

        string? deliveryNumber = null;
        if (salesReturn.DeliveryNoteId.HasValue)
        {
            deliveryNumber = await _db.DeliveryNotes.AsNoTracking()
                .Where(d => d.Id == salesReturn.DeliveryNoteId.Value)
                .Select(d => d.DeliveryNumber)
                .FirstOrDefaultAsync(ct);
        }

        var productIds = salesReturn.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = salesReturn.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new SalesReturnItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                ReturnQty: i.ReturnQty,
                UnitCode: i.UnitCode,
                UnitPrice: i.UnitPrice,
                TaxPercent: i.TaxPercent,
                CreditAmount: i.CreditAmount,
                SecondaryQty: i.SecondaryQty,
                SecondaryUnitCode: i.SecondaryUnitCode,
                BatchNumber: i.BatchNumber
            );
        }).ToList();

        return new SalesReturnDto(
            Id: salesReturn.Id,
            BranchId: salesReturn.BranchId,
            BranchName: branch?.Name,
            WarehouseId: salesReturn.WarehouseId,
            WarehouseName: warehouse?.Name,
            CustomerId: salesReturn.CustomerId,
            CustomerName: customer?.Name,
            SalesInvoiceId: salesReturn.SalesInvoiceId,
            SalesInvoiceNumber: invoiceNumber,
            DeliveryNoteId: salesReturn.DeliveryNoteId,
            DeliveryNumber: deliveryNumber,
            ReturnNumber: salesReturn.ReturnNumber,
            ReturnDate: salesReturn.ReturnDate,
            Status: salesReturn.Status,
            StatusName: salesReturn.Status.ToString(),
            SubTotal: salesReturn.SubTotal,
            TotalTaxAmount: salesReturn.TotalTaxAmount,
            TotalCreditAmount: salesReturn.TotalCreditAmount,
            Reason: salesReturn.Reason,
            Notes: salesReturn.Notes,
            CreatedAt: salesReturn.CreatedAt,
            CreatedBy: salesReturn.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<List<SalesReturnDto>> GetReturnsAsync(
        Guid? customerId = null,
        Guid? warehouseId = null,
        SalesReturnStatus? status = null,
        CancellationToken ct = default)
    {
        var query = _db.SalesReturns
            .Include(r => r.Items)
            .AsNoTracking()
            .AsQueryable();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(r => r.CustomerId == customerId.Value);

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
            query = query.Where(r => r.WarehouseId == warehouseId.Value);

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var returns = await query.OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
        if (returns.Count == 0) return [];

        var branchIds = returns.Select(r => r.BranchId).Distinct().ToList();
        var warehouseIds = returns.Select(r => r.WarehouseId).Distinct().ToList();
        var customerIds = returns.Select(r => r.CustomerId).Distinct().ToList();
        var invoiceIds = returns.Where(r => r.SalesInvoiceId.HasValue).Select(r => r.SalesInvoiceId!.Value).Distinct().ToList();
        var deliveryIds = returns.Where(r => r.DeliveryNoteId.HasValue).Select(r => r.DeliveryNoteId!.Value).Distinct().ToList();
        var productIds = returns.SelectMany(r => r.Items.Select(item => item.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var warehouses = await _tenancyDb.Warehouses.AsNoTracking().Where(w => warehouseIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, ct);
        var customers = await _masterDataDb.Parties.AsNoTracking().Where(p => customerIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var invoices = await _db.SalesInvoices.AsNoTracking().Where(i => invoiceIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var deliveries = await _db.DeliveryNotes.AsNoTracking().Where(d => deliveryIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, ct);
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        return returns.Select(r =>
        {
            branches.TryGetValue(r.BranchId, out var branch);
            warehouses.TryGetValue(r.WarehouseId, out var warehouse);
            customers.TryGetValue(r.CustomerId, out var customer);

            string? invoiceNumber = null;
            if (r.SalesInvoiceId.HasValue && invoices.TryGetValue(r.SalesInvoiceId.Value, out var invoice))
                invoiceNumber = invoice.InvoiceNumber;

            string? deliveryNumber = null;
            if (r.DeliveryNoteId.HasValue && deliveries.TryGetValue(r.DeliveryNoteId.Value, out var delivery))
                deliveryNumber = delivery.DeliveryNumber;

            var itemDtos = r.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new SalesReturnItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    ReturnQty: i.ReturnQty,
                    UnitCode: i.UnitCode,
                    UnitPrice: i.UnitPrice,
                    TaxPercent: i.TaxPercent,
                    CreditAmount: i.CreditAmount,
                    SecondaryQty: i.SecondaryQty,
                    SecondaryUnitCode: i.SecondaryUnitCode,
                    BatchNumber: i.BatchNumber
                );
            }).ToList();

            return new SalesReturnDto(
                Id: r.Id,
                BranchId: r.BranchId,
                BranchName: branch?.Name,
                WarehouseId: r.WarehouseId,
                WarehouseName: warehouse?.Name,
                CustomerId: r.CustomerId,
                CustomerName: customer?.Name,
                SalesInvoiceId: r.SalesInvoiceId,
                SalesInvoiceNumber: invoiceNumber,
                DeliveryNoteId: r.DeliveryNoteId,
                DeliveryNumber: deliveryNumber,
                ReturnNumber: r.ReturnNumber,
                ReturnDate: r.ReturnDate,
                Status: r.Status,
                StatusName: r.Status.ToString(),
                SubTotal: r.SubTotal,
                TotalTaxAmount: r.TotalTaxAmount,
                TotalCreditAmount: r.TotalCreditAmount,
                Reason: r.Reason,
                Notes: r.Notes,
                CreatedAt: r.CreatedAt,
                CreatedBy: r.CreatedBy,
                Items: itemDtos
            );
        }).ToList();
    }

    private async Task<string> GenerateReturnNumberAsync(CancellationToken ct)
    {
        var count = await _db.SalesReturns.CountAsync(ct);
        return $"SR-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";
    }
}
