using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Manufacturing.DTOs;
using BusinessManagement.Modules.Manufacturing.Entities;
using BusinessManagement.Modules.Manufacturing.Persistence;
using BusinessManagement.Modules.Manufacturing.Services;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Manufacturing;

public class ManufacturingLifecycleIntegrationTests
{
    private static (
        MasterDataDbContext masterDb,
        InventoryDbContext inventoryDb,
        ManufacturingDbContext manufacturingDb,
        BomService bomService,
        ProductionOrderService orderService,
        Guid rawWarehouseId,
        Guid finishedWarehouseId,
        Guid finishedGoodId,
        Guid rawMaterialId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>().UseInMemoryDatabase(dbName).Options;
        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(dbName).Options;
        var mfgOptions = new DbContextOptionsBuilder<ManufacturingDbContext>().UseInMemoryDatabase(dbName).Options;

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var inventoryDb = new InventoryDbContext(invOptions, tenantContext, userContext);
        var manufacturingDb = new ManufacturingDbContext(mfgOptions, tenantContext, userContext);

        var bomService = new BomService(manufacturingDb, masterDb, tenantContext);
        var orderService = new ProductionOrderService(manufacturingDb, inventoryDb, masterDb, tenantContext, userContext);

        var rawWarehouseId = Guid.NewGuid();
        var finishedWarehouseId = Guid.NewGuid();

        // 1. Finished Good Product (e.g. Assembled Solar Lamp)
        var finishedGoodId = Guid.NewGuid();
        var fgProduct = new Product(
            finishedGoodId,
            tenantId,
            "FG-LAMP-01",
            "Solar LED Lamp",
            "PCS",
            purchasePrice: 200m,
            sellingPrice: 450m);
        masterDb.Products.Add(fgProduct);

        // 2. Raw Material Product (e.g. Lithium Cell)
        var rawMaterialId = Guid.NewGuid();
        var rmProduct = new Product(
            rawMaterialId,
            tenantId,
            "RM-CELL-01",
            "Lithium Ion Cell 18650",
            "PCS",
            purchasePrice: 50m,
            sellingPrice: 70m);
        masterDb.Products.Add(rmProduct);

        masterDb.SaveChanges();

        // 3. Seed 500 units of raw materials into raw warehouse
        var initialRmStock = new StockMovement(
            Guid.NewGuid(),
            tenantId,
            rawWarehouseId,
            rawMaterialId,
            MovementType.PurchaseReceipt,
            500m,
            "PCS",
            "InitialStock",
            Guid.NewGuid(),
            "INIT-RM",
            DateTime.UtcNow,
            50m);

        inventoryDb.StockMovements.Add(initialRmStock);
        inventoryDb.SaveChanges();

        return (masterDb, inventoryDb, manufacturingDb, bomService, orderService, rawWarehouseId, finishedWarehouseId, finishedGoodId, rawMaterialId);
    }

    [Fact]
    public async Task FullManufacturingLifecycle_DeductsRawMaterials_ProducesFinishedGoods_AndCalculatesCostSheet()
    {
        var dbName = "Mfg_Lifecycle_" + Guid.NewGuid();
        var (masterDb, inventoryDb, manufacturingDb, bomService, orderService, rawWarehouseId, finishedWarehouseId, finishedGoodId, rawMaterialId) =
            CreateTestEnvironment(dbName);

        // 1. Create and Activate BOM: 1 batch produces 10 lamps, requires 20 lithium cells (2 cells per lamp)
        var bom = await bomService.CreateBomAsync(new CreateBomRequest(
            finishedGoodId,
            "BOM-LAMP-V1",
            "Solar Lamp Assembly BOM",
            OutputQuantity: 10m,
            UnitCode: "PCS",
            LaborCostPerBatch: 200m, // 20 per lamp
            OverheadCostPerBatch: 100m, // 10 per lamp
            Items: new List<CreateBomItemRequest>
            {
                new(rawMaterialId, QuantityPerBatch: 20m, UnitCode: "PCS", ScrapPercent: 0m, EstimatedUnitCost: 50m)
            }));

        bom.TotalBatchCost.Should().Be(1300m); // 20 * 50 (1000) + 200 + 100
        bom.UnitCost.Should().Be(130m); // 1300 / 10

        var activatedBom = await bomService.ActivateBomAsync(bom.Id);
        activatedBom.Status.Should().Be(BomStatus.Active);

        // 2. Create Production Order for 50 lamps (5 batches)
        var order = await orderService.CreateOrderAsync(new CreateProductionOrderRequest(
            activatedBom.Id,
            PlannedQuantity: 50m,
            SourceRawWarehouseId: rawWarehouseId,
            TargetFinishedWarehouseId: finishedWarehouseId,
            ScheduledStartDate: DateTime.UtcNow,
            ScheduledEndDate: DateTime.UtcNow.AddDays(5),
            Notes: "Assembly Batch 1"));

        order.Status.Should().Be(ProductionOrderStatus.Draft);
        order.PlannedQuantity.Should().Be(50m);

        // 3. Issue Materials to WIP: 50 lamps requires 100 lithium cells
        var issue = await orderService.IssueMaterialsAsync(order.Id, new IssueMaterialsRequest());
        issue.Status.Should().Be(IssueStatus.Issued);
        issue.TotalMaterialCost.Should().Be(5000m); // 100 cells * 50

        // Verify raw material stock deducted in InventoryDbContext (500 - 100 = 400 remaining)
        var remainingRmStock = await inventoryDb.StockMovements
            .Where(m => m.WarehouseId == rawWarehouseId && m.ProductId == rawMaterialId)
            .SumAsync(m => m.Quantity);
        remainingRmStock.Should().Be(400m);

        // Verify order is now InProduction
        var runningOrder = await orderService.GetOrderByIdAsync(order.Id);
        runningOrder!.Status.Should().Be(ProductionOrderStatus.InProduction);

        // 4. Complete Production Order: produce 50 finished goods
        var receipt = await orderService.CompleteOrderAsync(order.Id, new CompleteProductionRequest(
            CompletedQuantity: 50m,
            ScrappedQuantity: 0m,
            BatchNumber: "BAT-2026-001",
            Notes: "Batch completed successfully"));

        receipt.QuantityProduced.Should().Be(50m);
        // Unit cost = (5000 materials + 200*5 labor + 100*5 overhead) / 50 = (5000 + 1000 + 500) / 50 = 6500 / 50 = 130
        receipt.UnitCost.Should().Be(130m);

        // Verify finished goods received into target finished warehouse in InventoryDbContext
        var producedFgStock = await inventoryDb.StockMovements
            .Where(m => m.WarehouseId == finishedWarehouseId && m.ProductId == finishedGoodId)
            .SumAsync(m => m.Quantity);
        producedFgStock.Should().Be(50m);

        // Verify order completed
        var completedOrder = await orderService.GetOrderByIdAsync(order.Id);
        completedOrder!.Status.Should().Be(ProductionOrderStatus.Completed);
        completedOrder.CompletedQuantity.Should().Be(50m);

        // 5. Cost Sheet Verification
        var costSheet = await orderService.GetCostSheetAsync(order.Id);
        costSheet.TotalRawMaterialCost.Should().Be(5000m);
        costSheet.TotalLaborCost.Should().Be(1000m);
        costSheet.TotalOverheadCost.Should().Be(500m);
        costSheet.TotalProductionCost.Should().Be(6500m);
        costSheet.ActualUnitCost.Should().Be(130m);
        costSheet.StandardUnitCost.Should().Be(130m);
        costSheet.CostVariance.Should().Be(0m);
    }
}
