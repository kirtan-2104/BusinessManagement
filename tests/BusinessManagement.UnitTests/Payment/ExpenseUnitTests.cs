using BusinessManagement.Modules.Payment.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Payment;

public class ExpenseUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();

    [Fact]
    public void ExpenseCategory_Creation_And_Update_Succeeds()
    {
        var category = new ExpenseCategory(
            id: _categoryId,
            tenantId: _tenantId,
            name: "Office Stationery",
            code: "EXP-STAT",
            description: "Paper and ink supplies"
        );

        category.Name.Should().Be("Office Stationery");
        category.Code.Should().Be("EXP-STAT");
        category.IsActive.Should().BeTrue();

        category.Update("General Office Supplies", "Updated description", false);
        category.Name.Should().Be("General Office Supplies");
        category.Description.Should().Be("Updated description");
        category.IsActive.Should().BeFalse();

        category.Activate();
        category.IsActive.Should().BeTrue();
    }

    [Fact]
    public void ExpenseCategory_EmptyName_ThrowsArgumentException()
    {
        var act = () => new ExpenseCategory(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            name: "   ",
            code: "EXP-BAD"
        );

        act.Should().Throw<ArgumentException>()
            .WithMessage("*name is required*");
    }

    [Fact]
    public void ExpenseEntry_Creation_ComputesTotalsCorrectly()
    {
        var expense = new ExpenseEntry(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            expenseCategoryId: _categoryId,
            expenseNumber: "EXP-202610-0001",
            expenseDate: DateTime.UtcNow,
            amount: 5000m,
            taxAmount: 900m,
            paymentMethod: PaymentMethod.UPI,
            currency: "INR",
            paidTo: "Local Transport Agency",
            referenceNumber: "UPI-TXN-112233",
            description: "Goods movement between local godowns"
        );

        expense.Amount.Should().Be(5000m);
        expense.TaxAmount.Should().Be(900m);
        expense.TotalAmount.Should().Be(5900m);
        expense.Status.Should().Be(ExpenseStatus.Draft);
        expense.PaidTo.Should().Be("Local Transport Agency");
        expense.PaymentMethod.Should().Be(PaymentMethod.UPI);
    }

    [Fact]
    public void ExpenseEntry_Approve_TransitionsStatus()
    {
        var expense = new ExpenseEntry(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            expenseCategoryId: _categoryId,
            expenseNumber: "EXP-202610-0002",
            expenseDate: DateTime.UtcNow,
            amount: 2500m,
            taxAmount: 0m,
            paymentMethod: PaymentMethod.Cash
        );

        expense.Approve("BranchManager");

        expense.Status.Should().Be(ExpenseStatus.Approved);
        expense.ApprovedBy.Should().Be("BranchManager");
        expense.ApprovedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ExpenseEntry_Cancel_RequiresReason_AndTransitionsStatus()
    {
        var expense = new ExpenseEntry(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            expenseCategoryId: _categoryId,
            expenseNumber: "EXP-202610-0003",
            expenseDate: DateTime.UtcNow,
            amount: 1500m,
            taxAmount: 0m,
            paymentMethod: PaymentMethod.Cash
        );

        var failAct = () => expense.Cancel("   ", "Admin");
        failAct.Should().Throw<ArgumentException>()
            .WithMessage("*Cancellation reason is required*");

        expense.Cancel("Duplicate claim submitted", "Admin");
        expense.Status.Should().Be(ExpenseStatus.Cancelled);
        expense.CancellationReason.Should().Be("Duplicate claim submitted");
        expense.CancelledBy.Should().Be("Admin");
        expense.CancelledAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ExpenseEntry_Approve_AfterCancelled_ThrowsInvalidOperationException()
    {
        var expense = new ExpenseEntry(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            expenseCategoryId: _categoryId,
            expenseNumber: "EXP-202610-0004",
            expenseDate: DateTime.UtcNow,
            amount: 800m,
            taxAmount: 0m,
            paymentMethod: PaymentMethod.Cash
        );

        expense.Cancel("Cancelled mistake", "Admin");

        var act = () => expense.Approve("Manager");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot approve expense with status Cancelled*");
    }
}
