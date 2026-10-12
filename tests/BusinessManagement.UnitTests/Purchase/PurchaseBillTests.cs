using BusinessManagement.Modules.Purchase.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Purchase;

public class PurchaseBillTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _supplierId = Guid.NewGuid();

    [Fact]
    public void PurchaseBill_AddItem_CalculatesTotalsWithTaxes()
    {
        var bill = new PurchaseBill(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            billNumber: "BILL-202610-0001",
            supplierInvoiceNumber: "INV-SUPP-998",
            billDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30)
        );

        // 1000 qty @ 100 = 100,000. 0 discount. CGST 9,000, SGST 9,000, IGST 0. Total = 118,000
        bill.AddItem(
            productId: Guid.NewGuid(),
            quantity: 1000m,
            unitCode: "KG",
            unitPrice: 100m,
            discountPercent: 0m,
            taxPercent: 18m,
            cgstAmount: 9000m,
            sgstAmount: 9000m,
            igstAmount: 0m
        );

        bill.SubTotal.Should().Be(100000m);
        bill.CgstAmount.Should().Be(9000m);
        bill.SgstAmount.Should().Be(9000m);
        bill.IgstAmount.Should().Be(0m);
        bill.TotalTaxAmount.Should().Be(18000m);
        bill.TotalAmount.Should().Be(118000m);
        bill.BalanceDue.Should().Be(118000m);
        bill.PaidAmount.Should().Be(0m);
        bill.Status.Should().Be(PurchaseBillStatus.Draft);
    }

    [Fact]
    public void PurchaseBill_Post_LocksBillAgainstModifications()
    {
        var bill = new PurchaseBill(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            billNumber: "BILL-202610-0002",
            supplierInvoiceNumber: "INV-SUPP-999",
            billDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30)
        );

        bill.AddItem(Guid.NewGuid(), 100m, "KG", 50m, 0m, 18m, 450m, 450m, 0m);
        bill.Post("ACCOUNTANT_01");

        bill.Status.Should().Be(PurchaseBillStatus.Posted);
        bill.PostedAt.Should().NotBeNull();
        bill.PostedBy.Should().Be("ACCOUNTANT_01");

        var act = () => bill.AddItem(Guid.NewGuid(), 10m, "KG", 50m, 0m, 18m, 45m, 45m, 0m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot modify items on a posted or processed purchase bill*");
    }

    [Fact]
    public void PurchaseBill_RecordPayment_HandlesPartialAndFullSettlement()
    {
        var bill = new PurchaseBill(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            billNumber: "BILL-202610-0003",
            supplierInvoiceNumber: "INV-SUPP-1000",
            billDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30)
        );

        // Total = 10,000 + 1,800 = 11,800
        bill.AddItem(Guid.NewGuid(), 100m, "KG", 100m, 0m, 18m, 0m, 0m, 1800m);
        bill.Post("ACCOUNTANT");

        // Partial payment: 5,000
        bill.RecordPayment(5000m);
        bill.PaidAmount.Should().Be(5000m);
        bill.BalanceDue.Should().Be(6800m);
        bill.Status.Should().Be(PurchaseBillStatus.PartiallyPaid);

        // Overpayment while partially paid should throw exceeds balance due
        var actOverpay = () => bill.RecordPayment(7000m);
        actOverpay.Should().Throw<InvalidOperationException>()
            .WithMessage("*exceeds balance due*");

        // Final payment: 6,800
        bill.RecordPayment(6800m);
        bill.PaidAmount.Should().Be(11800m);
        bill.BalanceDue.Should().Be(0m);
        bill.Status.Should().Be(PurchaseBillStatus.Paid);

        // Further payment on fully paid bill should throw status error
        var actPaid = () => bill.RecordPayment(100m);
        actPaid.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot record payment on purchase bill with status Paid*");
    }
}
