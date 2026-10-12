using BusinessManagement.Finance.Tax;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Purchase.Services;

public class PurchaseBillService : IPurchaseBillService
{
    private readonly PurchaseDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITaxCalculator _taxCalculator;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public PurchaseBillService(
        PurchaseDbContext db,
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

    public async Task<PurchaseBillDto> CreateBillAsync(CreatePurchaseBillDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branch = await _tenancyDb.Branches.FirstOrDefaultAsync(b => b.Id == dto.BranchId, ct)
            ?? throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var supplier = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.SupplierId, ct);
        if (supplier == null || (supplier.PartyType != PartyType.Supplier && supplier.PartyType != PartyType.Both))
            throw new ArgumentException($"Supplier with ID {dto.SupplierId} does not exist or is not a supplier.", nameof(dto.SupplierId));

        // Duplicate Invoice Check
        var normalizedInvoiceNum = dto.SupplierInvoiceNumber.Trim();
        var isDuplicate = await _db.PurchaseBills
            .AnyAsync(b => b.SupplierId == dto.SupplierId && b.SupplierInvoiceNumber == normalizedInvoiceNum, ct);

        if (isDuplicate)
        {
            throw new InvalidOperationException(
                $"Supplier invoice number '{normalizedInvoiceNum}' already exists for supplier '{supplier.Name}'. Duplicate invoices are not allowed.");
        }

        var billNumber = await GenerateBillNumberAsync(ct);

        var bill = new PurchaseBill(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            supplierId: dto.SupplierId,
            billNumber: billNumber,
            supplierInvoiceNumber: normalizedInvoiceNum,
            billDate: dto.BillDate,
            dueDate: dto.DueDate,
            goodsReceiptNoteId: dto.GoodsReceiptNoteId,
            purchaseOrderId: dto.PurchaseOrderId,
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

                decimal gross = Math.Round(item.Quantity * item.UnitPrice, 2);
                decimal discountAmount = Math.Round(gross * (item.DiscountPercent / 100m), 2);
                decimal taxable = gross - discountAmount;
                decimal taxRate = item.TaxPercent > 0 ? item.TaxPercent : product.GstRatePercent;

                var taxResult = _taxCalculator.CalculateTax(
                    taxableAmount: taxable,
                    gstRatePercent: taxRate,
                    partyStateCode: supplier.StateCode,
                    branchStateCode: branch.StateCode
                );

                bill.AddItem(
                    productId: item.ProductId,
                    quantity: item.Quantity,
                    unitCode: string.IsNullOrWhiteSpace(item.UnitCode) ? product.BaseUnitCode : item.UnitCode,
                    unitPrice: item.UnitPrice,
                    discountPercent: item.DiscountPercent,
                    taxPercent: taxRate,
                    cgstAmount: taxResult.CgstAmount,
                    sgstAmount: taxResult.SgstAmount,
                    igstAmount: taxResult.IgstAmount
                );
            }
        }

        _db.PurchaseBills.Add(bill);
        await _db.SaveChangesAsync(ct);

        return await GetBillByIdAsync(bill.Id, ct);
    }

    public async Task<PurchaseBillDto> PostBillAsync(Guid id, CancellationToken ct = default)
    {
        var bill = await _db.PurchaseBills
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase bill {id} not found.");

        var postedBy = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        bill.Post(postedBy);

        await _db.SaveChangesAsync(ct);
        return await GetBillByIdAsync(bill.Id, ct);
    }

    public async Task<PurchaseBillDto> CancelBillAsync(Guid id, CancellationToken ct = default)
    {
        var bill = await _db.PurchaseBills
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase bill {id} not found.");

        bill.Cancel();
        await _db.SaveChangesAsync(ct);

        return await GetBillByIdAsync(bill.Id, ct);
    }

    public async Task<PurchaseBillDto> GetBillByIdAsync(Guid id, CancellationToken ct = default)
    {
        var bill = await _db.PurchaseBills
            .Include(b => b.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new KeyNotFoundException($"Purchase bill {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bill.BranchId, ct);
        var supplier = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == bill.SupplierId, ct);

        string? grnNumber = null;
        if (bill.GoodsReceiptNoteId.HasValue)
        {
            grnNumber = await _db.GoodsReceiptNotes.AsNoTracking()
                .Where(g => g.Id == bill.GoodsReceiptNoteId.Value)
                .Select(g => g.GrnNumber)
                .FirstOrDefaultAsync(ct);
        }

        string? poNumber = null;
        if (bill.PurchaseOrderId.HasValue)
        {
            poNumber = await _db.PurchaseOrders.AsNoTracking()
                .Where(o => o.Id == bill.PurchaseOrderId.Value)
                .Select(o => o.OrderNumber)
                .FirstOrDefaultAsync(ct);
        }

        var productIds = bill.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = bill.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new PurchaseBillItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                Quantity: i.Quantity,
                UnitCode: i.UnitCode,
                UnitPrice: i.UnitPrice,
                DiscountPercent: i.DiscountPercent,
                TaxPercent: i.TaxPercent,
                LineTotalBeforeTax: i.LineTotalBeforeTax,
                CgstAmount: i.CgstAmount,
                SgstAmount: i.SgstAmount,
                IgstAmount: i.IgstAmount,
                TotalTaxAmount: i.TotalTaxAmount,
                LineTotal: i.LineTotal
            );
        }).ToList();

        return new PurchaseBillDto(
            Id: bill.Id,
            BranchId: bill.BranchId,
            BranchName: branch?.Name,
            SupplierId: bill.SupplierId,
            SupplierName: supplier?.Name,
            GoodsReceiptNoteId: bill.GoodsReceiptNoteId,
            GoodsReceiptNumber: grnNumber,
            PurchaseOrderId: bill.PurchaseOrderId,
            PurchaseOrderNumber: poNumber,
            BillNumber: bill.BillNumber,
            SupplierInvoiceNumber: bill.SupplierInvoiceNumber,
            BillDate: bill.BillDate,
            DueDate: bill.DueDate,
            Currency: bill.Currency,
            Status: bill.Status,
            StatusName: bill.Status.ToString(),
            SubTotal: bill.SubTotal,
            CgstAmount: bill.CgstAmount,
            SgstAmount: bill.SgstAmount,
            IgstAmount: bill.IgstAmount,
            TotalTaxAmount: bill.TotalTaxAmount,
            TotalAmount: bill.TotalAmount,
            PaidAmount: bill.PaidAmount,
            BalanceDue: bill.BalanceDue,
            PostedAt: bill.PostedAt,
            PostedBy: bill.PostedBy,
            Notes: bill.Notes,
            CreatedAt: bill.CreatedAt,
            CreatedBy: bill.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<PagedResult<PurchaseBillDto>> GetBillsAsync(
        Guid? supplierId,
        PurchaseBillStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.PurchaseBills.AsNoTracking();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(b => b.SupplierId == supplierId.Value);

        if (status.HasValue)
            query = query.Where(b => b.Status == status.Value);

        var total = await query.CountAsync(ct);
        var bills = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(b => b.Items)
            .ToListAsync(ct);

        var branchIds = bills.Select(b => b.BranchId).Distinct().ToList();
        var supplierIds = bills.Select(b => b.SupplierId).Distinct().ToList();
        var grnIds = bills.Where(b => b.GoodsReceiptNoteId.HasValue).Select(b => b.GoodsReceiptNoteId!.Value).Distinct().ToList();
        var poIds = bills.Where(b => b.PurchaseOrderId.HasValue).Select(b => b.PurchaseOrderId!.Value).Distinct().ToList();
        var productIds = bills.SelectMany(b => b.Items.Select(i => i.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var suppliers = await _masterDataDb.Parties.AsNoTracking().Where(s => supplierIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
        var grnNumbers = await _db.GoodsReceiptNotes.AsNoTracking().Where(g => grnIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id, g => g.GrnNumber, ct);
        var poNumbers = await _db.PurchaseOrders.AsNoTracking().Where(o => poIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.OrderNumber, ct);
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var dtos = bills.Select(b =>
        {
            branches.TryGetValue(b.BranchId, out var branch);
            suppliers.TryGetValue(b.SupplierId, out var supplier);
            string? grnNum = b.GoodsReceiptNoteId.HasValue && grnNumbers.TryGetValue(b.GoodsReceiptNoteId.Value, out var gn) ? gn : null;
            string? poNum = b.PurchaseOrderId.HasValue && poNumbers.TryGetValue(b.PurchaseOrderId.Value, out var pn) ? pn : null;

            var itemDtos = b.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new PurchaseBillItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    Quantity: i.Quantity,
                    UnitCode: i.UnitCode,
                    UnitPrice: i.UnitPrice,
                    DiscountPercent: i.DiscountPercent,
                    TaxPercent: i.TaxPercent,
                    LineTotalBeforeTax: i.LineTotalBeforeTax,
                    CgstAmount: i.CgstAmount,
                    SgstAmount: i.SgstAmount,
                    IgstAmount: i.IgstAmount,
                    TotalTaxAmount: i.TotalTaxAmount,
                    LineTotal: i.LineTotal
                );
            }).ToList();

            return new PurchaseBillDto(
                Id: b.Id,
                BranchId: b.BranchId,
                BranchName: branch?.Name,
                SupplierId: b.SupplierId,
                SupplierName: supplier?.Name,
                GoodsReceiptNoteId: b.GoodsReceiptNoteId,
                GoodsReceiptNumber: grnNum,
                PurchaseOrderId: b.PurchaseOrderId,
                PurchaseOrderNumber: poNum,
                BillNumber: b.BillNumber,
                SupplierInvoiceNumber: b.SupplierInvoiceNumber,
                BillDate: b.BillDate,
                DueDate: b.DueDate,
                Currency: b.Currency,
                Status: b.Status,
                StatusName: b.Status.ToString(),
                SubTotal: b.SubTotal,
                CgstAmount: b.CgstAmount,
                SgstAmount: b.SgstAmount,
                IgstAmount: b.IgstAmount,
                TotalTaxAmount: b.TotalTaxAmount,
                TotalAmount: b.TotalAmount,
                PaidAmount: b.PaidAmount,
                BalanceDue: b.BalanceDue,
                PostedAt: b.PostedAt,
                PostedBy: b.PostedBy,
                Notes: b.Notes,
                CreatedAt: b.CreatedAt,
                CreatedBy: b.CreatedBy,
                Items: itemDtos
            );
        }).ToList();

        return new PagedResult<PurchaseBillDto>(dtos, total, page, pageSize);
    }

    private async Task<string> GenerateBillNumberAsync(CancellationToken ct)
    {
        var prefix = $"BILL-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.PurchaseBills
            .IgnoreQueryFilters()
            .Where(b => b.TenantId == _tenantContext.TenantId && b.BillNumber.StartsWith(prefix))
            .OrderByDescending(b => b.BillNumber)
            .Select(b => b.BillNumber)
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
