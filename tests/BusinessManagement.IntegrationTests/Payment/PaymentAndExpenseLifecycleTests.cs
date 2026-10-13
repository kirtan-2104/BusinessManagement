using BusinessManagement.Finance.Tax;
using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.Entities;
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
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Payment;

public class PaymentAndExpenseLifecycleTests
{
    private static (
        MasterDataDbContext masterDb,
        TenancyDbContext tenancyDb,
        PurchaseDbContext purchaseDb,
        SalesDbContext salesDb,
        PaymentDbContext paymentDb,
        PaymentService paymentService,
        CustomerReceiptService receiptService,
        ReceivablesService recService,
        PayablesService payService,
        ExpenseService expService,
        SalesInvoiceService invService
    ) CreateTestContexts(TestTenantContext tenantContext, string dbName)
    {
        var masterOptions = new DbContextOptionsBuilder<MasterDataDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;
        var purchaseOptions = new DbContextOptionsBuilder<PurchaseDbContext>().UseInMemoryDatabase(dbName).Options;
        var salesOptions = new DbContextOptionsBuilder<SalesDbContext>().UseInMemoryDatabase(dbName).Options;
        var payOptions = new DbContextOptionsBuilder<PaymentDbContext>().UseInMemoryDatabase(dbName).Options;

        var userContext = new TestCurrentUserContext();
        var taxCalc = new GstTaxCalculator();

        var masterDb = new MasterDataDbContext(masterOptions, tenantContext, userContext);
        var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext);
        var purchaseDb = new PurchaseDbContext(purchaseOptions, tenantContext, userContext);
        var salesDb = new SalesDbContext(salesOptions, tenantContext, userContext);
        var paymentDb = new PaymentDbContext(payOptions, tenantContext, userContext);

        var paymentService = new PaymentService(paymentDb, purchaseDb, masterDb, tenancyDb, tenantContext, userContext);
        var receiptService = new CustomerReceiptService(paymentDb, salesDb, masterDb, tenancyDb, tenantContext, userContext);
        var recService = new ReceivablesService(paymentDb, salesDb, masterDb, tenantContext);
        var payService = new PayablesService(paymentDb, purchaseDb, masterDb, tenantContext);
        var expService = new ExpenseService(paymentDb, tenancyDb, tenantContext, userContext);
        var invService = new SalesInvoiceService(salesDb, masterDb, tenancyDb, taxCalc, tenantContext, userContext);

        return (masterDb, tenancyDb, purchaseDb, salesDb, paymentDb, paymentService, receiptService, recService, payService, expService, invService);
    }

    [Fact]
    public async Task SupplierPayment_Lifecycle_Create_Allocate_And_Reverse()
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId, TenantCode = "POLYMER_ENTERPRISES" };
        var dbName = $"PaymentDb_{Guid.NewGuid()}";

        var (masterDb, tenancyDb, purchaseDb, _, paymentDb, paymentService, _, _, payService, _, _) =
            CreateTestContexts(tenantContext, dbName);

        // 1. Seed Branch & Supplier
        var branch = new Branch(Guid.NewGuid(), tenantId, "BR01", "Head Office", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDb.Branches.Add(branch);
        var supplier = new Party(Guid.NewGuid(), tenantId, "SUPP-001", "Reliance Petrochemicals", PartyType.Supplier,
            gstNumber: "27AAAAA0000A1Z5", state: "Maharashtra", stateCode: "27");
        masterDb.Parties.Add(supplier);
        await tenancyDb.SaveChangesAsync();
        await masterDb.SaveChangesAsync();

        // 2. Create and Post Purchase Bill for 100,000
        var bill = new PurchaseBill(
            Guid.NewGuid(),
            tenantId,
            branch.Id,
            supplier.Id,
            "BILL-202610-0001",
            "INV-REL-9999",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(30)
        );
        bill.AddItem(Guid.NewGuid(), 100m, "KG", 1000m, 0m, 0m, 0m, 0m, 0m); // 100,000 total
        bill.Post("PurchasingManager");
        purchaseDb.PurchaseBills.Add(bill);
        await purchaseDb.SaveChangesAsync();

        // 3. Create Supplier Payment with overpayment (120,000: 100,000 to bill, 20,000 advance)
        var createDto = new CreateSupplierPaymentDto(
            BranchId: branch.Id,
            SupplierId: supplier.Id,
            PaymentDate: DateTime.UtcNow,
            Amount: 120000m,
            PaymentMethod: PaymentMethod.BankTransfer,
            Currency: "INR",
            ReferenceNumber: "UTR-NEFT-991188",
            Notes: "Full settlement + advance",
            Allocations: new List<PaymentAllocationInputDto>
            {
                new(bill.Id, 100000m)
            }
        );

        var payment = await paymentService.CreateSupplierPaymentAsync(createDto);

        payment.Amount.Should().Be(120000m);
        payment.AllocatedAmount.Should().Be(100000m);
        payment.UnallocatedAmount.Should().Be(20000m); // 20,000 advance
        payment.IsReversed.Should().BeFalse();

        // Verify Bill is now Paid
        var updatedBill = await purchaseDb.PurchaseBills.FindAsync(bill.Id);
        updatedBill!.Status.Should().Be(PurchaseBillStatus.Paid);
        updatedBill.PaidAmount.Should().Be(100000m);
        updatedBill.BalanceDue.Should().Be(0m);

        // 4. Reverse Supplier Payment
        var reversedPayment = await paymentService.ReverseSupplierPaymentAsync(payment.Id, "Bank UTR rejected - insufficient funds");

        reversedPayment.IsReversed.Should().BeTrue();
        reversedPayment.ReversalReason.Should().Be("Bank UTR rejected - insufficient funds");

        // Verify Bill is restored to unpaid Posted status
        var restoredBill = await purchaseDb.PurchaseBills.FindAsync(bill.Id);
        restoredBill!.Status.Should().Be(PurchaseBillStatus.Posted);
        restoredBill.PaidAmount.Should().Be(0m);
        restoredBill.BalanceDue.Should().Be(100000m);
    }

    [Fact]
    public async Task Receivables_Aging_And_Statement_Lifecycle()
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId, TenantCode = "POLYMER_ENTERPRISES" };
        var dbName = $"ReceivablesDb_{Guid.NewGuid()}";

        var (masterDb, tenancyDb, _, salesDb, paymentDb, _, receiptService, recService, _, _, invService) =
            CreateTestContexts(tenantContext, dbName);

        // Seed Customer & Product
        var customer = new Party(Guid.NewGuid(), tenantId, "CUST-001", "Apex Polymers Pvt Ltd", PartyType.Customer,
            gstNumber: "27BBBPS1234F1Z9", state: "Maharashtra", stateCode: "27", creditLimit: 500000m, creditDays: 30);
        masterDb.Parties.Add(customer);
        var branch = new Branch(Guid.NewGuid(), tenantId, "BR-PUN", "Pune Central", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDb.Branches.Add(branch);
        var product = new Product(Guid.NewGuid(), tenantId, "POLY-PP-10", "PP Raffia Grade", "KG",
            purchasePrice: 100m, sellingPrice: 120m, gstRatePercent: 18m);
        masterDb.Products.Add(product);
        await masterDb.SaveChangesAsync();
        await tenancyDb.SaveChangesAsync();

        // 1. Create and Post Invoice 1 (Due in 30 days)
        var inv1Dto = await invService.CreateInvoiceAsync(new CreateSalesInvoiceDto(
            BranchId: branch.Id,
            CustomerId: customer.Id,
            InvoiceDate: DateTime.UtcNow,
            DueDate: DateTime.UtcNow.AddDays(30),
            Items: [
                new SalesInvoiceItemInputDto(
                    ProductId: product.Id,
                    Quantity: 500m,
                    UnitCode: "KG",
                    UnitPrice: 100m,
                    DiscountPercent: 0m,
                    TaxPercent: 0m
                )
            ]
        ));
        await invService.PostInvoiceAsync(inv1Dto.Id);

        // Check Aging
        var aging = await recService.GetCustomerAgingAsync();
        aging.Should().HaveCount(1);
        var customerAging = aging.Single();
        customerAging.CustomerId.Should().Be(customer.Id);
        customerAging.TotalOutstanding.Should().Be(50000m);
        customerAging.CurrentDue.Should().Be(50000m);

        // Check Statement
        var statement = await recService.GetCustomerStatementAsync(
            customer.Id,
            DateTime.UtcNow.AddDays(-30),
            DateTime.UtcNow.AddDays(35)
        );

        statement.TotalDebits.Should().Be(50000m);
        statement.TotalCredits.Should().Be(0m);
        statement.ClosingBalance.Should().Be(50000m);
        statement.Transactions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Expense_Lifecycle_Create_Approve_Cancel_And_Analytics()
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId, TenantCode = "POLYMER_ENTERPRISES" };
        var dbName = $"ExpenseDb_{Guid.NewGuid()}";

        var (_, tenancyDb, _, _, _, _, _, _, _, expService, _) =
            CreateTestContexts(tenantContext, dbName);

        var branch = new Branch(Guid.NewGuid(), tenantId, "BR01", "Main Plant", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDb.Branches.Add(branch);
        await tenancyDb.SaveChangesAsync();

        // 1. Get Categories (seeds standard categories)
        var categories = await expService.GetCategoriesAsync();
        categories.Should().NotBeEmpty();
        var rentCat = categories.First(c => c.Code == "EXP-RENT");
        var utilCat = categories.First(c => c.Code == "EXP-UTIL");

        // 2. Create Rent Expense
        var rentExpense = await expService.CreateExpenseAsync(new CreateExpenseDto(
            BranchId: branch.Id,
            ExpenseCategoryId: rentCat.Id,
            ExpenseDate: DateTime.UtcNow,
            Amount: 45000m,
            TaxAmount: 8100m,
            PaymentMethod: PaymentMethod.BankTransfer,
            PaidTo: "Industrial Park Realty",
            Description: "Godown monthly lease"
        ));

        rentExpense.Amount.Should().Be(45000m);
        rentExpense.TaxAmount.Should().Be(8100m);
        rentExpense.TotalAmount.Should().Be(53100m);
        rentExpense.Status.Should().Be(ExpenseStatus.Draft);

        // 3. Approve Expense
        var approvedRent = await expService.ApproveExpenseAsync(rentExpense.Id);
        approvedRent.Status.Should().Be(ExpenseStatus.Approved);

        // 4. Create and Cancel Utility Expense
        var utilExpense = await expService.CreateExpenseAsync(new CreateExpenseDto(
            BranchId: branch.Id,
            ExpenseCategoryId: utilCat.Id,
            ExpenseDate: DateTime.UtcNow,
            Amount: 5000m,
            PaymentMethod: PaymentMethod.UPI,
            PaidTo: "Electricity Board"
        ));

        var cancelledUtil = await expService.CancelExpenseAsync(utilExpense.Id, "Wrong meter number entered");
        cancelledUtil.Status.Should().Be(ExpenseStatus.Cancelled);
        cancelledUtil.CancellationReason.Should().Be("Wrong meter number entered");

        // 5. Analytics (cancelled expense excluded)
        var analytics = await expService.GetExpenseAnalyticsAsync(
            DateTime.UtcNow.AddDays(-7),
            DateTime.UtcNow.AddDays(7)
        );

        analytics.TotalExpense.Should().Be(53100m);
        analytics.TotalTax.Should().Be(8100m);
        analytics.VoucherCount.Should().Be(1);
        analytics.Categories.Should().HaveCount(1);
        analytics.Categories.Single().ExpenseCategoryCode.Should().Be("EXP-RENT");
    }

    [Fact]
    public async Task TenantIsolation_PaymentsAndExpenses_AreStrictlyIsolated()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var contextA = new TestTenantContext { TenantId = tenantA, TenantCode = "TENANT_A" };
        var contextB = new TestTenantContext { TenantId = tenantB, TenantCode = "TENANT_B" };
        var dbName = $"IsolationDb_{Guid.NewGuid()}";

        var (_, tenancyDbA, _, _, _, _, _, _, _, expServiceA, _) = CreateTestContexts(contextA, dbName);
        var (_, _, _, _, _, _, _, _, _, expServiceB, _) = CreateTestContexts(contextB, dbName);

        var branchA = new Branch(Guid.NewGuid(), tenantA, "BR-A", "Branch A", "27AAAAA0000A1Z5", "Maharashtra", "27");
        tenancyDbA.Branches.Add(branchA);
        await tenancyDbA.SaveChangesAsync();

        var catsA = await expServiceA.GetCategoriesAsync();
        var catA = catsA.First();

        await expServiceA.CreateExpenseAsync(new CreateExpenseDto(
            BranchId: branchA.Id,
            ExpenseCategoryId: catA.Id,
            ExpenseDate: DateTime.UtcNow,
            Amount: 10000m
        ));

        // Tenant A sees 1 expense
        var listA = await expServiceA.GetExpensesAsync(new ExpenseFilterDto(), 1, 20);
        listA.TotalCount.Should().Be(1);

        // Tenant B sees 0 expenses
        var listB = await expServiceB.GetExpensesAsync(new ExpenseFilterDto(), 1, 20);
        listB.TotalCount.Should().Be(0);
    }
}
