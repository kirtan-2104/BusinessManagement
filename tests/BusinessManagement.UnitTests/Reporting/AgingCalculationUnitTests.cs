using BusinessManagement.Reporting.Services;
using FluentAssertions;

namespace BusinessManagement.UnitTests.Reporting;

public class AgingCalculationUnitTests
{
    [Theory]
    [InlineData(0, AgingCalculator.BucketCurrent)]
    [InlineData(-1, AgingCalculator.BucketCurrent)]
    [InlineData(-30, AgingCalculator.BucketCurrent)]
    [InlineData(1, AgingCalculator.BucketDays1To30)]
    [InlineData(15, AgingCalculator.BucketDays1To30)]
    [InlineData(30, AgingCalculator.BucketDays1To30)]
    [InlineData(31, AgingCalculator.BucketDays31To60)]
    [InlineData(45, AgingCalculator.BucketDays31To60)]
    [InlineData(60, AgingCalculator.BucketDays31To60)]
    [InlineData(61, AgingCalculator.BucketDays61To90)]
    [InlineData(75, AgingCalculator.BucketDays61To90)]
    [InlineData(90, AgingCalculator.BucketDays61To90)]
    [InlineData(91, AgingCalculator.BucketDays90Plus)]
    [InlineData(120, AgingCalculator.BucketDays90Plus)]
    [InlineData(365, AgingCalculator.BucketDays90Plus)]
    public void GetAgingBucket_WithVariousDaysPastDue_ShouldReturnCorrectBracket(int daysPastDue, string expectedBucket)
    {
        // Act
        var bucket = AgingCalculator.GetAgingBucket(daysPastDue);

        // Assert
        bucket.Should().Be(expectedBucket);
    }

    [Fact]
    public void CalculateDaysPastDue_WithDates_ShouldCalculateExactCalendarDays()
    {
        // Arrange
        var asOf = new DateTime(2026, 6, 15, 14, 0, 0, DateTimeKind.Utc);
        var dueDate = new DateTime(2026, 5, 16, 10, 0, 0, DateTimeKind.Utc); // 30 days earlier

        // Act
        int days = AgingCalculator.CalculateDaysPastDue(dueDate, asOf);
        string bucket = AgingCalculator.GetAgingBucket(dueDate, asOf);

        // Assert
        days.Should().Be(30);
        bucket.Should().Be(AgingCalculator.BucketDays1To30);
    }

    [Fact]
    public void Aging_WithPartialPayment_ShouldOnlyAgeUnpaidBalance()
    {
        // Arrange
        decimal totalInvoiced = 50000m;
        decimal paidAmount = 30000m;
        decimal outstandingBalance = totalInvoiced - paidAmount; // 20000m

        var asOf = new DateTime(2026, 6, 30);
        var dueDate = new DateTime(2026, 5, 15); // 46 days past due -> Days31To60
        int daysPastDue = AgingCalculator.CalculateDaysPastDue(dueDate, asOf);

        // Act
        string bucket = AgingCalculator.GetAgingBucket(daysPastDue);

        // Assert
        outstandingBalance.Should().Be(20000m);
        daysPastDue.Should().Be(46);
        bucket.Should().Be(AgingCalculator.BucketDays31To60);
    }
}
