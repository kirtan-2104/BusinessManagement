using BusinessManagement.Finance.Core.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Finance;

public class FinancialPeriodUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public void FiscalYear_WhenEndDateBeforeStartDate_ThrowsArgumentException()
    {
        // Act & Assert
        FluentActions.Invoking(() => new FiscalYear(
            Guid.NewGuid(),
            _tenantId,
            "Invalid Year",
            new DateTime(2026, 4, 1),
            new DateTime(2026, 3, 31)))
        .Should().Throw<ArgumentException>()
        .WithMessage("*after start date*");
    }

    [Fact]
    public void FinancialPeriod_WhenPeriodNumberOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Act & Assert
        FluentActions.Invoking(() => new FinancialPeriod(
            Guid.NewGuid(),
            _tenantId,
            Guid.NewGuid(),
            13,
            "Period 13",
            new DateTime(2026, 4, 1),
            new DateTime(2026, 4, 30)))
        .Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void IsDateWithinPeriod_ReturnsCorrectBoundaryChecks()
    {
        // Arrange
        var period = new FinancialPeriod(
            Guid.NewGuid(),
            _tenantId,
            Guid.NewGuid(),
            1,
            "Apr 2026",
            new DateTime(2026, 4, 1),
            new DateTime(2026, 4, 30));

        // Act & Assert
        period.IsDateWithinPeriod(new DateTime(2026, 4, 1)).Should().BeTrue();
        period.IsDateWithinPeriod(new DateTime(2026, 4, 15)).Should().BeTrue();
        period.IsDateWithinPeriod(new DateTime(2026, 4, 30)).Should().BeTrue();
        period.IsDateWithinPeriod(new DateTime(2026, 3, 31)).Should().BeFalse();
        period.IsDateWithinPeriod(new DateTime(2026, 5, 1)).Should().BeFalse();
    }

    [Fact]
    public void StatusTransitions_CloseLockAndReopen_UpdatesStatus()
    {
        // Arrange
        var period = new FinancialPeriod(
            Guid.NewGuid(),
            _tenantId,
            Guid.NewGuid(),
            2,
            "May 2026",
            new DateTime(2026, 5, 1),
            new DateTime(2026, 5, 31),
            FiscalPeriodStatus.Open);

        // Act & Assert
        period.Status.Should().Be(FiscalPeriodStatus.Open);

        period.Close();
        period.Status.Should().Be(FiscalPeriodStatus.Closed);

        period.Lock();
        period.Status.Should().Be(FiscalPeriodStatus.Locked);

        period.Reopen();
        period.Status.Should().Be(FiscalPeriodStatus.Open);
    }
}
