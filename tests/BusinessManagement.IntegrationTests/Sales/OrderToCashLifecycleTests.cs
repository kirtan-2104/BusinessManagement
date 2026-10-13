using BusinessManagement.Finance.Tax;
using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.DTOs;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.Inventory.Services;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Sales;

public class OrderToCashLifecycleTests
{
    private static (
        MasterDataDbContext masterDb,
        TenancyDbContext tenancyDb,
        InventoryDbContext inventoryDb,
        SalesDbContext salesDb,
        PaymentDbContext paymentDb,
        SalesOrderService soService,
        DeliveryNoteService dnService,
        SalesInvoiceService invService,
        SalesReturnService srService,
        CustomerReceiptService receiptService,
        StockMovementService stockService
    ) CreateTestContexts(TestTenantContext tenantContext, string dbName)
    {
        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;
        var invOptions = new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(dbName).Options;
        var salesOptions = new DbContextOptionsBuilder<SalesDbContext>().UseInMemoryDatabase(dbName).Options;
        var payOptions = new DbContextOptionsBuilder<PaymentDbContext>().UseInMemoryDatabase(dbName).Options;

        var userContext = new TestCurrentUserContext();
        var taxCalc = new GstTaxCalculator();

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext);
        var inventoryDb = new InventoryDbContext(invOptions, tenantContext, userContext);
        var salesDb = new SalesDbContext(salesOptions, tenantContext, userContext);
        var paymentDb = new PaymentDbContext(payOptions, tenantContext, userContext);

        var stockService = new StockMovementService(inventoryDb, masterDb, tenancyDb, tenantContext, userContext);
        var soService = new SalesOrderService(salesDb, masterDb, tenancyDb, tenantContext, userContext);
        var dnService = new DeliveryNoteService(salesDb, masterDb, tenancyDb, stockService, tenantContext, userContext);
        var invService = new SalesInvoiceService(salesDb, masterDb, tenancyDb, taxCalc, tenantContext, userContext);
        var srService = new SalesReturnService(salesDb, masterDb, tenancyDb, stockService, tenantContext, userContext);
        var receiptService = new CustomerReceiptService(paymentDb, salesDb, masterDb, tenancyDb, tenantContext, userContext);

        return (masterDb, tenancyDb, inventoryDb, salesDb, paymentDb, soService, dnService, invService, srService, receiptService, stockService);
    }

    [Fact]
    public async Task Complete_OrderToCash_Lifecycle_Succeeds_With_StockDeduction_GstSplit_Settlement_And_Return()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "POLYMER_ENTERPRISES" };

        var (masterDb, tenancyDb, invDb, salesDb, payDb, soService, dnService, invService, srService, receiptService, stockService) =
            CreateTestContexts(tenant, dbName);

        // 1. Master Data Setup
        var branch = new Branch(Guid.NewGuid(), tenant.TenantId, "BR-MUMBAI", "Mumbai Main Branch", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDb.Branches.Add(branch);

        var warehouse = new Warehouse(Guid.NewGuid(), tenant.TenantId, branch.Id, "WH-CENTRAL", "Central Polymer Godown");
        tenancyDb.Warehouses.Add(warehouse);

        var customer = new Party(Guid.NewGuid(), tenant.TenantId, "CUST-SHREE-PACK", "Shree Packaging Ltd", PartyType.Customer,
            gstNumber: "27BBBPS1234F1Z9", state: "Maharashtra", stateCode: "27", creditLimit: 1000000m, creditDays: 30);
        masterDb.Parties.Add(customer);

        var product = new Product(Guid.NewGuid(), tenant.TenantId, "HDPE-BLOW-52", "HDPE Blow Moulding Grade", "KG",
            purchasePrice: 110.00m, sellingPrice: 130.00m, gstRatePercent: 18.00m);
        product.SetSecondaryUnit("BAG", 25.0000m);
        masterDb.Products.Add(product);

        await tenancyDb.SaveChangesAsync();
        await masterDb.SaveChangesAsync();

        // 2. Seed initial stock in Godown (10,000 KG / 400 Bags)
        await stockService.RecordMovementAsync(new RecordStockMovementDto(
            WarehouseId: warehouse.Id,
            ProductId: product.Id,
            MovementType: MovementType.PurchaseReceipt,
            Quantity: 10000m,
            UnitCode: "KG",
            ReferenceType: "InitialStock",
            ReferenceId: Guid.NewGuid(),
            ReferenceNumber: "INIT-001",
            MovementDate: DateTime.UtcNow,
            UnitCost: 110.00m,
            SecondaryQuantity: 400m,
            SecondaryUnitCode: "BAG"
        ));

        var initialStock = await stockService.GetProductStockAsync(warehouse.Id, product.Id);
        initialStock.Should().Be(10000m);

        // 3. Create and Confirm Sales Order (SO) - 4,000 KG @ Rs 130/KG
        var soCreate = new CreateSalesOrderDto(
            BranchId: branch.Id,
            CustomerId: customer.Id,
            OrderDate: DateTime.UtcNow,
            DeliveryDate: DateTime.UtcNow.AddDays(3),
            Currency: "INR",
            Notes: "4000 KG / 160 bags for bottle blowing line",
            Items: [
                new SalesOrderItemInputDto(
                    ProductId: product.Id,
                    OrderedQty: 4000m,
                    UnitCode: "KG",
                    UnitPrice: 130m,
                    DiscountPercent: 0m,
                    TaxPercent: 18m,
                    SecondaryQty: 160m,
                    SecondaryUnitCode: "BAG"
                )
            ]
        );

        var createdOrder = await soService.CreateOrderAsync(soCreate);
        createdOrder.Status.Should().Be(SalesOrderStatus.Draft);
        createdOrder.SubTotal.Should().Be(520000m);
        createdOrder.TotalTaxAmount.Should().Be(93600m);
        createdOrder.TotalAmount.Should().Be(613600m);

        // Verify Customer Credit Status
        var creditStatus = await soService.GetCustomerCreditStatusAsync(customer.Id);
        creditStatus.CreditLimit.Should().Be(1000000m);
        creditStatus.IsLimitExceeded.Should().BeFalse();

        // Confirm Order
        var confirmedOrder = await soService.ConfirmOrderAsync(createdOrder.Id);
        confirmedOrder.Status.Should().Be(SalesOrderStatus.Confirmed);

        // 4. Create and Dispatch Delivery Note (Dispatch Challan) - 4,000 KG
        var dnCreate = new CreateDeliveryNoteDto(
            BranchId: branch.Id,
            WarehouseId: warehouse.Id,
            CustomerId: customer.Id,
            DeliveryDate: DateTime.UtcNow,
            SalesOrderId: confirmedOrder.Id,
            VehicleNumber: "MH-04-AZ-9988",
            TransporterName: "Mahalaxmi Transport",
            Notes: "Dispatch of 160 bags HDPE",
            Items: [
                new DeliveryNoteItemInputDto(
                    ProductId: product.Id,
                    DispatchedQty: 4000m,
                    UnitCode: "KG",
                    SecondaryQty: 160m,
                    SecondaryUnitCode: "BAG",
                    BatchNumber: "LOT-2026-X1"
                )
            ]
        );

        var createdDelivery = await dnService.CreateDeliveryNoteAsync(dnCreate);
        createdDelivery.Status.Should().Be(DeliveryStatus.Draft);

        // Dispatch Challan (Stock deduction BR-SALE-02, BR-SALE-03)
        var dispatchedDelivery = await dnService.DispatchDeliveryNoteAsync(createdDelivery.Id);
        dispatchedDelivery.Status.Should().Be(DeliveryStatus.Dispatched);

        // Verify authoritative stock deduction in Inventory Ledger
        var remainingStock = await stockService.GetProductStockAsync(warehouse.Id, product.Id);
        remainingStock.Should().Be(6000m); // 10,000 - 4,000 = 6,000 KG remaining

        // Verify SalesOrder DeliveredQty and status transition
        var updatedOrder = await soService.GetOrderByIdAsync(confirmedOrder.Id);
        updatedOrder.Status.Should().Be(SalesOrderStatus.Delivered);
        updatedOrder.Items.Single().DeliveredQty.Should().Be(4000m);

        // 5. Test Negative Stock Safeguard (BR-SALE-02)
        // Request 8,000 KG when only 6,000 KG is available
        var excessDelivery = await dnService.CreateDeliveryNoteAsync(new CreateDeliveryNoteDto(
            BranchId: branch.Id,
            WarehouseId: warehouse.Id,
            CustomerId: customer.Id,
            DeliveryDate: DateTime.UtcNow,
            Items: [
                new DeliveryNoteItemInputDto(
                    ProductId: product.Id,
                    DispatchedQty: 8000m,
                    UnitCode: "KG"
                )
            ]
        ));

        var dispatchExcess = async () => await dnService.DispatchDeliveryNoteAsync(excessDelivery.Id);
        await dispatchExcess.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient stock*Negative stock is disallowed*");

        // 6. Create and Post Sales Invoice (Intra-state GST BR-SALE-06, Immutability BR-SALE-08)
        var invCreate = new CreateSalesInvoiceDto(
            BranchId: branch.Id,
            CustomerId: customer.Id,
            InvoiceDate: DateTime.UtcNow,
            DueDate: DateTime.UtcNow.AddDays(30),
            SalesOrderId: confirmedOrder.Id,
            DeliveryNoteId: dispatchedDelivery.Id,
            Currency: "INR",
            Notes: "Invoice against SO and Challan",
            Items: [
                new SalesInvoiceItemInputDto(
                    ProductId: product.Id,
                    Quantity: 4000m,
                    UnitCode: "KG",
                    UnitPrice: 130m,
                    DiscountPercent: 0m,
                    TaxPercent: 18m,
                    SecondaryQuantity: 160m,
                    SecondaryUnitCode: "BAG"
                )
            ]
        );

        var createdInvoice = await invService.CreateInvoiceAsync(invCreate);
        createdInvoice.Status.Should().Be(SalesInvoiceStatus.Draft);
        createdInvoice.IsInterState.Should().BeFalse();
        createdInvoice.CgstAmount.Should().Be(46800m); // 9% of 520,000
        createdInvoice.SgstAmount.Should().Be(46800m); // 9% of 520,000
        createdInvoice.IgstAmount.Should().Be(0m);
        createdInvoice.TotalTaxAmount.Should().Be(93600m);
        createdInvoice.TotalAmount.Should().Be(613600m);
        createdInvoice.OutstandingBalance.Should().Be(613600m);

        // Post Invoice
        var postedInvoice = await invService.PostInvoiceAsync(createdInvoice.Id);
        postedInvoice.Status.Should().Be(SalesInvoiceStatus.Posted);

        // Verify SalesOrder Invoiced progress
        var invoicedOrder = await soService.GetOrderByIdAsync(confirmedOrder.Id);
        invoicedOrder.Status.Should().Be(SalesOrderStatus.Invoiced);
        invoicedOrder.Items.Single().InvoicedQty.Should().Be(4000m);

        // 7. Customer Receipt & Multi-Invoice Allocation
        var receiptCreate = new CreateCustomerReceiptDto(
            BranchId: branch.Id,
            CustomerId: customer.Id,
            ReceiptDate: DateTime.UtcNow,
            Amount: 613600m,
            PaymentMethod: PaymentMethod.BankTransfer,
            ReferenceNumber: "NEFT-HDFC-99112233",
            Notes: "Full payment against invoice",
            Allocations: [
                new CustomerReceiptAllocationInputDto(
                    SalesInvoiceId: postedInvoice.Id,
                    AllocatedAmount: 613600m
                )
            ]
        );

        var createdReceipt = await receiptService.CreateCustomerReceiptAsync(receiptCreate);
        createdReceipt.Amount.Should().Be(613600m);
        createdReceipt.AllocatedAmount.Should().Be(613600m);
        createdReceipt.UnallocatedAmount.Should().Be(0m);
        createdReceipt.IsReversed.Should().BeFalse();

        // Verify Invoice is now Fully Paid
        var paidInvoice = await invService.GetInvoiceByIdAsync(postedInvoice.Id);
        paidInvoice.Status.Should().Be(SalesInvoiceStatus.Paid);
        paidInvoice.PaidAmount.Should().Be(613600m);
        paidInvoice.OutstandingBalance.Should().Be(0m);

        // 8. Reverse Customer Receipt
        var reversedReceipt = await receiptService.ReverseReceiptAsync(createdReceipt.Id, "Cheque bounced / RTGS rejected");
        reversedReceipt.IsReversed.Should().BeTrue();
        reversedReceipt.ReversalReason.Should().Be("Cheque bounced / RTGS rejected");

        // Verify Invoice balance is restored back to Outstanding
        var restoredInvoice = await invService.GetInvoiceByIdAsync(postedInvoice.Id);
        restoredInvoice.Status.Should().Be(SalesInvoiceStatus.Posted);
        restoredInvoice.PaidAmount.Should().Be(0m);
        restoredInvoice.OutstandingBalance.Should().Be(613600m);

        // 9. Sales Return (Restocking Godown BR-SALE-10)
        // Customer returns 200 KG of material
        var returnCreate = new CreateSalesReturnDto(
            BranchId: branch.Id,
            WarehouseId: warehouse.Id,
            CustomerId: customer.Id,
            ReturnDate: DateTime.UtcNow,
            Reason: "Slight discoloration in 8 bags",
            SalesInvoiceId: restoredInvoice.Id,
            DeliveryNoteId: dispatchedDelivery.Id,
            Notes: "Accepted back into Bhiwandi godown",
            Items: [
                new SalesReturnItemInputDto(
                    ProductId: product.Id,
                    ReturnQty: 200m,
                    UnitCode: "KG",
                    UnitPrice: 130m,
                    TaxPercent: 18m,
                    SecondaryQty: 8m,
                    SecondaryUnitCode: "BAG",
                    BatchNumber: "LOT-2026-X1"
                )
            ]
        );

        var createdReturn = await srService.CreateReturnAsync(returnCreate);
        createdReturn.Status.Should().Be(SalesReturnStatus.Draft);
        createdReturn.SubTotal.Should().Be(26000m); // 200 * 130
        createdReturn.TotalTaxAmount.Should().Be(4680m); // 18% of 26000
        createdReturn.TotalCreditAmount.Should().Be(30680m);

        // Complete Return (Restores stock to inventory ledger)
        var completedReturn = await srService.CompleteReturnAsync(createdReturn.Id);
        completedReturn.Status.Should().Be(SalesReturnStatus.Completed);

        // Verify warehouse stock increased back by 200 KG
        var finalStock = await stockService.GetProductStockAsync(warehouse.Id, product.Id);
        finalStock.Should().Be(6200m); // 6,000 + 200 = 6,200 KG!
    }

    [Fact]
    public async Task MultiTenant_Isolation_SalesOrders_Are_Strictly_Partitioned()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantA = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_A" };
        var tenantB = new TestTenantContext { TenantId = Guid.NewGuid(), TenantCode = "TENANT_B" };

        var (masterDbA, tenancyDbA, _, salesDbA, _, soServiceA, _, _, _, _, _) = CreateTestContexts(tenantA, dbName);
        var (_, _, _, _, _, soServiceB, _, _, _, _, _) = CreateTestContexts(tenantB, dbName);

        // Setup Tenant A data
        var branchA = new Branch(Guid.NewGuid(), tenantA.TenantId, "BR-A", "Branch A");
        tenancyDbA.Branches.Add(branchA);

        var custA = new Party(Guid.NewGuid(), tenantA.TenantId, "CUST-A", "Customer A", PartyType.Customer);
        masterDbA.Parties.Add(custA);

        var prodA = new Product(Guid.NewGuid(), tenantA.TenantId, "PROD-A", "Product A", "KG", 100m, 120m);
        masterDbA.Products.Add(prodA);

        await tenancyDbA.SaveChangesAsync();
        await masterDbA.SaveChangesAsync();

        var orderA = await soServiceA.CreateOrderAsync(new CreateSalesOrderDto(
            BranchId: branchA.Id,
            CustomerId: custA.Id,
            OrderDate: DateTime.UtcNow,
            Items: [new SalesOrderItemInputDto(prodA.Id, 100m, "KG", 120m)]
        ));

        // Tenant A sees order
        var ordersA = await soServiceA.GetOrdersAsync();
        ordersA.Should().ContainSingle(o => o.Id == orderA.Id);

        // Tenant B sees nothing
        var ordersB = await soServiceB.GetOrdersAsync();
        ordersB.Should().BeEmpty();

        // Tenant B attempting to fetch Tenant A's order by ID throws KeyNotFoundException
        var fetchByB = async () => await soServiceB.GetOrderByIdAsync(orderA.Id);
        await fetchByB.Should().ThrowAsync<KeyNotFoundException>();
    }
}
