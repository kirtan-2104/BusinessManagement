using FluentAssertions;

namespace BusinessManagement.UnitTests.Reporting;

public class ProfitMarginCalculationUnitTests
{
    [Fact]
    public void CalculateMargin_WithNormalRevenueAndCost_ShouldReturnAccuratePercentage()
    {
        // Arrange
        decimal revenue = 100000m;
        decimal cost = 75000m;

        // Act
        decimal profit = revenue - cost;
        decimal marginPercent = revenue > 0 ? Math.Round((profit / revenue) * 100m, 2) : 0m;

        // Assert
        profit.Should().Be(25000m);
        marginPercent.Should().Be(25.00m);
    }

    [Fact]
    public void CalculateMargin_WithZeroRevenue_ShouldReturnZeroMarginWithoutDivideByZero()
    {
        // Arrange
        decimal revenue = 0m;
        decimal cost = 5000m;

        // Act
        decimal profit = revenue - cost;
        decimal marginPercent = revenue > 0 ? Math.Round((profit / revenue) * 100m, 2) : 0m;

        // Assert
        profit.Should().Be(-5000m);
        marginPercent.Should().Be(0m);
    }

    [Fact]
    public void CalculateMargin_WithZeroCost_ShouldReturn100PercentMargin()
    {
        // Arrange
        decimal revenue = 40000m;
        decimal cost = 0m;

        // Act
        decimal profit = revenue - cost;
        decimal marginPercent = revenue > 0 ? Math.Round((profit / revenue) * 100m, 2) : 0m;

        // Assert
        profit.Should().Be(40000m);
        marginPercent.Should().Be(100.00m);
    }

    [Fact]
    public void CalculateMargin_WithLoss_ShouldReturnNegativeMargin()
    {
        // Arrange
        decimal revenue = 80000m;
        decimal cost = 100000m;

        // Act
        decimal profit = revenue - cost;
        decimal marginPercent = revenue > 0 ? Math.Round((profit / revenue) * 100m, 2) : 0m;

        // Assert
        profit.Should().Be(-20000m);
        marginPercent.Should().Be(-25.00m);
    }
}
