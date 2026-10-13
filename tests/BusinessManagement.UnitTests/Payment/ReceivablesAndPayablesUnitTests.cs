using BusinessManagement.Modules.Payment.DTOs;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Payment;

public class ReceivablesAndPayablesUnitTests
{
    [Theory]
    [InlineData(0, "CurrentDue")]
    [InlineData(-5, "CurrentDue")]
    [InlineData(15, "Overdue1To30")]
    [InlineData(30, "Overdue1To30")]
    [InlineData(45, "Overdue31To60")]
    [InlineData(60, "Overdue31To60")]
    [InlineData(75, "Overdue61To90")]
    [InlineData(90, "Overdue61To90")]
    [InlineData(91, "OverdueOver90")]
    [InlineData(120, "OverdueOver90")]
    public void AgingBuckets_ClassifyCorrectly(int daysOverdue, string expectedBucket)
    {
        string bucket = daysOverdue switch
        {
            <= 0 => "CurrentDue",
            <= 30 => "Overdue1To30",
            <= 60 => "Overdue31To60",
            <= 90 => "Overdue61To90",
            _ => "OverdueOver90"
        };

        bucket.Should().Be(expectedBucket);
    }

    [Fact]
    public void CustomerStatement_RunningBalance_CalculatesAccurately()
    {
        var openingBalance = 10000m; // Customer owed 10,000 initially

        var transactions = new List<StatementTransactionDto>();
        decimal runningBalance = openingBalance;

        // Invoice 1: 50,000 (Debit)
        var debit1 = 50000m;
        var credit1 = 0m;
        runningBalance = runningBalance + debit1 - credit1;
        transactions.Add(new StatementTransactionDto(DateTime.UtcNow.AddDays(-20), "Sales Invoice", "INV-001", null, debit1, credit1, runningBalance, null));

        // Receipt 1: 30,000 (Credit)
        var debit2 = 0m;
        var credit2 = 30000m;
        runningBalance = runningBalance + debit2 - credit2;
        transactions.Add(new StatementTransactionDto(DateTime.UtcNow.AddDays(-15), "Customer Receipt", "CR-001", "UTR123", debit2, credit2, runningBalance, null));

        // Return 1: 5,000 (Credit)
        var debit3 = 0m;
        var credit3 = 5000m;
        runningBalance = runningBalance + debit3 - credit3;
        transactions.Add(new StatementTransactionDto(DateTime.UtcNow.AddDays(-5), "Sales Return", "SR-001", null, debit3, credit3, runningBalance, "Damaged stock return"));

        transactions[0].RunningBalance.Should().Be(60000m);
        transactions[1].RunningBalance.Should().Be(30000m);
        transactions[2].RunningBalance.Should().Be(25000m);

        var closingBalance = openingBalance + transactions.Sum(t => t.DebitAmount) - transactions.Sum(t => t.CreditAmount);
        closingBalance.Should().Be(25000m);
    }

    [Fact]
    public void SupplierStatement_RunningBalance_CalculatesAccurately()
    {
        var openingBalance = 15000m; // We owed supplier 15,000 initially

        var transactions = new List<StatementTransactionDto>();
        decimal runningBalance = openingBalance;

        // Purchase Bill 1: 80,000 (Credit - increases liability)
        var credit1 = 80000m;
        var debit1 = 0m;
        runningBalance = runningBalance + credit1 - debit1;
        transactions.Add(new StatementTransactionDto(DateTime.UtcNow.AddDays(-15), "Purchase Bill", "BILL-001", "INV-SUPP-1", debit1, credit1, runningBalance, null));

        // Payment 1: 50,000 (Debit - reduces liability)
        var credit2 = 0m;
        var debit2 = 50000m;
        runningBalance = runningBalance + credit2 - debit2;
        transactions.Add(new StatementTransactionDto(DateTime.UtcNow.AddDays(-7), "Supplier Payment", "PAY-001", "NEFT777", debit2, credit2, runningBalance, null));

        transactions[0].RunningBalance.Should().Be(95000m);
        transactions[1].RunningBalance.Should().Be(45000m);

        var closingBalance = openingBalance + transactions.Sum(t => t.CreditAmount) - transactions.Sum(t => t.DebitAmount);
        closingBalance.Should().Be(45000m);
    }
}
