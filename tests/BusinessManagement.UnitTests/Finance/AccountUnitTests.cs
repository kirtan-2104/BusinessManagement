using BusinessManagement.Finance.Core.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Finance;

public class AccountUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public void Constructor_NormalizesCodeToUppercaseAndTrimsWhitespace()
    {
        // Act
        var account = new Account(
            Guid.NewGuid(),
            _tenantId,
            "  1200a  ",
            "  Accounts Receivable  ",
            AccountClassification.Asset,
            AccountCategory.AccountsReceivable);

        // Assert
        account.Code.Should().Be("1200A");
        account.Name.Should().Be("Accounts Receivable");
        account.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithEmptyCode_ThrowsArgumentException(string? invalidCode)
    {
        // Act & Assert
        FluentActions.Invoking(() => new Account(
            Guid.NewGuid(),
            _tenantId,
            invalidCode!,
            "Valid Name",
            AccountClassification.Asset,
            AccountCategory.BankAndCash))
        .Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Update_WhenAccountIsOwnParent_ThrowsInvalidOperationException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var account = new Account(
            id,
            _tenantId,
            "1000",
            "Cash",
            AccountClassification.Asset,
            AccountCategory.BankAndCash);

        // Act & Assert
        account.Invoking(a => a.Update("New Cash", null, AccountCategory.BankAndCash, id))
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*own parent*");
    }

    [Fact]
    public void Deactivate_WhenSystemAccount_ThrowsInvalidOperationException()
    {
        // Arrange
        var account = new Account(
            Guid.NewGuid(),
            _tenantId,
            "1200",
            "Accounts Receivable Control",
            AccountClassification.Asset,
            AccountCategory.AccountsReceivable,
            isSystemAccount: true);

        // Act & Assert
        account.Invoking(a => a.Deactivate())
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*System control accounts cannot be deactivated*");
    }

    [Fact]
    public void DeactivateAndActivate_WhenNormalAccount_TogglesIsActive()
    {
        // Arrange
        var account = new Account(
            Guid.NewGuid(),
            _tenantId,
            "6050",
            "Office Snacks",
            AccountClassification.Expense,
            AccountCategory.OperatingExpense,
            isSystemAccount: false);

        // Act
        account.Deactivate();
        account.IsActive.Should().BeFalse();

        account.Activate();
        account.IsActive.Should().BeTrue();
    }
}
