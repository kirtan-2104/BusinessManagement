using BusinessManagement.Modules.Payment.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Sales;

public class CustomerReceiptUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    [Fact]
    public void CustomerReceipt_AddAllocations_ComputesUnallocatedAdvanceCorrectly()
    {
        var receipt = new CustomerReceipt(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            receiptNumber: "CR-202610-0001",
            receiptDate: DateTime.UtcNow,
            amount: 50000m,
            paymentMethod: PaymentMethod.BankTransfer,
            referenceNumber: "UTR987654321"
        );

        var inv1 = Guid.NewGuid();
        var inv2 = Guid.NewGuid();

        receipt.AddAllocation(inv1, 20000m);
        receipt.AddAllocation(inv2, 15000m);

        receipt.AllocatedAmount.Should().Be(35000m);
        receipt.UnallocatedAmount.Should().Be(15000m); // 15,000 Advance
    }

    [Fact]
    public void CustomerReceipt_OverAllocation_ThrowsInvalidOperationException()
    {
        var receipt = new CustomerReceipt(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            receiptNumber: "CR-202610-0002",
            receiptDate: DateTime.UtcNow,
            amount: 10000m,
            paymentMethod: PaymentMethod.Cash
        );

        var act = () => receipt.AddAllocation(Guid.NewGuid(), 15000m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*cannot exceed receipt amount*");
    }

    [Fact]
    public void CustomerReceipt_Reverse_UpdatesReversalFields()
    {
        var receipt = new CustomerReceipt(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            receiptNumber: "CR-202610-0003",
            receiptDate: DateTime.UtcNow,
            amount: 10000m,
            paymentMethod: PaymentMethod.Cheque,
            referenceNumber: "CHQ-123456"
        );

        receipt.Reverse("Cheque bounced by bank", "FINANCE_USER");

        receipt.IsReversed.Should().BeTrue();
        receipt.ReversalReason.Should().Be("Cheque bounced by bank");
        receipt.ReversedBy.Should().Be("FINANCE_USER");
        receipt.ReversedAt.Should().NotBeNull();
    }
}
