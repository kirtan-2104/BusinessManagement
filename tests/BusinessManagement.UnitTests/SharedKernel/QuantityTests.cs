using BusinessManagement.SharedKernel.Domain;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.SharedKernel;

public class QuantityTests
{
    [Fact]
    public void Create_WhenValidAmountAndUnit_ShouldInstantiateCorrectly()
    {
        // Act
        var qty = new Quantity(500.2500m, "kg");

        // Assert
        qty.Amount.Should().Be(500.2500m);
        qty.UnitCode.Should().Be("KG");
        qty.IsPositive.Should().BeTrue();
        qty.IsZero.Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WhenEmptyUnitCode_ShouldThrowArgumentException(string? invalidUnit)
    {
        // Act
        var act = () => new Quantity(10m, invalidUnit!);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Add_WhenSameUnit_ShouldReturnSum()
    {
        // Arrange
        var q1 = new Quantity(100.5m, "KG");
        var q2 = new Quantity(49.5m, "KG");

        // Act
        var result = q1 + q2;

        // Assert
        result.Amount.Should().Be(150.0m);
        result.UnitCode.Should().Be("KG");
    }

    [Fact]
    public void Add_WhenDifferentUnit_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var q1 = new Quantity(100m, "KG");
        var q2 = new Quantity(5m, "BAG");

        // Act
        var act = () => q1 + q2;

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*different units*");
    }

    [Fact]
    public void Subtract_WhenSameUnit_ShouldReturnDifference()
    {
        // Arrange
        var q1 = new Quantity(100m, "MT");
        var q2 = new Quantity(35m, "MT");

        // Act
        var result = q1 - q2;

        // Assert
        result.Amount.Should().Be(65m);
        result.UnitCode.Should().Be("MT");
    }

    [Fact]
    public void Equality_WhenSameAmountAndUnit_ShouldBeEqual()
    {
        // Arrange
        var q1 = new Quantity(100m, "KG");
        var q2 = new Quantity(100m, "KG");

        // Assert
        q1.Should().Be(q2);
        (q1 == q2).Should().BeTrue();
    }
}
