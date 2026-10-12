using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Inventory.Services;

public class StockMovementService : IStockMovementService
{
    private readonly InventoryDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public StockMovementService(
        InventoryDbContext db,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<StockMovementDto> RecordMovementAsync(RecordStockMovementDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required to record stock movements.");

        var movement = new StockMovement(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            warehouseId: dto.WarehouseId,
            productId: dto.ProductId,
            movementType: dto.MovementType,
            quantity: dto.Quantity,
            unitCode: dto.UnitCode,
            referenceType: dto.ReferenceType,
            referenceId: dto.ReferenceId,
            referenceNumber: dto.ReferenceNumber,
            movementDate: dto.MovementDate,
            unitCost: dto.UnitCost,
            secondaryQuantity: dto.SecondaryQuantity,
            secondaryUnitCode: dto.SecondaryUnitCode,
            batchNumber: dto.BatchNumber,
            notes: dto.Notes
        );

        _db.StockMovements.Add(movement);
        await _db.SaveChangesAsync(ct);

        return ToDto(movement);
    }

    public async Task<decimal> GetProductStockAsync(Guid warehouseId, Guid productId, CancellationToken ct = default)
    {
        return await _db.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .SumAsync(m => m.Quantity, ct);
    }

    public async Task<WarehouseStockBalanceDto> GetProductBalanceAsync(Guid warehouseId, Guid productId, CancellationToken ct = default)
    {
        var movements = await _db.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .ToListAsync(ct);

        decimal balanceQty = movements.Sum(m => m.Quantity);
        string unitCode = movements.FirstOrDefault()?.UnitCode ?? "KG";
        decimal? secondaryBalance = movements.Any(m => m.SecondaryQuantity.HasValue)
            ? movements.Sum(m => m.SecondaryQuantity ?? 0m)
            : null;
        string? secondaryUnit = movements.FirstOrDefault(m => !string.IsNullOrEmpty(m.SecondaryUnitCode))?.SecondaryUnitCode;

        return new WarehouseStockBalanceDto(
            WarehouseId: warehouseId,
            ProductId: productId,
            BalanceQuantity: balanceQty,
            UnitCode: unitCode,
            SecondaryBalanceQuantity: secondaryBalance,
            SecondaryUnitCode: secondaryUnit
        );
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(
        Guid? warehouseId,
        Guid? productId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.StockMovements.AsNoTracking();

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
            query = query.Where(m => m.WarehouseId == warehouseId.Value);

        if (productId.HasValue && productId.Value != Guid.Empty)
            query = query.Where(m => m.ProductId == productId.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => ToDto(m))
            .ToListAsync(ct);

        return new PagedResult<StockMovementDto>(items, totalCount, page, pageSize);
    }

    private static StockMovementDto ToDto(StockMovement m) =>
        new(
            Id: m.Id,
            WarehouseId: m.WarehouseId,
            ProductId: m.ProductId,
            MovementType: m.MovementType,
            MovementTypeName: m.MovementType.ToString(),
            Quantity: m.Quantity,
            UnitCode: m.UnitCode,
            SecondaryQuantity: m.SecondaryQuantity,
            SecondaryUnitCode: m.SecondaryUnitCode,
            BatchNumber: m.BatchNumber,
            ReferenceType: m.ReferenceType,
            ReferenceId: m.ReferenceId,
            ReferenceNumber: m.ReferenceNumber,
            MovementDate: m.MovementDate,
            UnitCost: m.UnitCost,
            Notes: m.Notes,
            CreatedAt: m.CreatedAt,
            CreatedBy: m.CreatedBy
        );
}
