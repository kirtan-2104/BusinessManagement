using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Retail.DTOs;
using BusinessManagement.Modules.Retail.Entities;
using BusinessManagement.Modules.Retail.Persistence;
using BusinessManagement.Modules.Retail.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Retail;

public class RetailPosIntegrationTests
{
    private static (
        MasterDataDbContext masterDb,
        InventoryDbContext inventoryDb,
        RetailDbContext retailDb,
        PosShiftService shiftService,
        PosCatalogService catalogService,
        PosTransactionService transactionService,
        Guid branchId,
        Guid warehouseId,
        Guid productId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>().UseInMemoryDatabase(dbName).Options;
        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(dbName).Options;
        var retailOptions = new DbContextOptionsBuilder<RetailDbContext>().UseInMemoryDatabase(dbName).Options;

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var inventoryDb = new InventoryDbContext(invOptions, tenantContext, userContext);
        var retailDb = new RetailDbContext(retailOptions, tenantContext, userContext);

        var shiftService = new PosShiftService(retailDb, tenantContext, userContext);
        var catalogService = new PosCatalogService(retailDb, masterDb, inventoryDb, tenantContext);
        var transactionService = new PosTransactionService(retailDb, masterDb, inventoryDb, tenantContext, userContext);

        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        // Seed Product
        var productId = Guid.NewGuid();
        var product = new Product(
            productId,
            tenantId,
            "SKU-RICE-1KG",
            "Premium Basmati Rice",
            "KG",
            purchasePrice: 60m,
            sellingPrice: 100m,
            currencyCode: "INR",
            gstRatePercent: 5m);

        masterDb.Products.Add(product);
        masterDb.SaveChanges();

        // Seed initial warehouse inventory (100 KG)
        var initialStock = new StockMovement(
            Guid.NewGuid(),
            tenantId,
            warehouseId,
            productId,
            MovementType.PurchaseReceipt,
            100m,
            "KG",
            "InitialStock",
            Guid.NewGuid(),
            "INIT-001",
            DateTime.UtcNow,
            60m);

        inventoryDb.StockMovements.Add(initialStock);
        inventoryDb.SaveChanges();

        return (masterDb, inventoryDb, retailDb, shiftService, catalogService, transactionService, branchId, warehouseId, productId);
    }

    [Fact]
    public async Task FullPosCheckoutWorkflow_DeductsInventory_AwardsLoyalty_AndGeneratesZReport()
    {
        var dbName = "RetailPos_Workflow_" + Guid.NewGuid();
        var (masterDb, inventoryDb, retailDb, shiftService, catalogService, transactionService, branchId, warehouseId, productId) =
            CreateTestEnvironment(dbName);

        // 1. Create Register
        var register = await shiftService.CreateRegisterAsync(new CreatePosRegisterRequest(
            branchId,
            "REG-FRONT-01",
            "Checkout Counter 1",
            warehouseId));

        register.RegisterCode.Should().Be("REG-FRONT-01");

        // 2. Open Shift with 1000 INR float cash
        var shift = await shiftService.OpenShiftAsync(new OpenShiftRequest(
            register.Id,
            OpeningCash: 1000m,
            Notes: "Morning shift"));

        shift.Status.Should().Be(ShiftStatus.Open);
        shift.OpeningCash.Should().Be(1000m);

        // 3. Scan Product
        var scanned = await catalogService.ScanProductAsync("SKU-RICE-1KG", warehouseId);
        scanned.Should().NotBeNull();
        scanned!.AvailableStock.Should().Be(100m);
        scanned.SellingPrice.Should().Be(100m);

        // 4. Enroll Loyalty Customer
        var customerId = Guid.NewGuid();
        var loyalty = await catalogService.EnrollCustomerLoyaltyAsync(
            customerId,
            "Rajesh Sharma",
            "9876543210",
            initialPoints: 10m);

        loyalty.PointsBalance.Should().Be(10m);

        // 5. Checkout Transaction: 2 units of Basmati Rice @ 100 with 5% GST
        // Line subtotal = 200, tax 5% = 10, Grand Total = 210
        // Split payment: Cash 110 + UPI 100
        var checkoutReq = new CheckoutRequest(
            shift.Id,
            customerId,
            "Rajesh Sharma",
            "9876543210",
            PromoCode: null,
            Items: new List<CheckoutCartItemRequest>
            {
                new(productId, Quantity: 2m)
            },
            Payments: new List<CheckoutPaymentRequest>
            {
                new(PosPaymentMethod.Cash, Amount: 110m),
                new(PosPaymentMethod.UPI, Amount: 100m, ReferenceNumber: "UPI/REF-12345")
            },
            Notes: "Counter Sale");

        var transaction = await transactionService.CheckoutAsync(checkoutReq);

        transaction.GrandTotal.Should().Be(210m);
        transaction.Status.Should().Be(PosTransactionStatus.Completed);
        transaction.ReceiptNumber.Should().StartWith("POS-");

        // 6. Verify Inventory Deduction (Stock balance should now be 98 KG)
        var currentStock = await inventoryDb.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .SumAsync(m => m.Quantity);

        currentStock.Should().Be(98m);

        // 7. Verify Customer Loyalty Points Earned (210 spent / 100 = 2 points earned)
        var updatedLoyalty = await catalogService.GetCustomerLoyaltyAsync("9876543210");
        updatedLoyalty.Should().NotBeNull();
        updatedLoyalty!.PointsBalance.Should().Be(12m); // 10 initial + 2 earned

        // 8. Close Shift and verify Z-Report
        // Expected Cash = 1000 float + 110 cash sale = 1110
        var closedShift = await shiftService.CloseShiftAsync(new CloseShiftRequest(
            shift.Id,
            PhysicalCashCount: 1110m,
            Notes: "End of shift drawer count matched"));

        closedShift.Status.Should().Be(ShiftStatus.Closed);
        closedShift.ExpectedClosingCash.Should().Be(1110m);
        closedShift.CashDifference.Should().Be(0m);

        // 9. Inspect Z-Report
        var zReport = await shiftService.GetZReportAsync(shift.Id);
        zReport.TotalSales.Should().Be(210m);
        zReport.CashSales.Should().Be(110m);
        zReport.UpiSales.Should().Be(100m);
        zReport.TotalTax.Should().Be(10m);
        zReport.TransactionCount.Should().Be(1);
    }

    [Fact]
    public async Task VoidTransaction_RestoresInventoryStock()
    {
        var dbName = "RetailPos_Void_" + Guid.NewGuid();
        var (masterDb, inventoryDb, retailDb, shiftService, catalogService, transactionService, branchId, warehouseId, productId) =
            CreateTestEnvironment(dbName);

        var register = await shiftService.CreateRegisterAsync(new CreatePosRegisterRequest(
            branchId,
            "REG-02",
            "Register 2",
            warehouseId));

        var shift = await shiftService.OpenShiftAsync(new OpenShiftRequest(register.Id, 500m));

        var checkoutReq = new CheckoutRequest(
            shift.Id,
            CustomerId: null,
            CustomerName: "Walk-in Customer",
            CustomerPhone: null,
            PromoCode: null,
            Items: new List<CheckoutCartItemRequest>
            {
                new(productId, Quantity: 5m)
            },
            Payments: new List<CheckoutPaymentRequest>
            {
                new(PosPaymentMethod.Cash, Amount: 525m) // 500 subtotal + 25 tax
            });

        var transaction = await transactionService.CheckoutAsync(checkoutReq);

        // Verify stock dropped from 100 to 95
        var stockAfterCheckout = await inventoryDb.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .SumAsync(m => m.Quantity);
        stockAfterCheckout.Should().Be(95m);

        // Void transaction
        var voided = await transactionService.VoidTransactionAsync(transaction.Id, new VoidTransactionRequest("Customer returned goods immediately"));
        voided.Status.Should().Be(PosTransactionStatus.Voided);

        // Stock should be restored to 100
        var stockAfterVoid = await inventoryDb.StockMovements
            .Where(m => m.WarehouseId == warehouseId && m.ProductId == productId)
            .SumAsync(m => m.Quantity);
        stockAfterVoid.Should().Be(100m);
    }
}
