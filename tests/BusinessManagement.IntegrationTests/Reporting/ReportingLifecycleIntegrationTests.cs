using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Reporting.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Reporting;

public class ReportingLifecycleIntegrationTests
{
    private static (
        MasterDataDbContext masterDb,
        InventoryDbContext invDb,
        SalesDbContext salesDb,
        PurchaseDbContext purchaseDb,
        PaymentDbContext paymentDb,
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid product1Id,
        Guid product2Id,
        Guid customerId,
        Guid supplierId
    ) SetupTestContext(string dbPrefix)
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseInMemoryDatabase($"{dbPrefix}_Master")
            .Options;
        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase($"{dbPrefix}_Inv")
            .Options;
        var salesOptions = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase($"{dbPrefix}_Sales")
            .Options;
        var purchaseOptions = new DbContextOptionsBuilder<PurchaseDbContext>()
            .UseInMemoryDatabase($"{dbPrefix}_Purchase")
            .Options;
        var paymentOptions = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseInMemoryDatabase($"{dbPrefix}_Payment")
            .Options;

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var invDb = new InventoryDbContext(invOptions, tenantContext, userContext);
        var salesDb = new SalesDbContext(salesOptions, tenantContext, userContext);
        var purchaseDb = new PurchaseDbContext(purchaseOptions, tenantContext, userContext);
        var paymentDb = new PaymentDbContext(paymentOptions, tenantContext, userContext);

        // Seed master data
        var cat = new ProductCategory(Guid.NewGuid(), tenantId, "POLYMERS", "Polymers");
        masterDb.Categories.Add(cat);

        var p1 = new Product(Guid.NewGuid(), tenantId, "LLDPE-01", "LLDPE Polymer", "KG", 80m, 100m, "INR", cat.Id, "3901", 18m);
        var p2 = new Product(Guid.NewGuid(), tenantId, "PP-02", "Polypropylene", "KG", 90m, 120m, "INR", cat.Id, "3902", 18m);
        masterDb.Products.AddRange(p1, p2);

        var customer = new Party(Guid.NewGuid(), tenantId, "CUST-001", "ABC Plastics Pvt Ltd", PartyType.Customer, "27AABCA1234F1Z5", "27");
        var supplier = new Party(Guid.NewGuid(), tenantId, "SUPP-001", "Reliance Petrochem", PartyType.Supplier, "24AABCR5678F1Z2", "24");
        masterDb.Parties.AddRange(customer, supplier);
        masterDb.SaveChanges();

        // Seed inventory stock movements
        var m1 = new StockMovement(Guid.NewGuid(), tenantId, warehouseId, p1.Id, MovementType.PurchaseReceipt, 500m, "KG", "GRN", Guid.NewGuid(), "GRN-001", DateTime.UtcNow.AddDays(-20), 80m);
        var m2 = new StockMovement(Guid.NewGuid(), tenantId, warehouseId, p2.Id, MovementType.PurchaseReceipt, 1000m, "KG", "GRN", Guid.NewGuid(), "GRN-002", DateTime.UtcNow.AddDays(-20), 90m);
        invDb.StockMovements.AddRange(m1, m2);
        invDb.SaveChanges();

        return (masterDb, invDb, salesDb, purchaseDb, paymentDb, tenantId, branchId, warehouseId, p1.Id, p2.Id, customer.Id, supplier.Id);
    }

    [Fact]
    public async Task OwnerDashboardService_AggregatesKpisTrendsAndRankingsAccurately()
    {
        // Arrange
        var (masterDb, invDb, salesDb, purchaseDb, paymentDb, tenantId, branchId, warehouseId, p1Id, p2Id, custId, suppId) =
            SetupTestContext(nameof(OwnerDashboardService_AggregatesKpisTrendsAndRankingsAccurately));

        var now = DateTime.UtcNow;

        // Create posted sales invoice
        var invoice = new SalesInvoice(
            Guid.NewGuid(), tenantId, branchId, custId, "INV-1001", now.AddDays(-10), now.AddDays(-5), "27", false, "27AABCA1234F1Z5");
        invoice.AddItem(p1Id, 200m, "KG", 100m, 0m, 18m, "3901", 20000m, 9m, 1800m, 9m, 1800m, 0m, 0m, 23600m);
        invoice.Post("SYSTEM");
        invoice.RecordPayment(10000m); // Paid: 10,000, Outstanding: 13,600
        salesDb.SalesInvoices.Add(invoice);
        await salesDb.SaveChangesAsync();

        // Create posted purchase bill
        var bill = new PurchaseBill(
            Guid.NewGuid(), tenantId, branchId, suppId, "BILL-2001", "SUPP-INV-99", now.AddDays(-15), now.AddDays(15));
        bill.AddItem(p1Id, 500m, "KG", 80m, 0m, 18m, 3600m, 3600m, 0m); // SubTotal: 40,000, Tax: 7,200, Total: 47,200
        bill.Post("SYSTEM");
        bill.RecordPayment(20000m); // Paid: 20,000, BalanceDue: 27,200
        purchaseDb.PurchaseBills.Add(bill);
        await purchaseDb.SaveChangesAsync();

        // Create expense entry
        var expCat = new ExpenseCategory(Guid.NewGuid(), tenantId, "Rent", "RENT", "Office Rent");
        paymentDb.ExpenseCategories.Add(expCat);
        var exp = new ExpenseEntry(Guid.NewGuid(), tenantId, branchId, expCat.Id, "EXP-001", now.AddDays(-5), 5000m, 0m, PaymentMethod.BankTransfer);
        exp.Approve("SYSTEM");
        exp.MarkAsPaid();
        paymentDb.ExpenseEntries.Add(exp);

        // Receipts & Payments
        var receipt = new CustomerReceipt(Guid.NewGuid(), tenantId, branchId, custId, "REC-001", now.AddDays(-5), 10000m, PaymentMethod.BankTransfer);
        paymentDb.CustomerReceipts.Add(receipt);
        var payment = new SupplierPayment(Guid.NewGuid(), tenantId, branchId, suppId, "PAY-001", now.AddDays(-5), 20000m, PaymentMethod.BankTransfer);
        paymentDb.SupplierPayments.Add(payment);
        await paymentDb.SaveChangesAsync();

        var service = new OwnerDashboardService(salesDb, purchaseDb, paymentDb, invDb, masterDb);

        // Act
        var dashboard = await service.GetDashboardAsync("30d");

        // Assert
        dashboard.Should().NotBeNull();
        dashboard.Kpis.TotalRevenue.Should().Be(23600m);
        dashboard.Kpis.TotalPurchases.Should().Be(47200m);
        dashboard.Kpis.GrossProfit.Should().Be(23600m - 47200m);
        dashboard.Kpis.TotalReceivables.Should().Be(13600m);
        dashboard.Kpis.OverdueReceivables.Should().Be(13600m);
        dashboard.Kpis.TotalPayables.Should().Be(27200m);
        dashboard.Kpis.OverduePayables.Should().Be(0m); // Due date is in future (+15 days)
        dashboard.Kpis.TotalExpenses.Should().Be(5000m);
        dashboard.Kpis.NetCashFlow.Should().Be(10000m - 20000m - 5000m); // -15,000
        dashboard.Kpis.StockValuation.Should().Be((500m * 80m) + (1000m * 90m)); // 130,000

        dashboard.TopProducts.Should().HaveCount(1);
        dashboard.TopProducts[0].ProductCode.Should().Be("LLDPE-01");
        dashboard.TopProducts[0].Revenue.Should().Be(23600m);

        dashboard.TopCustomers.Should().HaveCount(1);
        dashboard.TopCustomers[0].CustomerName.Should().Be("ABC Plastics Pvt Ltd");
        dashboard.TopCustomers[0].TotalBilled.Should().Be(23600m);
    }

    [Fact]
    public async Task StockReportService_CalculatesTotalValuationAndQuantities()
    {
        // Arrange
        var (masterDb, invDb, _, _, _, _, _, _, _, _, _, _) =
            SetupTestContext(nameof(StockReportService_CalculatesTotalValuationAndQuantities));

        var service = new StockReportService(invDb, masterDb);

        // Act
        var report = await service.GetStockValuationReportAsync();

        // Assert
        report.Should().NotBeNull();
        report.TotalUniqueProducts.Should().Be(2);
        report.TotalQuantity.Should().Be(1500m);
        report.TotalValuation.Should().Be(130000m);
        report.Items.Should().HaveCount(2);
        report.Items.Should().Contain(i => i.ProductCode == "LLDPE-01" && i.CurrentStock == 500m && i.TotalValuation == 40000m);
        report.Items.Should().Contain(i => i.ProductCode == "PP-02" && i.CurrentStock == 1000m && i.TotalValuation == 90000m);
    }

    [Fact]
    public async Task AgingReportService_CategorizesReceivablesAndPayablesByBucket()
    {
        // Arrange
        var (masterDb, _, salesDb, purchaseDb, _, tenantId, branchId, _, p1Id, _, custId, suppId) =
            SetupTestContext(nameof(AgingReportService_CategorizesReceivablesAndPayablesByBucket));

        var asOf = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        // Customer invoice 1: due 2026-06-15 (15 days overdue -> Days1To30)
        var inv1 = new SalesInvoice(Guid.NewGuid(), tenantId, branchId, custId, "INV-A", asOf.AddDays(-25), asOf.AddDays(-15), "27", false);
        inv1.AddItem(p1Id, 10m, "KG", 100m, 0m, 18m, "3901", 1000m, 9m, 90m, 9m, 90m, 0m, 0m, 1180m);
        inv1.Post("SYSTEM");
        salesDb.SalesInvoices.Add(inv1);

        // Customer invoice 2: due 2026-05-15 (46 days overdue -> Days31To60)
        var inv2 = new SalesInvoice(Guid.NewGuid(), tenantId, branchId, custId, "INV-B", asOf.AddDays(-55), asOf.AddDays(-46), "27", false);
        inv2.AddItem(p1Id, 20m, "KG", 100m, 0m, 18m, "3901", 2000m, 9m, 180m, 9m, 180m, 0m, 0m, 2360m);
        inv2.Post("SYSTEM");
        salesDb.SalesInvoices.Add(inv2);

        // Supplier bill: due 2026-07-10 (not yet due -> Current)
        var bill = new PurchaseBill(Guid.NewGuid(), tenantId, branchId, suppId, "BILL-A", "SINV-1", asOf.AddDays(-10), asOf.AddDays(10));
        bill.AddItem(p1Id, 50m, "KG", 80m, 0m, 18m, 360m, 360m, 0m); // 4000 + 720 = 4720
        bill.Post("SYSTEM");
        purchaseDb.PurchaseBills.Add(bill);

        await salesDb.SaveChangesAsync();
        await purchaseDb.SaveChangesAsync();

        var service = new AgingReportService(salesDb, purchaseDb, masterDb);

        // Act
        var aging = await service.GetAgingReportAsync("All", asOf);

        // Assert
        aging.Receivables.TotalOutstanding.Should().Be(1180m + 2360m);
        aging.Receivables.Days1To30.Should().Be(1180m);
        aging.Receivables.Days31To60.Should().Be(2360m);
        aging.Receivables.Current.Should().Be(0m);

        aging.Payables.TotalOutstanding.Should().Be(4720m);
        aging.Payables.Current.Should().Be(4720m);
        aging.Payables.Days1To30.Should().Be(0m);
    }

    [Fact]
    public async Task TaxReportService_GeneratesAccurateOutwardVsInwardGstReconciliation()
    {
        // Arrange
        var (masterDb, _, salesDb, purchaseDb, _, tenantId, branchId, _, p1Id, _, custId, suppId) =
            SetupTestContext(nameof(TaxReportService_GeneratesAccurateOutwardVsInwardGstReconciliation));

        var now = DateTime.UtcNow;

        var invoice = new SalesInvoice(Guid.NewGuid(), tenantId, branchId, custId, "INV-TAX", now, now.AddDays(30), "27", false);
        invoice.AddItem(p1Id, 100m, "KG", 100m, 0m, 18m, "3901", 10000m, 9m, 900m, 9m, 900m, 0m, 0m, 11800m);
        invoice.Post("SYSTEM");
        salesDb.SalesInvoices.Add(invoice);

        var bill = new PurchaseBill(Guid.NewGuid(), tenantId, branchId, suppId, "BILL-TAX", "SINV-TAX", now, now.AddDays(30));
        bill.AddItem(p1Id, 50m, "KG", 80m, 0m, 18m, 360m, 360m, 0m); // Taxable: 4000, CGST: 360, SGST: 360
        bill.Post("SYSTEM");
        purchaseDb.PurchaseBills.Add(bill);

        await salesDb.SaveChangesAsync();
        await purchaseDb.SaveChangesAsync();

        var service = new TaxReportService(salesDb, purchaseDb, masterDb);

        // Act
        var taxReport = await service.GetStatutoryTaxReportAsync(now.AddDays(-1), now.AddDays(1));

        // Assert
        taxReport.TotalTaxableOutward.Should().Be(10000m);
        taxReport.TotalOutputCgst.Should().Be(900m);
        taxReport.TotalOutputSgst.Should().Be(900m);
        taxReport.TotalOutputTax.Should().Be(1800m);

        taxReport.TotalTaxableInward.Should().Be(4000m);
        taxReport.TotalInputCgst.Should().Be(360m);
        taxReport.TotalInputSgst.Should().Be(360m);
        taxReport.TotalInputTax.Should().Be(720m);

        taxReport.NetCgstPayable.Should().Be(900m - 360m); // 540
        taxReport.NetSgstPayable.Should().Be(900m - 360m); // 540
        taxReport.NetTotalTaxPayable.Should().Be(1080m);

        taxReport.OutwardHsnBreakdown.Should().Contain(h => h.HsnCode == "3901" && h.TotalTaxableValue == 10000m);
    }
}
