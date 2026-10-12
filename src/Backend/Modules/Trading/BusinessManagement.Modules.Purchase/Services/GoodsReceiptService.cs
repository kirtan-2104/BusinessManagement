using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Services;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Purchase.Services;

public class GoodsReceiptService : IGoodsReceiptService
{
    private readonly PurchaseDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly IStockMovementService _stockMovementService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public GoodsReceiptService(
        PurchaseDbContext db,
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

    public async Task<GoodsReceiptDto> CreateReceiptAsync(CreateGoodsReceiptDto dto, CancellationToken ct = default)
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

        var supplier = await _masterDataDb.Parties.FirstOrDefaultAsync(p => p.Id == dto.SupplierId, ct);
        if (supplier == null || (supplier.PartyType != PartyType.Supplier && supplier.PartyType != PartyType.Both))
            throw new ArgumentException($"Supplier with ID {dto.SupplierId} does not exist or is not a supplier.", nameof(dto.SupplierId));

        PurchaseOrder? po = null;
        if (dto.PurchaseOrderId.HasValue && dto.PurchaseOrderId.Value != Guid.Empty)
        {
            po = await _db.PurchaseOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == dto.PurchaseOrderId.Value, ct);
            if (po == null)
                throw new ArgumentException($"Purchase order {dto.PurchaseOrderId} does not exist.", nameof(dto.PurchaseOrderId));

            if (po.Status == PurchaseOrderStatus.Draft || po.Status == PurchaseOrderStatus.Cancelled)
                throw new InvalidOperationException($"Cannot create goods receipt against purchase order in {po.Status} status.");
        }

        var grnNumber = await GenerateGrnNumberAsync(ct);

        var grn = new GoodsReceiptNote(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            warehouseId: dto.WarehouseId,
            supplierId: dto.SupplierId,
            grnNumber: grnNumber,
            receivedDate: dto.ReceivedDate,
            purchaseOrderId: dto.PurchaseOrderId,
            challanNumber: dto.ChallanNumber,
            vehicleNumber: dto.VehicleNumber,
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

                grn.AddItem(
                    productId: item.ProductId,
                    receivedQty: item.ReceivedQty,
                    unitCode: string.IsNullOrWhiteSpace(item.UnitCode) ? product.BaseUnitCode : item.UnitCode,
                    receivedBags: item.ReceivedBags,
                    batchNumber: item.BatchNumber,
                    remarks: item.Remarks
                );
            }
        }

        _db.GoodsReceiptNotes.Add(grn);
        await _db.SaveChangesAsync(ct);

        return await GetReceiptByIdAsync(grn.Id, ct);
    }

    public async Task<GoodsReceiptDto> InspectReceiptAsync(Guid id, InspectGoodsReceiptDto dto, CancellationToken ct = default)
    {
        var grn = await _db.GoodsReceiptNotes
            .Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new KeyNotFoundException($"Goods receipt {id} not found.");

        grn.Inspect(
            inspectedBy: string.IsNullOrWhiteSpace(dto.InspectedBy) ? (_currentUserContext.UserId?.ToString() ?? "SYSTEM") : dto.InspectedBy,
            inspectionNotes: dto.InspectionNotes
        );

        await _db.SaveChangesAsync(ct);
        return await GetReceiptByIdAsync(grn.Id, ct);
    }

    public async Task<GoodsReceiptDto> PostReceiptAsync(Guid id, CancellationToken ct = default)
    {
        var grn = await _db.GoodsReceiptNotes
            .Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new KeyNotFoundException($"Goods receipt {id} not found.");

        var postedBy = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        grn.Post(postedBy);

        // 1. If linked to Purchase Order, update PO receipt quantities
        if (grn.PurchaseOrderId.HasValue && grn.PurchaseOrderId.Value != Guid.Empty)
        {
            var po = await _db.PurchaseOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == grn.PurchaseOrderId.Value, ct);

            if (po != null)
            {
                foreach (var item in grn.Items)
                {
                    po.RecordItemReceipt(item.ProductId, item.ReceivedQty);
                }
            }
        }

        await _db.SaveChangesAsync(ct);

        // 2. Commit immutable stock ledger movements in Inventory module
        var productIds = grn.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        foreach (var item in grn.Items)
        {
            products.TryGetValue(item.ProductId, out var product);
            decimal unitCost = product?.PurchasePrice ?? 0m;

            await _stockMovementService.RecordMovementAsync(new RecordStockMovementDto(
                WarehouseId: grn.WarehouseId,
                ProductId: item.ProductId,
                MovementType: MovementType.PurchaseReceipt,
                Quantity: item.ReceivedQty,
                UnitCode: item.UnitCode,
                ReferenceType: "GoodsReceiptNote",
                ReferenceId: grn.Id,
                ReferenceNumber: grn.GrnNumber,
                MovementDate: grn.ReceivedDate,
                UnitCost: unitCost,
                SecondaryQuantity: item.ReceivedBags,
                SecondaryUnitCode: product?.SecondaryUnitCode ?? "BAG",
                BatchNumber: item.BatchNumber,
                Notes: $"Receipt via GRN {grn.GrnNumber}. Challan: {grn.ChallanNumber}"
            ), ct);
        }

        return await GetReceiptByIdAsync(grn.Id, ct);
    }

    public async Task<GoodsReceiptDto> CancelReceiptAsync(Guid id, CancellationToken ct = default)
    {
        var grn = await _db.GoodsReceiptNotes
            .Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new KeyNotFoundException($"Goods receipt {id} not found.");

        grn.Cancel();
        await _db.SaveChangesAsync(ct);

        return await GetReceiptByIdAsync(grn.Id, ct);
    }

    public async Task<GoodsReceiptDto> GetReceiptByIdAsync(Guid id, CancellationToken ct = default)
    {
        var grn = await _db.GoodsReceiptNotes
            .Include(g => g.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new KeyNotFoundException($"Goods receipt {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == grn.BranchId, ct);
        var warehouse = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == grn.WarehouseId, ct);
        var supplier = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == grn.SupplierId, ct);

        string? poNumber = null;
        if (grn.PurchaseOrderId.HasValue)
        {
            poNumber = await _db.PurchaseOrders.AsNoTracking()
                .Where(o => o.Id == grn.PurchaseOrderId.Value)
                .Select(o => o.OrderNumber)
                .FirstOrDefaultAsync(ct);
        }

        var productIds = grn.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = grn.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new GoodsReceiptItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                ReceivedQty: i.ReceivedQty,
                UnitCode: i.UnitCode,
                ReceivedBags: i.ReceivedBags,
                BatchNumber: i.BatchNumber,
                Remarks: i.Remarks
            );
        }).ToList();

        return new GoodsReceiptDto(
            Id: grn.Id,
            BranchId: grn.BranchId,
            BranchName: branch?.Name,
            WarehouseId: grn.WarehouseId,
            WarehouseName: warehouse?.Name,
            SupplierId: grn.SupplierId,
            SupplierName: supplier?.Name,
            PurchaseOrderId: grn.PurchaseOrderId,
            PurchaseOrderNumber: poNumber,
            GrnNumber: grn.GrnNumber,
            ReceivedDate: grn.ReceivedDate,
            ChallanNumber: grn.ChallanNumber,
            VehicleNumber: grn.VehicleNumber,
            Status: grn.Status,
            StatusName: grn.Status.ToString(),
            InspectedBy: grn.InspectedBy,
            InspectionNotes: grn.InspectionNotes,
            PostedAt: grn.PostedAt,
            PostedBy: grn.PostedBy,
            Notes: grn.Notes,
            CreatedAt: grn.CreatedAt,
            CreatedBy: grn.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<PagedResult<GoodsReceiptDto>> GetReceiptsAsync(
        Guid? supplierId,
        Guid? warehouseId,
        GoodsReceiptStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.GoodsReceiptNotes.AsNoTracking();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(g => g.SupplierId == supplierId.Value);

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
            query = query.Where(g => g.WarehouseId == warehouseId.Value);

        if (status.HasValue)
            query = query.Where(g => g.Status == status.Value);

        var total = await query.CountAsync(ct);
        var receipts = await query
            .OrderByDescending(g => g.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(g => g.Items)
            .ToListAsync(ct);

        var branchIds = receipts.Select(r => r.BranchId).Distinct().ToList();
        var warehouseIds = receipts.Select(r => r.WarehouseId).Distinct().ToList();
        var supplierIds = receipts.Select(r => r.SupplierId).Distinct().ToList();
        var poIds = receipts.Where(r => r.PurchaseOrderId.HasValue).Select(r => r.PurchaseOrderId!.Value).Distinct().ToList();
        var productIds = receipts.SelectMany(r => r.Items.Select(i => i.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var warehouses = await _tenancyDb.Warehouses.AsNoTracking().Where(w => warehouseIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, ct);
        var suppliers = await _masterDataDb.Parties.AsNoTracking().Where(s => supplierIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
        var poNumbers = await _db.PurchaseOrders.AsNoTracking().Where(o => poIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.OrderNumber, ct);
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var dtos = receipts.Select(r =>
        {
            branches.TryGetValue(r.BranchId, out var branch);
            warehouses.TryGetValue(r.WarehouseId, out var warehouse);
            suppliers.TryGetValue(r.SupplierId, out var supplier);
            string? poNum = r.PurchaseOrderId.HasValue && poNumbers.TryGetValue(r.PurchaseOrderId.Value, out var pn) ? pn : null;

            var itemDtos = r.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new GoodsReceiptItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    ReceivedQty: i.ReceivedQty,
                    UnitCode: i.UnitCode,
                    ReceivedBags: i.ReceivedBags,
                    BatchNumber: i.BatchNumber,
                    Remarks: i.Remarks
                );
            }).ToList();

            return new GoodsReceiptDto(
                Id: r.Id,
                BranchId: r.BranchId,
                BranchName: branch?.Name,
                WarehouseId: r.WarehouseId,
                WarehouseName: warehouse?.Name,
                SupplierId: r.SupplierId,
                SupplierName: supplier?.Name,
                PurchaseOrderId: r.PurchaseOrderId,
                PurchaseOrderNumber: poNum,
                GrnNumber: r.GrnNumber,
                ReceivedDate: r.ReceivedDate,
                ChallanNumber: r.ChallanNumber,
                VehicleNumber: r.VehicleNumber,
                Status: r.Status,
                StatusName: r.Status.ToString(),
                InspectedBy: r.InspectedBy,
                InspectionNotes: r.InspectionNotes,
                PostedAt: r.PostedAt,
                PostedBy: r.PostedBy,
                Notes: r.Notes,
                CreatedAt: r.CreatedAt,
                CreatedBy: r.CreatedBy,
                Items: itemDtos
            );
        }).ToList();

        return new PagedResult<GoodsReceiptDto>(dtos, total, page, pageSize);
    }

    private async Task<string> GenerateGrnNumberAsync(CancellationToken ct)
    {
        var prefix = $"GRN-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.GoodsReceiptNotes
            .IgnoreQueryFilters()
            .Where(g => g.TenantId == _tenantContext.TenantId && g.GrnNumber.StartsWith(prefix))
            .OrderByDescending(g => g.GrnNumber)
            .Select(g => g.GrnNumber)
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
