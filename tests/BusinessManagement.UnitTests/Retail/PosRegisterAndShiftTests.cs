using BusinessManagement.Modules.Retail.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Retail;

public class PosRegisterAndShiftTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();

    [Fact]
    public void PosRegister_Creation_ShouldInitializeCorrectly()
    {
        var register = new PosRegister(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "REG-01",
            "Front Counter 1",
            _warehouseId);

        register.RegisterCode.Should().Be("REG-01");
        register.Name.Should().Be("Front Counter 1");
        register.IsActive.Should().BeTrue();
    }

    [Fact]
    public void PosShift_OpenShift_ShouldSetInitialBalances()
    {
        var registerId = Guid.NewGuid();
        var shift = new PosShift(
            Guid.NewGuid(),
            _tenantId,
            registerId,
            "cashier-123",
            "Alice Cashier",
            openingCash: 500m,
            notes: "Morning shift float");

        shift.Status.Should().Be(ShiftStatus.Open);
        shift.OpeningCash.Should().Be(500m);
        shift.ExpectedClosingCash.Should().Be(500m);
        shift.TotalSalesAmount.Should().Be(0m);
        shift.TotalTransactionsCount.Should().Be(0);
    }

    [Fact]
    public void PosShift_RecordPayments_ShouldTrackTenderBreakdownAndExpectedCash()
    {
        var shift = new PosShift(
            Guid.NewGuid(),
            _tenantId,
            Guid.NewGuid(),
            "cashier-123",
            "Alice Cashier",
            openingCash: 1000m);

        shift.RecordPayment(PosPaymentMethod.Cash, 250m);
        shift.RecordPayment(PosPaymentMethod.Card, 500m);
        shift.RecordPayment(PosPaymentMethod.UPI, 300m);
        shift.RecordPayment(PosPaymentMethod.LoyaltyPoints, 50m);
        shift.IncrementTransactionCount();

        shift.TotalCashPayments.Should().Be(250m);
        shift.TotalCardPayments.Should().Be(500m);
        shift.TotalUpiPayments.Should().Be(300m);
        shift.TotalLoyaltyRedeemed.Should().Be(50m);
        shift.TotalSalesAmount.Should().Be(1100m);
        shift.ExpectedClosingCash.Should().Be(1250m); // 1000 float + 250 cash
        shift.TotalTransactionsCount.Should().Be(1);
    }

    [Fact]
    public void PosShift_CloseShift_ShouldCalculateCashDiscrepancy()
    {
        var shift = new PosShift(
            Guid.NewGuid(),
            _tenantId,
            Guid.NewGuid(),
            "cashier-123",
            "Alice Cashier",
            openingCash: 1000m);

        shift.RecordPayment(PosPaymentMethod.Cash, 400m); // expected cash = 1400m

        // Physical cash counted is 1380m (shortage of 20m)
        shift.CloseShift(physicalCashCount: 1380m, notes: "Cash shortage of 20");

        shift.Status.Should().Be(ShiftStatus.Closed);
        shift.ClosingCash.Should().Be(1380m);
        shift.CashDifference.Should().Be(-20m);
        shift.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public void PosShift_RecordPaymentOnClosedShift_ShouldThrow()
    {
        var shift = new PosShift(
            Guid.NewGuid(),
            _tenantId,
            Guid.NewGuid(),
            "cashier-123",
            "Alice Cashier",
            openingCash: 500m);

        shift.CloseShift(500m);

        var act = () => shift.RecordPayment(PosPaymentMethod.Cash, 100m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*closed shift*");
    }
}
