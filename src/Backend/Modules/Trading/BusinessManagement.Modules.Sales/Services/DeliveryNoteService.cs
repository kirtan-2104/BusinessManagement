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

public class DeliveryNoteService : IDeliveryNoteService
{
    private readonly SalesDbContext _db;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly TenancyDbContext _tenancyDb;
    private readonly IStockMovementService _stockMovementService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public DeliveryNoteService(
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

    public async Task<DeliveryNoteDto> CreateDeliveryNoteAsync(CreateDeliveryNoteDto dto, CancellationToken ct = default)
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

        if (dto.SalesOrderId.HasValue && dto.SalesOrderId.Value != Guid.Empty)
        {
            var orderExists = await _db.SalesOrders.AnyAsync(o => o.Id == dto.SalesOrderId.Value, ct);
            if (!orderExists)
                throw new ArgumentException($"Sales order with ID {dto.SalesOrderId.Value} not found.", nameof(dto.SalesOrderId));
        }

        var deliveryNumber = await GenerateDeliveryNumberAsync(ct);

        var delivery = new DeliveryNote(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            warehouseId: dto.WarehouseId,
            customerId: dto.CustomerId,
            deliveryNumber: deliveryNumber,
            deliveryDate: dto.DeliveryDate,
            salesOrderId: dto.SalesOrderId,
            vehicleNumber: dto.VehicleNumber,
            transporterName: dto.TransporterName,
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

                delivery.AddItem(
                    productId: itemDto.ProductId,
                    dispatchedQty: itemDto.DispatchedQty,
                    unitCode: itemDto.UnitCode,
                    secondaryQty: itemDto.SecondaryQty,
                    secondaryUnitCode: itemDto.SecondaryUnitCode ?? product.SecondaryUnitCode,
                    batchNumber: itemDto.BatchNumber
                );
            }
        }

        _db.DeliveryNotes.Add(delivery);
        await _db.SaveChangesAsync(ct);

        return await GetDeliveryNoteByIdAsync(delivery.Id, ct);
    }

    public async Task<DeliveryNoteDto> DispatchDeliveryNoteAsync(Guid id, CancellationToken ct = default)
    {
        var delivery = await _db.DeliveryNotes
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new KeyNotFoundException($"Delivery note {id} not found.");

        if (delivery.Status != DeliveryStatus.Draft)
            throw new InvalidOperationException("Only draft delivery notes can be dispatched.");

        var productIds = delivery.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // 1. Check stock & negative stock policy (BR-SALE-02)
        foreach (var item in delivery.Items)
        {
            products.TryGetValue(item.ProductId, out var product);
            var availableStock = await _stockMovementService.GetProductStockAsync(delivery.WarehouseId, item.ProductId, ct);

            if (availableStock < item.DispatchedQty)
            {
                if (product != null && !product.AllowNegativeStock)
                {
                    throw new InvalidOperationException(
                        $"Insufficient stock for product '{product.Name}' in warehouse. Available: {availableStock}, Required: {item.DispatchedQty}. Negative stock is disallowed.");
                }
            }
        }

        // 2. Mark DeliveryNote as Dispatched
        delivery.Dispatch(_currentUserContext.UserId?.ToString() ?? "SYSTEM");

        // 3. Update SalesOrder delivered quantity if linked
        if (delivery.SalesOrderId.HasValue)
        {
            var salesOrder = await _db.SalesOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == delivery.SalesOrderId.Value, ct);

            if (salesOrder != null)
            {
                foreach (var item in delivery.Items)
                {
                    var orderItem = salesOrder.Items.FirstOrDefault(i => i.ProductId == item.ProductId);
                    if (orderItem != null)
                    {
                        salesOrder.RecordDelivery(item.ProductId, item.DispatchedQty);
                    }
                }
            }
        }

        await _db.SaveChangesAsync(ct);

        // 4. Record negative stock movements in Inventory module (BR-SALE-03)
        foreach (var item in delivery.Items)
        {
            products.TryGetValue(item.ProductId, out var product);
            decimal unitCost = product?.PurchasePrice ?? 0m;

            await _stockMovementService.RecordMovementAsync(new RecordStockMovementDto(
                WarehouseId: delivery.WarehouseId,
                ProductId: item.ProductId,
                MovementType: MovementType.SalesIssue,
                Quantity: -Math.Abs(item.DispatchedQty),
                UnitCode: item.UnitCode,
                ReferenceType: "DeliveryNote",
                ReferenceId: delivery.Id,
                ReferenceNumber: delivery.DeliveryNumber,
                MovementDate: delivery.DeliveryDate,
                UnitCost: unitCost,
                SecondaryQuantity: item.SecondaryQty.HasValue ? -Math.Abs(item.SecondaryQty.Value) : null,
                SecondaryUnitCode: item.SecondaryUnitCode,
                BatchNumber: item.BatchNumber,
                Notes: $"Dispatched via Delivery Note {delivery.DeliveryNumber}. Vehicle: {delivery.VehicleNumber}"
            ), ct);
        }

        return await GetDeliveryNoteByIdAsync(delivery.Id, ct);
    }

    public async Task<DeliveryNoteDto> CancelDeliveryNoteAsync(Guid id, CancellationToken ct = default)
    {
        var delivery = await _db.DeliveryNotes
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new KeyNotFoundException($"Delivery note {id} not found.");

        delivery.Cancel();
        await _db.SaveChangesAsync(ct);

        return await GetDeliveryNoteByIdAsync(delivery.Id, ct);
    }

    public async Task<DeliveryNoteDto> GetDeliveryNoteByIdAsync(Guid id, CancellationToken ct = default)
    {
        var delivery = await _db.DeliveryNotes
            .Include(d => d.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new KeyNotFoundException($"Delivery note {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == delivery.BranchId, ct);
        var warehouse = await _tenancyDb.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == delivery.WarehouseId, ct);
        var customer = await _masterDataDb.Parties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == delivery.CustomerId, ct);

        string? soNumber = null;
        if (delivery.SalesOrderId.HasValue)
        {
            soNumber = await _db.SalesOrders.AsNoTracking()
                .Where(o => o.Id == delivery.SalesOrderId.Value)
                .Select(o => o.OrderNumber)
                .FirstOrDefaultAsync(ct);
        }

        var productIds = delivery.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var itemDtos = delivery.Items.Select(i =>
        {
            products.TryGetValue(i.ProductId, out var product);
            return new DeliveryNoteItemDto(
                Id: i.Id,
                ProductId: i.ProductId,
                ProductName: product?.Name,
                ProductCode: product?.Code,
                DispatchedQty: i.DispatchedQty,
                UnitCode: i.UnitCode,
                SecondaryQty: i.SecondaryQty,
                SecondaryUnitCode: i.SecondaryUnitCode,
                BatchNumber: i.BatchNumber
            );
        }).ToList();

        return new DeliveryNoteDto(
            Id: delivery.Id,
            BranchId: delivery.BranchId,
            BranchName: branch?.Name,
            WarehouseId: delivery.WarehouseId,
            WarehouseName: warehouse?.Name,
            CustomerId: delivery.CustomerId,
            CustomerName: customer?.Name,
            SalesOrderId: delivery.SalesOrderId,
            SalesOrderNumber: soNumber,
            DeliveryNumber: delivery.DeliveryNumber,
            DeliveryDate: delivery.DeliveryDate,
            Status: delivery.Status,
            StatusName: delivery.Status.ToString(),
            VehicleNumber: delivery.VehicleNumber,
            TransporterName: delivery.TransporterName,
            DispatchedBy: delivery.DispatchedBy,
            DispatchedAt: delivery.DispatchedAt,
            Notes: delivery.Notes,
            CreatedAt: delivery.CreatedAt,
            CreatedBy: delivery.CreatedBy,
            Items: itemDtos
        );
    }

    public async Task<List<DeliveryNoteDto>> GetDeliveryNotesAsync(
        Guid? customerId = null,
        Guid? warehouseId = null,
        DeliveryStatus? status = null,
        CancellationToken ct = default)
    {
        var query = _db.DeliveryNotes
            .Include(d => d.Items)
            .AsNoTracking()
            .AsQueryable();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(d => d.CustomerId == customerId.Value);

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
            query = query.Where(d => d.WarehouseId == warehouseId.Value);

        if (status.HasValue)
            query = query.Where(d => d.Status == status.Value);

        var deliveries = await query.OrderByDescending(d => d.CreatedAt).ToListAsync(ct);
        if (deliveries.Count == 0) return [];

        var branchIds = deliveries.Select(d => d.BranchId).Distinct().ToList();
        var warehouseIds = deliveries.Select(d => d.WarehouseId).Distinct().ToList();
        var customerIds = deliveries.Select(d => d.CustomerId).Distinct().ToList();
        var soIds = deliveries.Where(d => d.SalesOrderId.HasValue).Select(d => d.SalesOrderId!.Value).Distinct().ToList();
        var productIds = deliveries.SelectMany(d => d.Items.Select(i => i.ProductId)).Distinct().ToList();

        var branches = await _tenancyDb.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var warehouses = await _tenancyDb.Warehouses.AsNoTracking().Where(w => warehouseIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, ct);
        var customers = await _masterDataDb.Parties.AsNoTracking().Where(p => customerIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var orders = await _db.SalesOrders.AsNoTracking().Where(o => soIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, ct);
        var products = await _masterDataDb.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        return deliveries.Select(delivery =>
        {
            branches.TryGetValue(delivery.BranchId, out var branch);
            warehouses.TryGetValue(delivery.WarehouseId, out var warehouse);
            customers.TryGetValue(delivery.CustomerId, out var customer);
            string? soNumber = null;
            if (delivery.SalesOrderId.HasValue && orders.TryGetValue(delivery.SalesOrderId.Value, out var order))
            {
                soNumber = order.OrderNumber;
            }

            var itemDtos = delivery.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new DeliveryNoteItemDto(
                    Id: i.Id,
                    ProductId: i.ProductId,
                    ProductName: product?.Name,
                    ProductCode: product?.Code,
                    DispatchedQty: i.DispatchedQty,
                    UnitCode: i.UnitCode,
                    SecondaryQty: i.SecondaryQty,
                    SecondaryUnitCode: i.SecondaryUnitCode,
                    BatchNumber: i.BatchNumber
                );
            }).ToList();

            return new DeliveryNoteDto(
                Id: delivery.Id,
                BranchId: delivery.BranchId,
                BranchName: branch?.Name,
                WarehouseId: delivery.WarehouseId,
                WarehouseName: warehouse?.Name,
                CustomerId: delivery.CustomerId,
                CustomerName: customer?.Name,
                SalesOrderId: delivery.SalesOrderId,
                SalesOrderNumber: soNumber,
                DeliveryNumber: delivery.DeliveryNumber,
                DeliveryDate: delivery.DeliveryDate,
                Status: delivery.Status,
                StatusName: delivery.Status.ToString(),
                VehicleNumber: delivery.VehicleNumber,
                TransporterName: delivery.TransporterName,
                DispatchedBy: delivery.DispatchedBy,
                DispatchedAt: delivery.DispatchedAt,
                Notes: delivery.Notes,
                CreatedAt: delivery.CreatedAt,
                CreatedBy: delivery.CreatedBy,
                Items: itemDtos
            );
        }).ToList();
    }

    private async Task<string> GenerateDeliveryNumberAsync(CancellationToken ct)
    {
        var count = await _db.DeliveryNotes.CountAsync(ct);
        return $"DN-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";
    }
}
