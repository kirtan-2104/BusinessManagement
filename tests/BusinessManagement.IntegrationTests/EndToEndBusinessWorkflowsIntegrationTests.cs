using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Sales.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.IntegrationTests;

public class EndToEndBusinessWorkflowsIntegrationTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _supplierId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Guid _productId = Guid.NewGuid();

    [Fact]
    public void ProcureToPay_CompleteLifecycle_EnforcesStockAndAccountingInvariants()
    {
        // 1. Create Purchase Order
        var poId = Guid.NewGuid();
        var purchaseOrder = new PurchaseOrder(
            id: poId,
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            orderNumber: "PO-2026-001",
            orderDate: DateTime.UtcNow);

        purchaseOrder.AddItem(
            productId: _productId,
            orderedQty: 100m,
            unitCode: "PCS",
            unitPrice: 500m,
            taxPercent: 18m);

        purchaseOrder.Approve();
        purchaseOrder.Status.Should().Be(PurchaseOrderStatus.Approved);
        purchaseOrder.TotalAmount.Should().Be(59000m); // 50,000 + 18% tax (9,000)

        // 2. Receive Goods in Warehouse (StockMovement ledger)
        var movementId = Guid.NewGuid();
        var receiptMovement = new StockMovement(
            id: movementId,
            tenantId: _tenantId,
            warehouseId: _warehouseId,
            productId: _productId,
            movementType: MovementType.PurchaseReceipt,
            quantity: 100m,
            unitCode: "PCS",
            referenceType: "PurchaseOrder",
            referenceId: poId,
            referenceNumber: "PO-2026-001",
            movementDate: DateTime.UtcNow,
            unitCost: 500m);

        receiptMovement.Quantity.Should().Be(100m);
        receiptMovement.MovementType.Should().Be(MovementType.PurchaseReceipt);

        // 3. Create & Post Purchase Bill
        var billId = Guid.NewGuid();
        var purchaseBill = new PurchaseBill(
            id: billId,
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            billNumber: "BILL-2026-001",
            supplierInvoiceNumber: "SUPP-INV-99",
            billDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30),
            purchaseOrderId: poId);

        purchaseBill.AddItem(
            productId: _productId,
            quantity: 100m,
            unitCode: "PCS",
            unitPrice: 500m,
            discountPercent: 0m,
            taxPercent: 18m,
            cgstAmount: 4500m,
            sgstAmount: 4500m,
            igstAmount: 0m);

        purchaseBill.SubTotal.Should().Be(50000m);
        purchaseBill.TotalAmount.Should().Be(59000m);

        purchaseBill.Post("test-purchaser");
        purchaseBill.Status.Should().Be(PurchaseBillStatus.Posted);
        purchaseBill.BalanceDue.Should().Be(59000m);

        // 4. Record Supplier Payment
        purchaseBill.RecordPayment(59000m);
        purchaseBill.Status.Should().Be(PurchaseBillStatus.Paid);
        purchaseBill.BalanceDue.Should().Be(0m);
        purchaseBill.PaidAmount.Should().Be(59000m);

        // 5. Post Balanced Double-Entry Financial Journal
        var journalId = Guid.NewGuid();
        var journalEntry = new JournalEntry(
            id: journalId,
            tenantId: _tenantId,
            branchId: _branchId,
            entryNumber: "JV-2026-001",
            date: DateTime.UtcNow,
            narration: "Purchase Bill BILL-2026-001 booking and tax settlement",
            sourceType: JournalSourceType.PurchaseBill,
            sourceDocumentId: billId,
            sourceDocumentNumber: "BILL-2026-001");

        var inventoryAccountId = Guid.NewGuid();
        var inputGstAccountId = Guid.NewGuid();
        var accountsPayableId = Guid.NewGuid();

        journalEntry.AddLine(inventoryAccountId, debit: 50000m, credit: 0m, "Inventory asset");
        journalEntry.AddLine(inputGstAccountId, debit: 9000m, credit: 0m, "Input GST asset");
        journalEntry.AddLine(accountsPayableId, debit: 0m, credit: 59000m, "Accounts Payable liability");

        journalEntry.Post("JV-2026-001", "chief-accountant");
        journalEntry.Status.Should().Be(JournalEntryStatus.Posted);
        journalEntry.TotalAmount.Should().Be(59000m);
    }

    [Fact]
    public void OrderToCash_CompleteLifecycle_EnforcesStockAndAccountingInvariants()
    {
        // 1. Create Sales Order
        var orderId = Guid.NewGuid();
        var salesOrder = new SalesOrder(
            id: orderId,
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            orderNumber: "SO-2026-001",
            orderDate: DateTime.UtcNow);

        salesOrder.AddItem(
            productId: _productId,
            orderedQty: 50m,
            unitCode: "PCS",
            unitPrice: 800m,
            taxPercent: 18m);

        salesOrder.Confirm();
        salesOrder.Status.Should().Be(SalesOrderStatus.Confirmed);
        salesOrder.TotalAmount.Should().Be(47200m); // 40,000 + 18% tax (7,200)

        // 2. Dispatch Goods (StockMovement reduction)
        var dispatchMovementId = Guid.NewGuid();
        var dispatchMovement = new StockMovement(
            id: dispatchMovementId,
            tenantId: _tenantId,
            warehouseId: _warehouseId,
            productId: _productId,
            movementType: MovementType.SalesIssue,
            quantity: -50m,
            unitCode: "PCS",
            referenceType: "SalesOrder",
            referenceId: orderId,
            referenceNumber: "SO-2026-001",
            movementDate: DateTime.UtcNow,
            unitCost: 500m);

        dispatchMovement.Quantity.Should().Be(-50m);
        dispatchMovement.MovementType.Should().Be(MovementType.SalesIssue);

        // 3. Create & Post Sales Invoice
        var invoiceId = Guid.NewGuid();
        var salesInvoice = new SalesInvoice(
            id: invoiceId,
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            invoiceNumber: "INV-2026-001",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(15),
            placeOfSupplyStateCode: "29",
            isInterState: false,
            salesOrderId: orderId);

        salesInvoice.AddItem(
            productId: _productId,
            quantity: 50m,
            unitCode: "PCS",
            unitPrice: 800m,
            discountPercent: 0m,
            taxPercent: 18m,
            hsnCode: "8471",
            taxableAmount: 40000m,
            cgstRate: 9m,
            cgstAmount: 3600m,
            sgstRate: 9m,
            sgstAmount: 3600m,
            igstRate: 0m,
            igstAmount: 0m,
            lineTotal: 47200m);

        salesInvoice.SubTotal.Should().Be(40000m);
        salesInvoice.TotalAmount.Should().Be(47200m);

        salesInvoice.Post("test-cashier");
        salesInvoice.Status.Should().Be(SalesInvoiceStatus.Posted);
        salesInvoice.OutstandingBalance.Should().Be(47200m);

        // 4. Record Customer Receipt
        salesInvoice.RecordPayment(47200m);
        salesInvoice.Status.Should().Be(SalesInvoiceStatus.Paid);
        salesInvoice.OutstandingBalance.Should().Be(0m);
        salesInvoice.PaidAmount.Should().Be(47200m);

        // 5. Post Balanced Double-Entry Financial Journal
        var journalEntry = new JournalEntry(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            entryNumber: "JV-SALES-001",
            date: DateTime.UtcNow,
            narration: "Sales invoice INV-2026-001 revenue & tax recognition",
            sourceType: JournalSourceType.SalesInvoice,
            sourceDocumentId: invoiceId,
            sourceDocumentNumber: "INV-2026-001");

        var bankAccountId = Guid.NewGuid();
        var salesRevenueId = Guid.NewGuid();
        var outputGstLiabilityId = Guid.NewGuid();

        journalEntry.AddLine(bankAccountId, debit: 47200m, credit: 0m, "Bank asset received");
        journalEntry.AddLine(salesRevenueId, debit: 0m, credit: 40000m, "Sales revenue income");
        journalEntry.AddLine(outputGstLiabilityId, debit: 0m, credit: 7200m, "Output GST liability");

        journalEntry.Post("JV-SALES-001", "chief-accountant");
        journalEntry.Status.Should().Be(JournalEntryStatus.Posted);
        journalEntry.TotalAmount.Should().Be(47200m);
    }

    [Fact]
    public void FinancialDoubleEntry_WhenUnbalanced_MustThrowAndRejectPosting()
    {
        var journalEntry = new JournalEntry(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            entryNumber: "JV-ERR-001",
            date: DateTime.UtcNow,
            narration: "Unbalanced fraudulent attempt");

        var acc1 = Guid.NewGuid();
        var acc2 = Guid.NewGuid();

        journalEntry.AddLine(acc1, debit: 1000m, credit: 0m, "Debit line");
        journalEntry.AddLine(acc2, debit: 0m, credit: 950m, "Under-credited line");

        var act = () => journalEntry.Post("JV-ERR-001", "auditor");

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*unbalanced*");

        journalEntry.Status.Should().Be(JournalEntryStatus.Draft);
    }
}
