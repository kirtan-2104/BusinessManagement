using BusinessManagement.Finance.Core.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Finance;

public class JournalEntryUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _cashAccountId = Guid.NewGuid();
    private readonly Guid _salesAccountId = Guid.NewGuid();
    private readonly Guid _receivablesAccountId = Guid.NewGuid();

    [Fact]
    public void ValidateBalance_WithTwoBalancedLines_Succeeds()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-001",
            DateTime.UtcNow,
            "Cash sale transaction");

        entry.AddLine(_cashAccountId, debit: 1000m, credit: 0m, "Debit Cash");
        entry.AddLine(_salesAccountId, debit: 0m, credit: 1000m, "Credit Sales");

        // Act & Assert
        entry.Invoking(e => e.ValidateBalance()).Should().NotThrow();
        entry.TotalAmount.Should().Be(1000m);
    }

    [Fact]
    public void ValidateBalance_WithFewerThanTwoLines_ThrowsInvalidOperationException()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-002",
            DateTime.UtcNow,
            "Single line incomplete");

        entry.AddLine(_cashAccountId, debit: 1000m, credit: 0m);

        // Act & Assert
        entry.Invoking(e => e.ValidateBalance())
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*at least 2 lines*");
    }

    [Fact]
    public void ValidateBalance_WithUnbalancedDebitsAndCredits_ThrowsInvalidOperationException()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-003",
            DateTime.UtcNow,
            "Unbalanced entry");

        entry.AddLine(_cashAccountId, debit: 1000m, credit: 0m);
        entry.AddLine(_salesAccountId, debit: 0m, credit: 900m);

        // Act & Assert
        entry.Invoking(e => e.ValidateBalance())
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*unbalanced*Difference: 100.00*");
    }

    [Fact]
    public void ValidateBalance_WithZeroTotalDebit_ThrowsInvalidOperationException()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-004",
            DateTime.UtcNow,
            "Zero amounts");

        entry.AddLine(_cashAccountId, debit: 0.001m, credit: 0m);
        entry.ClearLines();

        // Act & Assert
        entry.Invoking(e => e.ValidateBalance())
            .Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AddLine_WithNegativeAmount_ThrowsArgumentException()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-005",
            DateTime.UtcNow,
            "Negative amount attempt");

        // Act & Assert
        entry.Invoking(e => e.AddLine(_cashAccountId, debit: -50m, credit: 0m))
            .Should().Throw<ArgumentException>()
            .WithMessage("*negative*");
    }

    [Fact]
    public void AddLine_WithBothDebitAndCredit_ThrowsArgumentException()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-006",
            DateTime.UtcNow,
            "Both sides attempt");

        // Act & Assert
        entry.Invoking(e => e.AddLine(_cashAccountId, debit: 100m, credit: 50m))
            .Should().Throw<ArgumentException>()
            .WithMessage("*cannot have both*");
    }

    [Fact]
    public void Post_WhenDraftAndBalanced_ChangesStatusToPosted()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "DRAFT-001",
            DateTime.UtcNow,
            "Valid post");

        entry.AddLine(_cashAccountId, debit: 500m, credit: 0m);
        entry.AddLine(_salesAccountId, debit: 0m, credit: 500m);

        // Act
        entry.Post("JE-202610-0001", "admin-user", DateTime.UtcNow);

        // Assert
        entry.Status.Should().Be(JournalEntryStatus.Posted);
        entry.EntryNumber.Should().Be("JE-202610-0001");
        entry.UpdatedBy.Should().Be("admin-user");
        entry.PostingDate.Should().NotBeNull();
    }

    [Fact]
    public void Post_WhenAlreadyPosted_ThrowsInvalidOperationException()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "DRAFT-002",
            DateTime.UtcNow,
            "Double post");

        entry.AddLine(_cashAccountId, debit: 500m, credit: 0m);
        entry.AddLine(_salesAccountId, debit: 0m, credit: 500m);
        entry.Post("JE-202610-0002", "admin-user");

        // Act & Assert
        entry.Invoking(e => e.Post("JE-202610-0002", "admin-user"))
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*already posted*");
    }

    [Fact]
    public void CreateOffsettingReversalEntry_SwapsDebitsAndCreditsAndMarksOriginalReversed()
    {
        // Arrange
        var entry = new JournalEntry(
            Guid.NewGuid(),
            _tenantId,
            _branchId,
            "JE-202610-0010",
            DateTime.UtcNow,
            "Original Sale");

        entry.AddLine(_receivablesAccountId, debit: 1500m, credit: 0m, "Debit AR");
        entry.AddLine(_salesAccountId, debit: 0m, credit: 1500m, "Credit Sales");
        entry.Post("JE-202610-0010", "admin-user");

        var reversalId = Guid.NewGuid();
        var reversalDate = DateTime.UtcNow.AddDays(1);

        // Act
        var reversalEntry = entry.CreateOffsettingReversalEntry(
            reversalId,
            "REV-202610-0001",
            "Customer cancelled contract",
            "supervisor-user",
            reversalDate);

        // Assert Original Entry
        entry.Status.Should().Be(JournalEntryStatus.Reversed);
        entry.IsReversed.Should().BeTrue();
        entry.ReversalReason.Should().Be("Customer cancelled contract");
        entry.ReversedBy.Should().Be("supervisor-user");
        entry.ReversingJournalEntryId.Should().Be(reversalId);

        // Assert Reversal Entry
        reversalEntry.Status.Should().Be(JournalEntryStatus.Posted);
        reversalEntry.EntryNumber.Should().Be("REV-202610-0001");
        reversalEntry.TotalAmount.Should().Be(1500m);
        reversalEntry.Lines.Should().HaveCount(2);

        var arLine = reversalEntry.Lines.First(l => l.AccountId == _receivablesAccountId);
        arLine.Debit.Should().Be(0m);
        arLine.Credit.Should().Be(1500m);

        var salesLine = reversalEntry.Lines.First(l => l.AccountId == _salesAccountId);
        salesLine.Debit.Should().Be(1500m);
        salesLine.Credit.Should().Be(0m);
    }
}
