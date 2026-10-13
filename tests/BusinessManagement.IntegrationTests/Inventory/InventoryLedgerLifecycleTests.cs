using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Inventory.Services;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Inventory;

public class InventoryLedgerLifecycleTests
{
    private static (
        MasterDataDbContext masterDb,
        TenancyDbContext tenancyDb,
        InventoryDbContext inventoryDb,
        StockMovementService stockService,
        InventoryOperationService operationService
    ) CreateTestContexts(TestTenantContext tenantContext, string dbName)
    {
        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;
        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(dbName).Options;

        var userContext = new TestCurrentUserContext();

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext);
        var inventoryDb = new InventoryDbContext(invOptions, tenantContext, userContext);

        var stockService = new StockMovementService(inventoryDb, masterDb, tenancyDb, tenantContext, userContext);
        var operationService = new InventoryOperationService(inventoryDb, masterDb, tenancyDb, tenantContext, userContext);

        return (masterDb, tenancyDb, inventoryDb, stockService, operationService);
    }

    [Fact]
    public async Task Complete_Inventory_Lifecycle_Succeeds_With_Authoritative_Ledger_And_Reconciliation()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "POLYMER_ENTERPRISES" };

        var (masterDb, tenancyDb, invDb, stockService, operationService) = CreateTestContexts(tenant, dbName);

        // 1. Setup Master Data
        var branch = new Branch(Guid.NewGuid(), tenant.TenantId, "BR-MUMBAI", "Mumbai Central", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDb.Branches.Add(branch);

        var warehouseA = new Warehouse(Guid.NewGuid(), tenant.TenantId, branch.Id, "WH-BHIWANDI", "Bhiwandi Main Godown");
        var warehouseB = new Warehouse(Guid.NewGuid(), tenant.TenantId, branch.Id, "WH-AHMEDABAD", "Ahmedabad Depot");
        tenancyDb.Warehouses.AddRange(warehouseA, warehouseB);
        await tenancyDb.SaveChangesAsync();

        var category = new ProductCategory(Guid.NewGuid(), tenant.TenantId, "POLYMERS", "Plastic Polymers");
        masterDb.Categories.Add(category);

        var unitKg = new UnitOfMeasure(Guid.NewGuid(), tenant.TenantId, "KG", "Kilogram", "kg", isBaseUnit: true);
        var unitBag = new UnitOfMeasure(Guid.NewGuid(), tenant.TenantId, "BAG", "Bag (25 KG)", "bag", isBaseUnit: false);
        masterDb.UnitsOfMeasure.AddRange(unitKg, unitBag);

        var product = new Product(
            id: Guid.NewGuid(),
            tenantId: tenant.TenantId,
            code: "PP-500",
            name: "Polypropylene Raffia PP-500",
            baseUnitCode: "KG",
            purchasePrice: 120.00m,
            sellingPrice: 135.00m,
            currencyCode: "INR",
            categoryId: category.Id,
            hsnCode: "39021000",
            gstRatePercent: 18.00m,
            allowNegativeStock: false // Strict negative stock enforcement
        );
        product.SetSecondaryUnit("BAG", 25.00m);
        masterDb.Products.Add(product);
        await masterDb.SaveChangesAsync();

        var now = DateTime.UtcNow;

        // 2. Step 1: Record Opening Balance (1000 KG, 40 BAGS in Warehouse A)
        await stockService.RecordMovementAsync(new RecordStockMovementDto(
            WarehouseId: warehouseA.Id,
            ProductId: product.Id,
            MovementType: MovementType.OpeningBalance,
            Quantity: 1000m,
            UnitCode: "KG",
            ReferenceType: "OpeningBalance",
            ReferenceId: Guid.NewGuid(),
            ReferenceNumber: "OB-202610-001",
            MovementDate: now.AddHours(-10),
            UnitCost: 120.00m,
            SecondaryQuantity: 40m,
            SecondaryUnitCode: "BAG",
            BatchNumber: "LOT-OP-01",
            Notes: "Migrated opening stock"
        ));

        // 3. Step 2: Record Purchase Receipt (500 KG, 20 BAGS in Warehouse A)
        await stockService.RecordMovementAsync(new RecordStockMovementDto(
            WarehouseId: warehouseA.Id,
            ProductId: product.Id,
            MovementType: MovementType.PurchaseReceipt,
            Quantity: 500m,
            UnitCode: "KG",
            ReferenceType: "GoodsReceipt",
            ReferenceId: Guid.NewGuid(),
            ReferenceNumber: "GRN-202610-001",
            MovementDate: now.AddHours(-5),
            UnitCost: 122.00m,
            SecondaryQuantity: 20m,
            SecondaryUnitCode: "BAG",
            BatchNumber: "LOT-GRN-01"
        ));

        // Verify available stock before transfer: 1500 KG
        var stockBeforeTransfer = await stockService.GetProductStockAsync(warehouseA.Id, product.Id);
        stockBeforeTransfer.Should().Be(1500m);

        // 4. Step 3: Attempt Over-drawing Stock (2000 KG > 1500 KG) -> Must be blocked because AllowNegativeStock is false
        var invalidTransferDto = new CreateWarehouseTransferDto(
            SourceWarehouseId: warehouseA.Id,
            DestinationWarehouseId: warehouseB.Id,
            TransferDate: now,
            Notes: "Over-drawing attempt",
            Items: new List<CreateWarehouseTransferItemDto>
            {
                new(product.Id, 2000m, "KG", 80m, "BAG")
            }
        );

        var overdrawAct = () => operationService.CreateTransferAsync(invalidTransferDto);
        await overdrawAct.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient stock for product*");

        // 5. Step 4: Execute Valid Inter-Warehouse Transfer (400 KG, 16 BAGS from Warehouse A to Warehouse B)
        var validTransferDto = new CreateWarehouseTransferDto(
            SourceWarehouseId: warehouseA.Id,
            DestinationWarehouseId: warehouseB.Id,
            TransferDate: now,
            Notes: "Dispatch to Ahmedabad Depot via Truck MH-04-1234",
            Items: new List<CreateWarehouseTransferItemDto>
            {
                new(product.Id, 400m, "KG", 16m, "BAG", "LOT-GRN-01")
            }
        );

        var transferResult = await operationService.CreateTransferAsync(validTransferDto);
        transferResult.Should().NotBeNull();
        transferResult.Status.Should().Be(TransferStatus.Completed);

        // Check movements: Warehouse A has -400 TransferOut, Warehouse B has +400 TransferIn
        var stockAfterTransferA = await stockService.GetProductStockAsync(warehouseA.Id, product.Id);
        var stockAfterTransferB = await stockService.GetProductStockAsync(warehouseB.Id, product.Id);
        stockAfterTransferA.Should().Be(1100m); // 1500 - 400
        stockAfterTransferB.Should().Be(400m);  // +400

        // 6. Step 5: Record Physical Audit Stock Adjustment (-50 KG, -2 BAGS due to Damage in Warehouse A)
        var adjustmentDto = new CreateStockAdjustmentDto(
            WarehouseId: warehouseA.Id,
            AdjustmentDate: now,
            Reason: AdjustmentReason.Damage,
            ReasonDetails: "Forklift torn 2 bags during stacking",
            Notes: "Written off per warehouse manager approval",
            Items: new List<CreateStockAdjustmentItemDto>
            {
                new(product.Id, -50m, "KG", -2m, "BAG", "LOT-GRN-01", 120.00m, "Forklift torn bags")
            }
        );

        var adjResult = await operationService.CreateAdjustmentAsync(adjustmentDto);
        adjResult.Should().NotBeNull();
        adjResult.Reason.Should().Be(AdjustmentReason.Damage);

        // 7. Step 6: Verify Stock Catalog Summaries
        var summaries = await stockService.GetStockSummaryAsync(null, null, null);
        summaries.Should().HaveCount(2);

        var summaryA = summaries.First(s => s.WarehouseId == warehouseA.Id);
        summaryA.Quantity.Should().Be(1050m); // 1000 + 500 - 400 - 50
        summaryA.SecondaryQuantity.Should().Be(42m); // 40 + 20 - 16 - 2
        summaryA.TotalValuation.Should().Be(1050m * 120.00m);

        var summaryB = summaries.First(s => s.WarehouseId == warehouseB.Id);
        summaryB.Quantity.Should().Be(400m);
        summaryB.SecondaryQuantity.Should().Be(16m);

        // 8. Step 7: Verify Stock Ledger Chronological Drilldown for Warehouse A
        var ledgerReport = await stockService.GetStockLedgerReportAsync(warehouseA.Id, product.Id, null, null);
        ledgerReport.Should().NotBeNull();
        ledgerReport.ClosingBalance.Should().Be(1050m);
        ledgerReport.Entries.Should().HaveCount(4); // Opening, Receipt, TransferOut, Adjustment

        ledgerReport.Entries[0].MovementType.Should().Be(MovementType.OpeningBalance);
        ledgerReport.Entries[0].Quantity.Should().Be(1000m);
        ledgerReport.Entries[0].RunningBalance.Should().Be(1000m);

        ledgerReport.Entries[1].MovementType.Should().Be(MovementType.PurchaseReceipt);
        ledgerReport.Entries[1].Quantity.Should().Be(500m);
        ledgerReport.Entries[1].RunningBalance.Should().Be(1500m);

        ledgerReport.Entries[2].MovementType.Should().Be(MovementType.TransferOut);
        ledgerReport.Entries[2].Quantity.Should().Be(-400m);
        ledgerReport.Entries[2].RunningBalance.Should().Be(1100m);

        ledgerReport.Entries[3].MovementType.Should().Be(MovementType.Adjustment);
        ledgerReport.Entries[3].Quantity.Should().Be(-50m);
        ledgerReport.Entries[3].RunningBalance.Should().Be(1050m);

        // 9. Step 8: Verify Reconciliation Report Mathematical Integrity
        var reconReport = await stockService.GetReconciliationReportAsync(warehouseA.Id, now.AddDays(1));
        reconReport.Should().NotBeNull();
        reconReport.Items.Should().HaveCount(1);

        var reconItem = reconReport.Items[0];
        reconItem.OpeningBalance.Should().Be(1000m);
        reconItem.PurchaseReceipts.Should().Be(500m);
        reconItem.TransfersOut.Should().Be(400m);
        reconItem.Adjustments.Should().Be(-50m);
        reconItem.CalculatedStock.Should().Be(1050m); // 1000 + 500 - 400 - 50 = 1050
        reconItem.Valuation.Should().Be(1050m * 120.00m);
    }

    [Fact]
    public async Task MultiTenant_Isolation_Ensures_Stock_Ledger_Is_Strictly_Isolated()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantA = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_ALPHA" };
        var tenantB = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_BETA" };

        var (masterDbA, tenancyDbA, invDbA, stockServiceA, _) = CreateTestContexts(tenantA, dbName);
        var (masterDbB, tenancyDbB, invDbB, stockServiceB, _) = CreateTestContexts(tenantB, dbName);

        // Warehouse & Product for Tenant A
        var branchA = new Branch(Guid.NewGuid(), tenantA.TenantId, "BR-A", "Branch A", "27AAAAA0000A1Z5", "MH", "27");
        var whA = new Warehouse(Guid.NewGuid(), tenantA.TenantId, branchA.Id, "WH-A", "Warehouse Alpha");
        tenancyDbA.Branches.Add(branchA);
        tenancyDbA.Warehouses.Add(whA);
        await tenancyDbA.SaveChangesAsync();

        var prodA = new Product(Guid.NewGuid(), tenantA.TenantId, "PP-100", "Polymer A", "KG", 100m, 110m, "INR", allowNegativeStock: false);
        masterDbA.Products.Add(prodA);
        await masterDbA.SaveChangesAsync();

        // Warehouse & Product for Tenant B
        var branchB = new Branch(Guid.NewGuid(), tenantB.TenantId, "BR-B", "Branch B", "27BBBBB0000B1Z5", "MH", "27");
        var whB = new Warehouse(Guid.NewGuid(), tenantB.TenantId, branchB.Id, "WH-B", "Warehouse Beta");
        tenancyDbB.Branches.Add(branchB);
        tenancyDbB.Warehouses.Add(whB);
        await tenancyDbB.SaveChangesAsync();

        var prodB = new Product(Guid.NewGuid(), tenantB.TenantId, "PP-100", "Polymer B", "KG", 100m, 110m, "INR", allowNegativeStock: false);
        masterDbB.Products.Add(prodB);
        await masterDbB.SaveChangesAsync();

        var now = DateTime.UtcNow;

        // Tenant A records 500 KG
        await stockServiceA.RecordMovementAsync(new RecordStockMovementDto(
            whA.Id, prodA.Id, MovementType.OpeningBalance, 500m, "KG", "Opening", Guid.NewGuid(), "OP-A", now
        ));

        // Tenant B records 200 KG
        await stockServiceB.RecordMovementAsync(new RecordStockMovementDto(
            whB.Id, prodB.Id, MovementType.OpeningBalance, 200m, "KG", "Opening", Guid.NewGuid(), "OP-B", now
        ));

        // Verify Tenant A queries only return 500 KG
        var stockA = await stockServiceA.GetProductStockAsync(whA.Id, prodA.Id);
        stockA.Should().Be(500m);

        var summariesA = await stockServiceA.GetStockSummaryAsync(null, null, null);
        summariesA.Should().HaveCount(1);
        summariesA[0].WarehouseId.Should().Be(whA.Id);
        summariesA[0].Quantity.Should().Be(500m);

        // Verify Tenant B queries only return 200 KG
        var stockB = await stockServiceB.GetProductStockAsync(whB.Id, prodB.Id);
        stockB.Should().Be(200m);

        var summariesB = await stockServiceB.GetStockSummaryAsync(null, null, null);
        summariesB.Should().HaveCount(1);
        summariesB[0].WarehouseId.Should().Be(whB.Id);
        summariesB[0].Quantity.Should().Be(200m);
    }
}
