using BusinessManagement.Modules.Retail.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Retail;

public class PosTransactionCalculationTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _registerId = Guid.NewGuid();
    private readonly Guid _shiftId = Guid.NewGuid();

    [Fact]
    public void PosTransaction_AddItemsAndPayments_CalculatesTotalsCorrectly()
    {
        var transaction = new PosTransaction(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            _registerId,
            _shiftId,
            "POS-20261015-001",
            customerName: "Walk-in Customer");

        // Item 1: 2 units @ 100 each, 18% tax = 200 + 36 = 236
        transaction.AddItem(
            Guid.NewGuid(),
            "SKU-001",
            "Basmati Rice",
            "8901234567890",
            "KG",
            unitPrice: 100m,
            quantity: 2m,
            discountAmount: 0m,
            taxRate: 18m,
            taxAmount: 36m);

        // Item 2: 1 unit @ 50, 5% tax = 50 + 2.5 = 52.5
        transaction.AddItem(
            Guid.NewGuid(),
            "SKU-002",
            "Sugar 1kg",
            "8909876543210",
            "KG",
            unitPrice: 50m,
            quantity: 1m,
            discountAmount: 0m,
            taxRate: 5m,
            taxAmount: 2.5m);

        transaction.SubTotal.Should().Be(250m);
        transaction.TaxAmount.Should().Be(38.5m);
        transaction.GrandTotal.Should().Be(288.5m);

        // Split payments: Cash 200 + UPI 88.5
        var p1 = transaction.AddPayment(PosPaymentMethod.Cash, 200m);
        var p2 = transaction.AddPayment(PosPaymentMethod.UPI, 88.5m, "UPI/987654321");

        transaction.Payments.Should().HaveCount(2);
        transaction.Payments.Sum(p => p.Amount).Should().Be(288.5m);
        transaction.Status.Should().Be(PosTransactionStatus.Completed);
    }

    [Fact]
    public void PosTransaction_Void_ShouldUpdateStatusAndNotes()
    {
        var transaction = new PosTransaction(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            _registerId,
            _shiftId,
            "POS-20261015-002");

        transaction.Void("Customer cancelled order at counter");

        transaction.Status.Should().Be(PosTransactionStatus.Voided);
        transaction.Notes.Should().Contain("Customer cancelled order");

        var act = () => transaction.Void("Second void attempt");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already voided*");
    }
}
