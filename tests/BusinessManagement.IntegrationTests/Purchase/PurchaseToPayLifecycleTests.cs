using BusinessManagement.Finance.Tax;
using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Inventory.Services;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Purchase.Services;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Purchase;

public class PurchaseToPayLifecycleTests
{
    private static (
        MasterDataDbContext masterDb,
        TenancyDbContext tenancyDb,
        InventoryDbContext inventoryDb,
        PurchaseDbContext purchaseDb,
        PaymentDbContext paymentDb,
        PurchaseOrderService poService,
        GoodsReceiptService grnService,
        PurchaseBillService billService,
        PaymentService paymentService,
        StockMovementService stockService
    ) CreateTestContexts(TestTenantContext tenantContext, string dbName)
    {
        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;
        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(dbName).Options;
        var purchOptions = new DbContextOptionsBuilder<PurchaseDbContext>().UseInMemoryDatabase(dbName).Options;
        var payOptions = new DbContextOptionsBuilder<PaymentDbContext>().UseInMemoryDatabase(dbName).Options;

        var userContext = new TestCurrentUserContext();
        var taxCalc = new GstTaxCalculator();

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext);
        var inventoryDb = new InventoryDbContext(invOptions, tenantContext, userContext);
        var purchaseDb = new PurchaseDbContext(purchOptions, tenantContext, userContext);
        var paymentDb = new PaymentDbContext(payOptions, tenantContext, userContext);

        var stockService = new StockMovementService(inventoryDb, masterDb, tenancyDb, tenantContext, userContext);
        var poService = new PurchaseOrderService(purchaseDb, masterDb, tenancyDb, tenantContext, userContext);
        var grnService = new GoodsReceiptService(purchaseDb, masterDb, tenancyDb, stockService, tenantContext, userContext);
        var billService = new PurchaseBillService(purchaseDb, masterDb, tenancyDb, taxCalc, tenantContext, userContext);
        var paymentService = new PaymentService(paymentDb, purchaseDb, masterDb, tenancyDb, tenantContext, userContext);

        return (masterDb, tenancyDb, inventoryDb, purchaseDb, paymentDb, poService, grnService, billService, paymentService, stockService);
    }

    [Fact]
    public async Task Complete_PurchaseToPay_Lifecycle_Succeeds_With_Stock_And_Settlement()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "PLASTIC_CORP" };

        var (masterDb, tenancyDb, invDb, purchDb, payDb, poService, grnService, billService, paymentService, stockService) =
            CreateTestContexts(tenant, dbName);

        // 1. Master Data Setup
        var branch = new Branch(Guid.NewGuid(), tenant.TenantId, "BR-MUMBAI", "Mumbai HQ", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDb.Branches.Add(branch);

        var warehouse = new Warehouse(Guid.NewGuid(), tenant.TenantId, branch.Id, "WH-CENTRAL", "Bhiwandi Godown");
        tenancyDb.Warehouses.Add(warehouse);

        var supplier = new Party(Guid.NewGuid(), tenant.TenantId, "SUPP-RELIANCE", "Reliance Industries Ltd", PartyType.Supplier,
            gstNumber: "27AAACR5055K1Z1", state: "Maharashtra", stateCode: "27", creditLimit: 1000000m, creditDays: 30);
        masterDb.Parties.Add(supplier);

        var product = new Product(Guid.NewGuid(), tenant.TenantId, "POLY-PP-RAF", "PP Raffia Homopolymer", "KG",
            purchasePrice: 115.00m, sellingPrice: 122.00m, gstRatePercent: 18.00m);
        product.SetSecondaryUnit("BAG", 25.0000m);
        masterDb.Products.Add(product);

        await tenancyDb.SaveChangesAsync();
        await masterDb.SaveChangesAsync();

        // 2. Create and Approve Purchase Order (PO)
        var poCreate = new CreatePurchaseOrderDto(
            BranchId: branch.Id,
            SupplierId: supplier.Id,
            OrderDate: DateTime.UtcNow,
            ExpectedDeliveryDate: DateTime.UtcNow.AddDays(7),
            Currency: "INR",
            Notes: "Urgent shipment for extruder unit",
            Items: [
                new CreatePurchaseOrderItemDto(
                    ProductId: product.Id,
                    OrderedQty: 2000m, // 2,000 KG
                    UnitCode: "KG",
                    UnitPrice: 115.00m,
                    DiscountPercent: 0m,
                    TaxPercent: 18.00m
                )
            ]
        );

        var po = await poService.CreateOrderAsync(poCreate);
        po.Status.Should().Be(PurchaseOrderStatus.Draft);
        po.SubTotal.Should().Be(230000.00m);
        po.TotalTaxAmount.Should().Be(41400.00m);
        po.TotalAmount.Should().Be(271400.00m);

        po = await poService.SubmitOrderAsync(po.Id);
        po.Status.Should().Be(PurchaseOrderStatus.Submitted);

        po = await poService.ApproveOrderAsync(po.Id);
        po.Status.Should().Be(PurchaseOrderStatus.Approved);

        // 3. Receive Goods via GRN (Dual Unit: 80 Bags = 2,000 KG)
        var grnCreate = new CreateGoodsReceiptDto(
            BranchId: branch.Id,
            WarehouseId: warehouse.Id,
            SupplierId: supplier.Id,
            ReceivedDate: DateTime.UtcNow,
            PurchaseOrderId: po.Id,
            ChallanNumber: "CH-REL-88912",
            VehicleNumber: "MH-04-AZ-2020",
            Notes: "Verified seal and weighed on weighbridge",
            Items: [
                new CreateGoodsReceiptItemDto(
                    ProductId: product.Id,
                    ReceivedQty: 2000m,
                    UnitCode: "KG",
                    ReceivedBags: 80m,
                    BatchNumber: "LOT-PP-2026-A1",
                    Remarks: "80 standard 25kg bags intact"
                )
            ]
        );

        var grn = await grnService.CreateReceiptAsync(grnCreate);
        grn.Status.Should().Be(GoodsReceiptStatus.Draft);

        grn = await grnService.InspectReceiptAsync(grn.Id, new InspectGoodsReceiptDto("QC_LEAD", "Melt flow index and weight verified OK"));
        grn.Status.Should().Be(GoodsReceiptStatus.Inspected);

        grn = await grnService.PostReceiptAsync(grn.Id);
        grn.Status.Should().Be(GoodsReceiptStatus.Posted);

        // 4. Verify Inventory Movement & PO Status Sync
        var updatedPo = await poService.GetOrderByIdAsync(po.Id);
        updatedPo.Status.Should().Be(PurchaseOrderStatus.Received);
        updatedPo.Items.First().ReceivedQty.Should().Be(2000m);

        var stockBalance = await stockService.GetProductStockAsync(warehouse.Id, product.Id);
        stockBalance.Should().Be(2000m);

        var detailedBalance = await stockService.GetProductBalanceAsync(warehouse.Id, product.Id);
        detailedBalance.BalanceQuantity.Should().Be(2000m);
        detailedBalance.SecondaryBalanceQuantity.Should().Be(80m);

        // 5. Create Purchase Bill with GST Verification
        var billCreate = new CreatePurchaseBillDto(
            BranchId: branch.Id,
            SupplierId: supplier.Id,
            SupplierInvoiceNumber: "INV-REL-2026-9901",
            BillDate: DateTime.UtcNow,
            DueDate: DateTime.UtcNow.AddDays(30),
            GoodsReceiptNoteId: grn.Id,
            PurchaseOrderId: po.Id,
            Notes: "Tax invoice received with e-Way bill",
            Items: [
                new CreatePurchaseBillItemDto(
                    ProductId: product.Id,
                    Quantity: 2000m,
                    UnitCode: "KG",
                    UnitPrice: 115.00m,
                    DiscountPercent: 0m,
                    TaxPercent: 18.00m
                )
            ]
        );

        var bill = await billService.CreateBillAsync(billCreate);
        bill.Status.Should().Be(PurchaseBillStatus.Draft);
        bill.SubTotal.Should().Be(230000.00m);
        // Intrastate check (27 == 27): CGST 9% (20,700) + SGST 9% (20,700), IGST 0
        bill.CgstAmount.Should().Be(20700.00m);
        bill.SgstAmount.Should().Be(20700.00m);
        bill.IgstAmount.Should().Be(0.00m);
        bill.TotalAmount.Should().Be(271400.00m);
        bill.BalanceDue.Should().Be(271400.00m);

        bill = await billService.PostBillAsync(bill.Id);
        bill.Status.Should().Be(PurchaseBillStatus.Posted);

        // 6. Duplicate Invoice Protection Check
        var duplicateAct = () => billService.CreateBillAsync(billCreate);
        await duplicateAct.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Duplicate invoices are not allowed*");

        // 7. Payment Settlement: Partial Payment
        var payment1 = await paymentService.CreateSupplierPaymentAsync(new CreateSupplierPaymentDto(
            BranchId: branch.Id,
            SupplierId: supplier.Id,
            PaymentDate: DateTime.UtcNow,
            Amount: 100000.00m,
            PaymentMethod: PaymentMethod.BankTransfer,
            ReferenceNumber: "NEFT-HDFC-991823",
            Notes: "Advance tranche payment",
            Allocations: [
                new PaymentAllocationInputDto(bill.Id, 100000.00m)
            ]
        ));

        payment1.Allocations.Should().HaveCount(1);
        payment1.Amount.Should().Be(100000.00m);

        var billAfterPayment1 = await billService.GetBillByIdAsync(bill.Id);
        billAfterPayment1.Status.Should().Be(PurchaseBillStatus.PartiallyPaid);
        billAfterPayment1.PaidAmount.Should().Be(100000.00m);
        billAfterPayment1.BalanceDue.Should().Be(171400.00m);

        // 8. Payment Settlement: Final Settlement
        var payment2 = await paymentService.CreateSupplierPaymentAsync(new CreateSupplierPaymentDto(
            BranchId: branch.Id,
            SupplierId: supplier.Id,
            PaymentDate: DateTime.UtcNow.AddDays(5),
            Amount: 171400.00m,
            PaymentMethod: PaymentMethod.BankTransfer,
            ReferenceNumber: "RTGS-ICICI-004128",
            Notes: "Final balance settlement",
            Allocations: [
                new PaymentAllocationInputDto(bill.Id, 171400.00m)
            ]
        ));

        var billAfterPayment2 = await billService.GetBillByIdAsync(bill.Id);
        billAfterPayment2.Status.Should().Be(PurchaseBillStatus.Paid);
        billAfterPayment2.PaidAmount.Should().Be(271400.00m);
        billAfterPayment2.BalanceDue.Should().Be(0.00m);
    }

    [Fact]
    public async Task Interstate_PurchaseBill_Applies_Igst_Exclusively()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "INTERSTATE_CORP" };

        var (masterDb, tenancyDb, _, _, _, _, _, billService, _, _) = CreateTestContexts(tenant, dbName);

        // Branch in Maharashtra (27)
        var branch = new Branch(Guid.NewGuid(), tenant.TenantId, "BR-PUNE", "Pune Plant", stateCode: "27");
        tenancyDb.Branches.Add(branch);

        // Supplier in Gujarat (24)
        var supplier = new Party(Guid.NewGuid(), tenant.TenantId, "SUPP-OPAL", "ONGC Petro additions Ltd", PartyType.Supplier,
            stateCode: "24", gstNumber: "24AAACG1234F1Z9");
        masterDb.Parties.Add(supplier);

        var product = new Product(Guid.NewGuid(), tenant.TenantId, "HDPE-BLOW", "HDPE 5502", "KG", 110m, 116m, gstRatePercent: 18m);
        masterDb.Products.Add(product);

        await tenancyDb.SaveChangesAsync();
        await masterDb.SaveChangesAsync();

        var bill = await billService.CreateBillAsync(new CreatePurchaseBillDto(
            BranchId: branch.Id,
            SupplierId: supplier.Id,
            SupplierInvoiceNumber: "INV-OPAL-1002",
            BillDate: DateTime.UtcNow,
            DueDate: DateTime.UtcNow.AddDays(15),
            Items: [
                new CreatePurchaseBillItemDto(product.Id, 1000m, "KG", 110m, 0m, 18m)
            ]
        ));

        // SubTotal = 110,000. Interstate IGST 18% = 19,800. CGST = 0, SGST = 0.
        bill.SubTotal.Should().Be(110000m);
        bill.CgstAmount.Should().Be(0m);
        bill.SgstAmount.Should().Be(0m);
        bill.IgstAmount.Should().Be(19800m);
        bill.TotalTaxAmount.Should().Be(19800m);
        bill.TotalAmount.Should().Be(129800m);
    }

    [Fact]
    public async Task MultiTenancy_Isolation_Enforced_Across_Purchases()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantA = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_A" };
        var tenantB = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_B" };

        var (masterDbA, tenancyDbA, _, _, _, poServiceA, _, _, _, _) = CreateTestContexts(tenantA, dbName);
        var (_, _, _, _, _, poServiceB, _, _, _, _) = CreateTestContexts(tenantB, dbName);

        var branchA = new Branch(Guid.NewGuid(), tenantA.TenantId, "BR-A", "Branch A", stateCode: "27");
        var supplierA = new Party(Guid.NewGuid(), tenantA.TenantId, "SUPP-A", "Supplier A", PartyType.Supplier);
        var productA = new Product(Guid.NewGuid(), tenantA.TenantId, "PROD-A", "Product A", "KG", 100m, 110m);

        tenancyDbA.Branches.Add(branchA);
        masterDbA.Parties.Add(supplierA);
        masterDbA.Products.Add(productA);
        await tenancyDbA.SaveChangesAsync();
        await masterDbA.SaveChangesAsync();

        var poA = await poServiceA.CreateOrderAsync(new CreatePurchaseOrderDto(
            BranchId: branchA.Id,
            SupplierId: supplierA.Id,
            OrderDate: DateTime.UtcNow,
            ExpectedDeliveryDate: DateTime.UtcNow.AddDays(5),
            Items: [new CreatePurchaseOrderItemDto(productA.Id, 100m, "KG", 100m)]
        ));

        // Tenant B must not see Tenant A's PO
        var getByB = () => poServiceB.GetOrderByIdAsync(poA.Id);
        await getByB.Should().ThrowAsync<KeyNotFoundException>();

        var pagedB = await poServiceB.GetOrdersAsync(null, null, 1, 10);
        pagedB.TotalCount.Should().Be(0);
        pagedB.Items.Should().BeEmpty();
    }
}
