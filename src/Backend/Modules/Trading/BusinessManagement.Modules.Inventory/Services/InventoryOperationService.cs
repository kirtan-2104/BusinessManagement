using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Inventory.Services;

public class InventoryOperationService : IInventoryOperationService
{
    private readonly InventoryDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public InventoryOperationService(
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

    public async Task<WarehouseTransferDto> CreateTransferAsync(CreateWarehouseTransferDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        if (dto.SourceWarehouseId == dto.DestinationWarehouseId)
            throw new ArgumentException("Source and Destination warehouses cannot be the same.");

        var sourceWh = await _tenancyDb.Warehouses.FirstOrDefaultAsync(w => w.Id == dto.SourceWarehouseId, ct)
            ?? throw new ArgumentException($"Source warehouse {dto.SourceWarehouseId} not found.", nameof(dto.SourceWarehouseId));

        var destWh = await _tenancyDb.Warehouses.FirstOrDefaultAsync(w => w.Id == dto.DestinationWarehouseId, ct)
            ?? throw new ArgumentException($"Destination warehouse {dto.DestinationWarehouseId} not found.", nameof(dto.DestinationWarehouseId));

        if (dto.Items == null || dto.Items.Count == 0)
            throw new ArgumentException("At least one item must be included in the transfer.");

        var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // Check stock availability at source warehouse for each item
        foreach (var item in dto.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                throw new ArgumentException($"Product {item.ProductId} not found.");

            if (item.Quantity <= 0)
                throw new ArgumentException($"Transfer quantity for product {product.Name} must be positive.");

            var currentStock = await _db.StockMovements
                .Where(m => m.WarehouseId == dto.SourceWarehouseId && m.ProductId == item.ProductId)
                .SumAsync(m => m.Quantity, ct);

            if (currentStock < item.Quantity && !product.AllowNegativeStock)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for product '{product.Name}' in source warehouse '{sourceWh.Name}'. " +
                    $"Available: {currentStock:F2} {product.BaseUnitCode}, Requested: {item.Quantity:F2} {product.BaseUnitCode}.");
            }
        }

        var transferNumber = await GenerateTransferNumberAsync(ct);

        var transfer = new WarehouseTransfer(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            transferNumber: transferNumber,
            sourceWarehouseId: dto.SourceWarehouseId,
            destinationWarehouseId: dto.DestinationWarehouseId,
            transferDate: dto.TransferDate,
            notes: dto.Notes
        );

        foreach (var item in dto.Items)
        {
            var product = products[item.ProductId];
            var unitCode = string.IsNullOrWhiteSpace(item.UnitCode) ? product.BaseUnitCode : item.UnitCode;

            transfer.AddItem(
                productId: item.ProductId,
                quantity: item.Quantity,
                unitCode: unitCode,
                secondaryQuantity: item.SecondaryQuantity,
                secondaryUnitCode: item.SecondaryUnitCode ?? product.SecondaryUnitCode,
                batchNumber: item.BatchNumber
            );

            // 1. Outward movement from source warehouse (negative)
            var movementOut = new StockMovement(
                id: Guid.NewGuid(),
                tenantId: tenantId,
                warehouseId: dto.SourceWarehouseId,
                productId: item.ProductId,
                movementType: MovementType.TransferOut,
                quantity: -item.Quantity,
                unitCode: unitCode,
                referenceType: "WarehouseTransfer",
                referenceId: transfer.Id,
                referenceNumber: transfer.TransferNumber,
                movementDate: dto.TransferDate,
                unitCost: product.PurchasePrice,
                secondaryQuantity: item.SecondaryQuantity.HasValue ? -item.SecondaryQuantity.Value : null,
                secondaryUnitCode: item.SecondaryUnitCode ?? product.SecondaryUnitCode,
                batchNumber: item.BatchNumber,
                notes: $"Transfer to {destWh.Name}. {dto.Notes}"
            );

            // 2. Inward movement into destination warehouse (positive)
            var movementIn = new StockMovement(
                id: Guid.NewGuid(),
                tenantId: tenantId,
                warehouseId: dto.DestinationWarehouseId,
                productId: item.ProductId,
                movementType: MovementType.TransferIn,
                quantity: item.Quantity,
                unitCode: unitCode,
                referenceType: "WarehouseTransfer",
                referenceId: transfer.Id,
                referenceNumber: transfer.TransferNumber,
                movementDate: dto.TransferDate,
                unitCost: product.PurchasePrice,
                secondaryQuantity: item.SecondaryQuantity,
                secondaryUnitCode: item.SecondaryUnitCode ?? product.SecondaryUnitCode,
                batchNumber: item.BatchNumber,
                notes: $"Transfer from {sourceWh.Name}. {dto.Notes}"
            );

            _db.StockMovements.Add(movementOut);
            _db.StockMovements.Add(movementIn);
        }

        _db.WarehouseTransfers.Add(transfer);
        await _db.SaveChangesAsync(ct);

        return await GetTransferByIdAsync(transfer.Id, ct);
    }

    public async Task<WarehouseTransferDto> GetTransferByIdAsync(Guid id, CancellationToken ct = default)
    {
        var transfer = await _db.WarehouseTransfers
            .Include(t => t.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Warehouse transfer {id} not found.");

        var sourceWh = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == transfer.SourceWarehouseId, ct);
        var destWh = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == transfer.DestinationWarehouseId, ct);

        var productIds = transfer.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = transfer.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new WarehouseTransferItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                Quantity: i.Quantity,
                UnitCode: i.UnitCode,
                SecondaryQuantity: i.SecondaryQuantity,
                SecondaryUnitCode: i.SecondaryUnitCode,
                BatchNumber: i.BatchNumber
            );
        }).ToList();

        return new WarehouseTransferDto(
            Id: transfer.Id,
            TransferNumber: transfer.TransferNumber,
            SourceWarehouseId: transfer.SourceWarehouseId,
            SourceWarehouseName: sourceWh?.Name,
            DestinationWarehouseId: transfer.DestinationWarehouseId,
            DestinationWarehouseName: destWh?.Name,
            TransferDate: transfer.TransferDate,
            Status: transfer.Status,
            StatusName: transfer.Status.ToString(),
            Notes: transfer.Notes,
            CreatedAt: transfer.CreatedAt,
            CreatedBy: transfer.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<PagedResult<WarehouseTransferDto>> GetTransfersAsync(
        Guid? sourceWarehouseId,
        Guid? destinationWarehouseId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.WarehouseTransfers.AsNoTracking();

        if (sourceWarehouseId.HasValue && sourceWarehouseId.Value != Guid.Empty)
            query = query.Where(t => t.SourceWarehouseId == sourceWarehouseId.Value);

        if (destinationWarehouseId.HasValue && destinationWarehouseId.Value != Guid.Empty)
            query = query.Where(t => t.DestinationWarehouseId == destinationWarehouseId.Value);

        var total = await query.CountAsync(ct);
        var transfers = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(t => t.Items)
            .ToListAsync(ct);

        var whIds = transfers.Select(t => t.SourceWarehouseId).Concat(transfers.Select(t => t.DestinationWarehouseId)).Distinct().ToList();
        var warehouses = await _tenancyDb.Warehouses.AsNoTracking().Where(w => whIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, ct);

        var prodIds = transfers.SelectMany(t => t.Items.Select(i => i.ProductId)).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => prodIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var dtos = transfers.Select(t =>
        {
            warehouses.TryGetValue(t.SourceWarehouseId, out var sWh);
            warehouses.TryGetValue(t.DestinationWarehouseId, out var dWh);

            var itemDtos = t.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new WarehouseTransferItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    Quantity: i.Quantity,
                    UnitCode: i.UnitCode,
                    SecondaryQuantity: i.SecondaryQuantity,
                    SecondaryUnitCode: i.SecondaryUnitCode,
                    BatchNumber: i.BatchNumber
                );
            }).ToList();

            return new WarehouseTransferDto(
                Id: t.Id,
                TransferNumber: t.TransferNumber,
                SourceWarehouseId: t.SourceWarehouseId,
                SourceWarehouseName: sWh?.Name,
                DestinationWarehouseId: t.DestinationWarehouseId,
                DestinationWarehouseName: dWh?.Name,
                TransferDate: t.TransferDate,
                Status: t.Status,
                StatusName: t.Status.ToString(),
                Notes: t.Notes,
                CreatedAt: t.CreatedAt,
                CreatedBy: t.CreatedBy,
                Items: itemDtos
            );
        }).ToList();

        return new PagedResult<WarehouseTransferDto>(dtos, total, page, pageSize);
    }

    public async Task<StockAdjustmentDto> CreateAdjustmentAsync(CreateStockAdjustmentDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var warehouse = await _tenancyDb.Warehouses.FirstOrDefaultAsync(w => w.Id == dto.WarehouseId, ct)
            ?? throw new ArgumentException($"Warehouse {dto.WarehouseId} not found.", nameof(dto.WarehouseId));

        if (dto.Items == null || dto.Items.Count == 0)
            throw new ArgumentException("At least one item must be included in the stock adjustment.");

        var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // Check stock availability if any item has negative adjustment (reduction)
        foreach (var item in dto.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                throw new ArgumentException($"Product {item.ProductId} not found.");

            if (item.QuantityChange == 0)
                throw new ArgumentException($"QuantityChange for product {product.Name} cannot be zero.");

            if (item.QuantityChange < 0 && !product.AllowNegativeStock)
            {
                var currentStock = await _db.StockMovements
                    .Where(m => m.WarehouseId == dto.WarehouseId && m.ProductId == item.ProductId)
                    .SumAsync(m => m.Quantity, ct);

                if (currentStock + item.QuantityChange < 0)
                {
                    throw new InvalidOperationException(
                        $"Stock adjustment would cause negative stock for product '{product.Name}' in warehouse '{warehouse.Name}'. " +
                        $"Available: {currentStock:F2} {product.BaseUnitCode}, Reduction: {Math.Abs(item.QuantityChange):F2} {product.BaseUnitCode}.");
                }
            }
        }

        var adjustmentNumber = await GenerateAdjustmentNumberAsync(ct);

        var adjustment = new StockAdjustment(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            adjustmentNumber: adjustmentNumber,
            warehouseId: dto.WarehouseId,
            adjustmentDate: dto.AdjustmentDate,
            reason: dto.Reason,
            reasonDetails: dto.ReasonDetails,
            notes: dto.Notes
        );

        foreach (var item in dto.Items)
        {
            var product = products[item.ProductId];
            var unitCode = string.IsNullOrWhiteSpace(item.UnitCode) ? product.BaseUnitCode : item.UnitCode;
            var unitCost = item.UnitCost > 0 ? item.UnitCost : product.PurchasePrice;

            adjustment.AddItem(
                productId: item.ProductId,
                quantityChange: item.QuantityChange,
                unitCode: unitCode,
                secondaryQuantityChange: item.SecondaryQuantityChange,
                secondaryUnitCode: item.SecondaryUnitCode ?? product.SecondaryUnitCode,
                batchNumber: item.BatchNumber,
                unitCost: unitCost,
                lineNotes: item.LineNotes
            );

            // Record authoritative StockMovement
            var movement = new StockMovement(
                id: Guid.NewGuid(),
                tenantId: tenantId,
                warehouseId: dto.WarehouseId,
                productId: item.ProductId,
                movementType: MovementType.Adjustment,
                quantity: item.QuantityChange,
                unitCode: unitCode,
                referenceType: "StockAdjustment",
                referenceId: adjustment.Id,
                referenceNumber: adjustment.AdjustmentNumber,
                movementDate: dto.AdjustmentDate,
                unitCost: unitCost,
                secondaryQuantity: item.SecondaryQuantityChange,
                secondaryUnitCode: item.SecondaryUnitCode ?? product.SecondaryUnitCode,
                batchNumber: item.BatchNumber,
                notes: $"{dto.Reason}: {item.LineNotes ?? dto.ReasonDetails ?? dto.Notes}"
            );

            _db.StockMovements.Add(movement);
        }

        _db.StockAdjustments.Add(adjustment);
        await _db.SaveChangesAsync(ct);

        return await GetAdjustmentByIdAsync(adjustment.Id, ct);
    }

    public async Task<StockAdjustmentDto> GetAdjustmentByIdAsync(Guid id, CancellationToken ct = default)
    {
        var adjustment = await _db.StockAdjustments
            .Include(a => a.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new KeyNotFoundException($"Stock adjustment {id} not found.");

        var warehouse = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == adjustment.WarehouseId, ct);

        var productIds = adjustment.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = adjustment.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new StockAdjustmentItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                QuantityChange: i.QuantityChange,
                UnitCode: i.UnitCode,
                SecondaryQuantityChange: i.SecondaryQuantityChange,
                SecondaryUnitCode: i.SecondaryUnitCode,
                BatchNumber: i.BatchNumber,
                UnitCost: i.UnitCost,
                LineNotes: i.LineNotes
            );
        }).ToList();

        return new StockAdjustmentDto(
            Id: adjustment.Id,
            AdjustmentNumber: adjustment.AdjustmentNumber,
            WarehouseId: adjustment.WarehouseId,
            WarehouseName: warehouse?.Name,
            AdjustmentDate: adjustment.AdjustmentDate,
            Reason: adjustment.Reason,
            ReasonName: adjustment.Reason.ToString(),
            ReasonDetails: adjustment.ReasonDetails,
            Status: adjustment.Status,
            StatusName: adjustment.Status.ToString(),
            Notes: adjustment.Notes,
            CreatedAt: adjustment.CreatedAt,
            CreatedBy: adjustment.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<PagedResult<StockAdjustmentDto>> GetAdjustmentsAsync(
        Guid? warehouseId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.StockAdjustments.AsNoTracking();

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
            query = query.Where(a => a.WarehouseId == warehouseId.Value);

        var total = await query.CountAsync(ct);
        var adjustments = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(a => a.Items)
            .ToListAsync(ct);

        var whIds = adjustments.Select(a => a.WarehouseId).Distinct().ToList();
        var warehouses = await _tenancyDb.Warehouses.AsNoTracking().Where(w => whIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, ct);

        var prodIds = adjustments.SelectMany(a => a.Items.Select(i => i.ProductId)).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => prodIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var dtos = adjustments.Select(a =>
        {
            warehouses.TryGetValue(a.WarehouseId, out var wh);

            var itemDtos = a.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new StockAdjustmentItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    QuantityChange: i.QuantityChange,
                    UnitCode: i.UnitCode,
                    SecondaryQuantityChange: i.SecondaryQuantityChange,
                    SecondaryUnitCode: i.SecondaryUnitCode,
                    BatchNumber: i.BatchNumber,
                    UnitCost: i.UnitCost,
                    LineNotes: i.LineNotes
                );
            }).ToList();

            return new StockAdjustmentDto(
                Id: a.Id,
                AdjustmentNumber: a.AdjustmentNumber,
                WarehouseId: a.WarehouseId,
                WarehouseName: wh?.Name,
                AdjustmentDate: a.AdjustmentDate,
                Reason: a.Reason,
                ReasonName: a.Reason.ToString(),
                ReasonDetails: a.ReasonDetails,
                Status: a.Status,
                StatusName: a.Status.ToString(),
                Notes: a.Notes,
                CreatedAt: a.CreatedAt,
                CreatedBy: a.CreatedBy,
                Items: itemDtos
            );
        }).ToList();

        return new PagedResult<StockAdjustmentDto>(dtos, total, page, pageSize);
    }

    public async Task<StockMovementDto> RecordOpeningBalanceAsync(RecordOpeningBalanceDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var warehouse = await _tenancyDb.Warehouses.FirstOrDefaultAsync(w => w.Id == dto.WarehouseId, ct)
            ?? throw new ArgumentException($"Warehouse {dto.WarehouseId} not found.", nameof(dto.WarehouseId));

        var product = await _masterDataDb.Products.FirstOrDefaultAsync(p => p.Id == dto.ProductId, ct)
            ?? throw new ArgumentException($"Product {dto.ProductId} not found.", nameof(dto.ProductId));

        if (dto.Quantity <= 0)
            throw new ArgumentException("Opening balance quantity must be positive.", nameof(dto.Quantity));

        var movementDate = dto.AsOfDate ?? DateTime.UtcNow;
        var unitCost = dto.UnitCost > 0 ? dto.UnitCost : product.PurchasePrice;
        var unitCode = string.IsNullOrWhiteSpace(dto.UnitCode) ? product.BaseUnitCode : dto.UnitCode;
        var refNumber = $"OB-{warehouse.Code}-{product.Code}";

        var movement = new StockMovement(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            warehouseId: dto.WarehouseId,
            productId: dto.ProductId,
            movementType: MovementType.OpeningBalance,
            quantity: dto.Quantity,
            unitCode: unitCode,
            referenceType: "OpeningBalance",
            referenceId: Guid.NewGuid(),
            referenceNumber: refNumber,
            movementDate: movementDate,
            unitCost: unitCost,
            secondaryQuantity: dto.SecondaryQuantity,
            secondaryUnitCode: dto.SecondaryUnitCode ?? product.SecondaryUnitCode,
            batchNumber: dto.BatchNumber,
            notes: dto.Notes ?? $"Opening balance for {product.Name} at {warehouse.Name}"
        );

        _db.StockMovements.Add(movement);
        await _db.SaveChangesAsync(ct);

        return new StockMovementDto(
            Id: movement.Id,
            WarehouseId: movement.WarehouseId,
            ProductId: movement.ProductId,
            MovementType: movement.MovementType,
            MovementTypeName: movement.MovementType.ToString(),
            Quantity: movement.Quantity,
            UnitCode: movement.UnitCode,
            SecondaryQuantity: movement.SecondaryQuantity,
            SecondaryUnitCode: movement.SecondaryUnitCode,
            BatchNumber: movement.BatchNumber,
            ReferenceType: movement.ReferenceType,
            ReferenceId: movement.ReferenceId,
            ReferenceNumber: movement.ReferenceNumber,
            MovementDate: movement.MovementDate,
            UnitCost: movement.UnitCost,
            Notes: movement.Notes,
            CreatedAt: movement.CreatedAt,
            CreatedBy: movement.CreatedBy
        );
    }

    private async Task<string> GenerateTransferNumberAsync(CancellationToken ct)
    {
        var prefix = $"WT-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.WarehouseTransfers
            .IgnoreQueryFilters()
            .Where(t => t.TenantId == _tenantContext.TenantId && t.TransferNumber.StartsWith(prefix))
            .OrderByDescending(t => t.TransferNumber)
            .Select(t => t.TransferNumber)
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

    private async Task<string> GenerateAdjustmentNumberAsync(CancellationToken ct)
    {
        var prefix = $"ADJ-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.StockAdjustments
            .IgnoreQueryFilters()
            .Where(a => a.TenantId == _tenantContext.TenantId && a.AdjustmentNumber.StartsWith(prefix))
            .OrderByDescending(a => a.AdjustmentNumber)
            .Select(a => a.AdjustmentNumber)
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
