using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Purchase.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Payment;

public class SupplierPaymentUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _supplierId = Guid.NewGuid();

    [Fact]
    public void SupplierPayment_AddAllocations_ComputesUnallocatedAdvanceCorrectly()
    {
        var payment = new SupplierPayment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            paymentNumber: "PAY-202610-0001",
            paymentDate: DateTime.UtcNow,
            amount: 50000m,
            paymentMethod: PaymentMethod.BankTransfer,
            referenceNumber: "NEFT12345678"
        );

        var bill1 = Guid.NewGuid();
        var bill2 = Guid.NewGuid();

        payment.AddAllocation(bill1, 20000m);
        payment.AddAllocation(bill2, 18000m);

        payment.AllocatedAmount.Should().Be(38000m);
        payment.UnallocatedAmount.Should().Be(12000m); // 12,000 Advance to supplier
        payment.IsReversed.Should().BeFalse();
    }

    [Fact]
    public void SupplierPayment_OverAllocation_ThrowsInvalidOperationException()
    {
        var payment = new SupplierPayment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            paymentNumber: "PAY-202610-0002",
            paymentDate: DateTime.UtcNow,
            amount: 10000m,
            paymentMethod: PaymentMethod.Cash
        );

        var act = () => payment.AddAllocation(Guid.NewGuid(), 15000m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*cannot exceed payment amount*");
    }

    [Fact]
    public void SupplierPayment_Reverse_UpdatesReversalFields()
    {
        var payment = new SupplierPayment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            paymentNumber: "PAY-202610-0003",
            paymentDate: DateTime.UtcNow,
            amount: 25000m,
            paymentMethod: PaymentMethod.Cheque,
            referenceNumber: "CHQ-001234"
        );

        payment.Reverse("Cheque bounced by bank", "FinanceManager");

        payment.IsReversed.Should().BeTrue();
        payment.ReversalReason.Should().Be("Cheque bounced by bank");
        payment.ReversedBy.Should().Be("FinanceManager");
        payment.ReversedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SupplierPayment_Reverse_Twice_ThrowsInvalidOperationException()
    {
        var payment = new SupplierPayment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            paymentNumber: "PAY-202610-0004",
            paymentDate: DateTime.UtcNow,
            amount: 15000m,
            paymentMethod: PaymentMethod.UPI
        );

        payment.Reverse("Mistake entry", "Cashier");

        var act = () => payment.Reverse("Another reason", "Cashier");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already reversed*");
    }

    [Fact]
    public void SupplierPayment_AddAllocation_AfterReversal_ThrowsInvalidOperationException()
    {
        var payment = new SupplierPayment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            paymentNumber: "PAY-202610-0005",
            paymentDate: DateTime.UtcNow,
            amount: 30000m,
            paymentMethod: PaymentMethod.BankTransfer
        );

        payment.Reverse("Cancelled", "Admin");

        var act = () => payment.AddAllocation(Guid.NewGuid(), 10000m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*reversed supplier payment*");
    }

    [Fact]
    public void PurchaseBill_ReversePayment_RestoresBalanceAndStatus()
    {
        var bill = new PurchaseBill(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            billNumber: "BILL-202610-0001",
            supplierInvoiceNumber: "INV-SUPP-999",
            billDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30)
        );

        bill.AddItem(Guid.NewGuid(), 100m, "KG", 1000m, 0m, 18m, 9000m, 9000m, 0m); // 100,000 + 18,000 = 118,000
        bill.Post("PurchasingOfficer");

        bill.Status.Should().Be(PurchaseBillStatus.Posted);
        bill.TotalAmount.Should().Be(118000m);
        bill.BalanceDue.Should().Be(118000m);
        bill.PaidAmount.Should().Be(0m);

        // Record partial payment
        bill.RecordPayment(50000m);
        bill.Status.Should().Be(PurchaseBillStatus.PartiallyPaid);
        bill.PaidAmount.Should().Be(50000m);
        bill.BalanceDue.Should().Be(68000m);

        // Reverse part of payment
        bill.ReversePayment(20000m);
        bill.Status.Should().Be(PurchaseBillStatus.PartiallyPaid);
        bill.PaidAmount.Should().Be(30000m);
        bill.BalanceDue.Should().Be(88000m);

        // Reverse remaining payment
        bill.ReversePayment(30000m);
        bill.Status.Should().Be(PurchaseBillStatus.Posted); // Back to unpaid Posted status
        bill.PaidAmount.Should().Be(0m);
        bill.BalanceDue.Should().Be(118000m);
    }
}
