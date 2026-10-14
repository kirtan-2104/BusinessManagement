using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Manufacturing.DTOs;
using BusinessManagement.Modules.Manufacturing.Entities;
using BusinessManagement.Modules.Manufacturing.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Manufacturing.Services;

public class ProductionOrderService : IProductionOrderService
{
    private readonly ManufacturingDbContext _manufacturingDb;
    private readonly InventoryDbContext _inventoryDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public ProductionOrderService(
        ManufacturingDbContext manufacturingDb,
        InventoryDbContext inventoryDb,
        MasterDataDbContext masterDataDb,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _manufacturingDb = manufacturingDb;
        _inventoryDb = inventoryDb;
        _masterDataDb = masterDataDb;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<ProductionOrderDto>> GetOrdersAsync(ProductionOrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _manufacturingDb.ProductionOrders
            .Include(o => o.BillOfMaterials)
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var orders = await query
            .OrderByDescending(o => o.ScheduledStartDate)
            .ToListAsync(cancellationToken);

        return orders.Select(MapToDto).ToList();
    }

    public async Task<ProductionOrderDto?> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _manufacturingDb.ProductionOrders
            .Include(o => o.BillOfMaterials)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order == null ? null : MapToDto(order);
    }

    public async Task<ProductionOrderDto> CreateOrderAsync(CreateProductionOrderRequest request, CancellationToken cancellationToken = default)
    {
        var bom = await _manufacturingDb.BillOfMaterials
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == request.BomId, cancellationToken);

        if (bom == null)
            throw new KeyNotFoundException($"BOM {request.BomId} not found.");

        if (bom.Status != BomStatus.Active)
            throw new InvalidOperationException($"Cannot create production order from a BOM in status {bom.Status}. BOM must be Active.");

        var orderNumber = $"PRD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var order = new ProductionOrder(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            orderNumber,
            bom.Id,
            bom.FinishedGoodProductId,
            bom.FinishedGoodProductCode,
            bom.FinishedGoodProductName,
            request.PlannedQuantity,
            bom.UnitCode,
            request.SourceRawWarehouseId,
            request.TargetFinishedWarehouseId,
            request.ScheduledStartDate,
            request.ScheduledEndDate,
            request.Notes);

        _manufacturingDb.ProductionOrders.Add(order);
        await _manufacturingDb.SaveChangesAsync(cancellationToken);

        return MapToDto(order, bom.BomCode);
    }

    public async Task<ProductionOrderDto> ReleaseOrderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _manufacturingDb.ProductionOrders
            .Include(o => o.BillOfMaterials)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order == null)
            throw new KeyNotFoundException($"Production order {id} not found.");

        order.Release();
        await _manufacturingDb.SaveChangesAsync(cancellationToken);

        return MapToDto(order);
    }

    public async Task<ProductionIssueDto> IssueMaterialsAsync(Guid orderId, IssueMaterialsRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _manufacturingDb.ProductionOrders
            .Include(o => o.BillOfMaterials)
                .ThenInclude(b => b!.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order == null)
            throw new KeyNotFoundException($"Production order {orderId} not found.");

        if (order.BillOfMaterials == null)
            throw new InvalidOperationException("Production order does not have an associated BOM.");

        if (order.Status == ProductionOrderStatus.Draft)
        {
            order.Release();
        }

        if (order.Status == ProductionOrderStatus.Released)
        {
            order.StartProduction();
        }
        else if (order.Status != ProductionOrderStatus.InProduction)
        {
            throw new InvalidOperationException($"Cannot issue materials for order in status {order.Status}.");
        }

        var issueNumber = $"ISS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var issue = new ProductionIssue(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            issueNumber,
            order.Id,
            order.SourceRawWarehouseId,
            DateTime.UtcNow,
            request.Notes);

        var batchRatio = order.BillOfMaterials.OutputQuantity > 0
            ? order.PlannedQuantity / order.BillOfMaterials.OutputQuantity
            : 1m;

        // If custom quantities provided in request, use them; otherwise scale BOM items
        if (request.CustomItems != null && request.CustomItems.Any())
        {
            var rawIds = request.CustomItems.Select(ci => ci.RawMaterialProductId).Distinct().ToList();
            var rawProducts = await _masterDataDb.Products
                .Where(p => rawIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            foreach (var ci in request.CustomItems)
            {
                if (!rawProducts.TryGetValue(ci.RawMaterialProductId, out var prod))
                    throw new KeyNotFoundException($"Raw material product {ci.RawMaterialProductId} not found.");

                var cost = ci.UnitCost ?? prod.PurchasePrice;
                var issueItem = issue.AddItem(prod.Id, prod.Code, prod.Name, ci.Quantity, prod.BaseUnitCode, cost);

                // Immutable stock movement deducting raw material
                var movement = new StockMovement(
                    Guid.NewGuid(),
                    _tenantContext.TenantId,
                    order.SourceRawWarehouseId,
                    prod.Id,
                    MovementType.SalesIssue,
                    -ci.Quantity,
                    prod.BaseUnitCode,
                    "ProductionIssue",
                    issue.Id,
                    issue.IssueNumber,
                    DateTime.UtcNow,
                    cost,
                    notes: $"Issued to Order {order.OrderNumber}");

                _inventoryDb.StockMovements.Add(movement);
            }
        }
        else
        {
            foreach (var bomItem in order.BillOfMaterials.Items)
            {
                var reqQty = bomItem.EffectiveQuantityPerBatch * batchRatio;
                var issueItem = issue.AddItem(
                    bomItem.RawMaterialProductId,
                    bomItem.RawMaterialProductCode,
                    bomItem.RawMaterialProductName,
                    reqQty,
                    bomItem.UnitCode,
                    bomItem.EstimatedUnitCost);

                var movement = new StockMovement(
                    Guid.NewGuid(),
                    _tenantContext.TenantId,
                    order.SourceRawWarehouseId,
                    bomItem.RawMaterialProductId,
                    MovementType.SalesIssue,
                    -reqQty,
                    bomItem.UnitCode,
                    "ProductionIssue",
                    issue.Id,
                    issue.IssueNumber,
                    DateTime.UtcNow,
                    bomItem.EstimatedUnitCost,
                    notes: $"Issued to Order {order.OrderNumber}");

                _inventoryDb.StockMovements.Add(movement);
            }
        }

        _manufacturingDb.ProductionIssues.Add(issue);
        await _manufacturingDb.SaveChangesAsync(cancellationToken);
        await _inventoryDb.SaveChangesAsync(cancellationToken);

        return new ProductionIssueDto(
            issue.Id,
            issue.IssueNumber,
            issue.ProductionOrderId,
            issue.SourceWarehouseId,
            issue.IssueDate,
            issue.Status,
            issue.TotalMaterialCost,
            issue.Notes,
            issue.Items.Select(it => new ProductionIssueItemDto(
                it.Id,
                it.RawMaterialProductId,
                it.RawMaterialProductCode,
                it.RawMaterialProductName,
                it.QuantityIssued,
                it.UnitCode,
                it.UnitCost,
                it.TotalCost
            )).ToList()
        );
    }

    public async Task<ProductionReceiptDto> CompleteOrderAsync(Guid orderId, CompleteProductionRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _manufacturingDb.ProductionOrders
            .Include(o => o.BillOfMaterials)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order == null)
            throw new KeyNotFoundException($"Production order {orderId} not found.");

        if (order.Status != ProductionOrderStatus.InProduction)
            throw new InvalidOperationException($"Cannot record completion for order in status {order.Status}. Order must be InProduction.");

        order.RecordOutput(request.CompletedQuantity, request.ScrappedQuantity);

        // Calculate actual unit cost from issued materials + labor/overhead
        var totalIssuedCost = await _manufacturingDb.ProductionIssues
            .Where(i => i.ProductionOrderId == orderId)
            .SelectMany(i => i.Items)
            .SumAsync(it => it.QuantityIssued * it.UnitCost, cancellationToken);

        var laborCost = order.BillOfMaterials?.LaborCostPerBatch ?? 0m;
        var overheadCost = order.BillOfMaterials?.OverheadCostPerBatch ?? 0m;
        var batchRatio = (order.BillOfMaterials?.OutputQuantity ?? 1m) > 0
            ? order.PlannedQuantity / (order.BillOfMaterials?.OutputQuantity ?? 1m)
            : 1m;

        var totalRunCost = totalIssuedCost + (laborCost * batchRatio) + (overheadCost * batchRatio);
        var unitCost = request.CompletedQuantity > 0
            ? Math.Round(totalRunCost / request.CompletedQuantity, 2, MidpointRounding.AwayFromZero)
            : (order.BillOfMaterials?.CalculateUnitCost() ?? 0m);

        var receiptNumber = $"REC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var batchNumber = string.IsNullOrWhiteSpace(request.BatchNumber)
            ? $"BAT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : request.BatchNumber.Trim();

        var receipt = new ProductionReceipt(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            receiptNumber,
            order.Id,
            order.FinishedGoodProductId,
            order.FinishedGoodProductCode,
            order.FinishedGoodProductName,
            request.CompletedQuantity,
            order.UnitCode,
            unitCost,
            order.TargetFinishedWarehouseId,
            batchNumber,
            request.Notes);

        _manufacturingDb.ProductionReceipts.Add(receipt);

        // Add finished goods to warehouse stock
        var stockMovement = new StockMovement(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            order.TargetFinishedWarehouseId,
            order.FinishedGoodProductId,
            MovementType.PurchaseReceipt,
            request.CompletedQuantity,
            order.UnitCode,
            "ProductionReceipt",
            receipt.Id,
            receipt.ReceiptNumber,
            DateTime.UtcNow,
            unitCost,
            batchNumber: batchNumber,
            notes: $"Finished Goods produced on Order {order.OrderNumber}");

        _inventoryDb.StockMovements.Add(stockMovement);

        await _manufacturingDb.SaveChangesAsync(cancellationToken);
        await _inventoryDb.SaveChangesAsync(cancellationToken);

        return new ProductionReceiptDto(
            receipt.Id,
            receipt.ReceiptNumber,
            receipt.ProductionOrderId,
            receipt.FinishedGoodProductId,
            receipt.FinishedGoodProductCode,
            receipt.FinishedGoodProductName,
            receipt.QuantityProduced,
            receipt.UnitCode,
            receipt.UnitCost,
            receipt.TotalCost,
            receipt.BatchNumber,
            receipt.TargetWarehouseId,
            receipt.ReceiptDate,
            receipt.Notes);
    }

    public async Task<ProductionCostSheetDto> GetCostSheetAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _manufacturingDb.ProductionOrders
            .Include(o => o.BillOfMaterials)
                .ThenInclude(b => b!.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order == null)
            throw new KeyNotFoundException($"Production order {orderId} not found.");

        var totalMaterialCost = await _manufacturingDb.ProductionIssues
            .Where(i => i.ProductionOrderId == orderId)
            .SelectMany(i => i.Items)
            .SumAsync(it => it.QuantityIssued * it.UnitCost, cancellationToken);

        var batchRatio = (order.BillOfMaterials?.OutputQuantity ?? 1m) > 0
            ? order.PlannedQuantity / (order.BillOfMaterials?.OutputQuantity ?? 1m)
            : 1m;

        var laborCost = (order.BillOfMaterials?.LaborCostPerBatch ?? 0m) * batchRatio;
        var overheadCost = (order.BillOfMaterials?.OverheadCostPerBatch ?? 0m) * batchRatio;
        var totalCost = totalMaterialCost + laborCost + overheadCost;

        var actualQty = order.CompletedQuantity > 0 ? order.CompletedQuantity : order.PlannedQuantity;
        var actualUnitCost = actualQty > 0 ? Math.Round(totalCost / actualQty, 2) : 0m;
        var standardUnitCost = order.BillOfMaterials?.CalculateUnitCost() ?? 0m;
        var variance = actualUnitCost - standardUnitCost;

        return new ProductionCostSheetDto(
            order.Id,
            order.OrderNumber,
            order.FinishedGoodProductName,
            order.PlannedQuantity,
            order.CompletedQuantity,
            totalMaterialCost,
            laborCost,
            overheadCost,
            totalCost,
            actualUnitCost,
            standardUnitCost,
            variance);
    }

    private static ProductionOrderDto MapToDto(ProductionOrder o)
    {
        return MapToDto(o, o.BillOfMaterials?.BomCode ?? "N/A");
    }

    private static ProductionOrderDto MapToDto(ProductionOrder o, string bomCode)
    {
        return new ProductionOrderDto(
            o.Id,
            o.OrderNumber,
            o.BomId,
            bomCode,
            o.FinishedGoodProductId,
            o.FinishedGoodProductCode,
            o.FinishedGoodProductName,
            o.PlannedQuantity,
            o.CompletedQuantity,
            o.ScrappedQuantity,
            o.UnitCode,
            o.SourceRawWarehouseId,
            o.TargetFinishedWarehouseId,
            o.ScheduledStartDate,
            o.ScheduledEndDate,
            o.ActualStartDate,
            o.ActualEndDate,
            o.Status,
            o.Notes);
    }
}
