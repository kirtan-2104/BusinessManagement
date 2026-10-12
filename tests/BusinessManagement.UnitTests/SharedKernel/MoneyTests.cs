using BusinessManagement.SharedKernel.Domain;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.SharedKernel;

public class MoneyTests
{
    [Fact]
    public void Create_WhenValidAmountAndCurrency_ShouldInstantiateCorrectly()
    {
        // Act
        var money = new Money(1500.50m, "inr");

        // Assert
        money.Amount.Should().Be(1500.50m);
        money.CurrencyCode.Should().Be("INR");
        money.IsPositive.Should().BeTrue();
        money.IsZero.Should().BeFalse();
        money.IsNegative.Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("US")]
    [InlineData("USDT")]
    public void Create_WhenInvalidCurrencyCode_ShouldThrowArgumentException(string? invalidCurrency)
    {
        // Act
        var act = () => new Money(100m, invalidCurrency!);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Add_WhenSameCurrency_ShouldReturnSum()
    {
        // Arrange
        var m1 = new Money(100m, "USD");
        var m2 = new Money(50.25m, "USD");

        // Act
        var result = m1 + m2;

        // Assert
        result.Amount.Should().Be(150.25m);
        result.CurrencyCode.Should().Be("USD");
    }

    [Fact]
    public void Add_WhenDifferentCurrency_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var m1 = new Money(100m, "USD");
        var m2 = new Money(50m, "EUR");

        // Act
        var act = () => m1 + m2;

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*different currencies*");
    }

    [Fact]
    public void Subtract_WhenSameCurrency_ShouldReturnDifference()
    {
        // Arrange
        var m1 = new Money(100m, "USD");
        var m2 = new Money(30m, "USD");

        // Act
        var result = m1 - m2;

        // Assert
        result.Amount.Should().Be(70m);
        result.CurrencyCode.Should().Be("USD");
    }

    [Fact]
    public void Multiply_WhenValidFactor_ShouldScaleAmount()
    {
        // Arrange
        var money = new Money(250m, "INR");

        // Act
        var result = money * 2.5m;

        // Assert
        result.Amount.Should().Be(625m);
        result.CurrencyCode.Should().Be("INR");
    }

    [Fact]
    public void Equality_WhenSameAmountAndCurrency_ShouldBeEqual()
    {
        // Arrange
        var m1 = new Money(100m, "USD");
        var m2 = new Money(100m, "USD");

        // Assert
        m1.Should().Be(m2);
        (m1 == m2).Should().BeTrue();
    }

    [Fact]
    public void Equality_WhenDifferentCurrency_ShouldNotBeEqual()
    {
        // Arrange
        var m1 = new Money(100m, "USD");
        var m2 = new Money(100m, "EUR");

        // Assert
        m1.Should().NotBe(m2);
        (m1 == m2).Should().BeFalse();
    }
}
