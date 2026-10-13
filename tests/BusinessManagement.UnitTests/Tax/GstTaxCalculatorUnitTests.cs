using BusinessManagement.Finance.Tax;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Tax;

public class GstTaxCalculatorUnitTests
{
    private readonly GstTaxCalculator _calculator = new();

    [Fact]
    public void CalculateTax_Intrastate_SplitsEquallyIntoCgstAndSgst()
    {
        // Arrange: Both party and branch in Maharashtra ("27")
        decimal taxable = 10000.00m;
        decimal rate = 18.00m;

        // Act
        var result = _calculator.CalculateTax(taxable, rate, "27", "27");

        // Assert
        result.IsInterstate.Should().BeFalse();
        result.CgstRate.Should().Be(9.00m);
        result.SgstRate.Should().Be(9.00m);
        result.IgstRate.Should().Be(0.00m);
        result.CgstAmount.Should().Be(900.00m);
        result.SgstAmount.Should().Be(900.00m);
        result.IgstAmount.Should().Be(0.00m);
        result.TotalTaxAmount.Should().Be(1800.00m);
    }

    [Fact]
    public void CalculateTax_Interstate_AppliesFullIgst()
    {
        // Arrange: Party in Gujarat ("24") and Branch in Maharashtra ("27")
        decimal taxable = 10000.00m;
        decimal rate = 18.00m;

        // Act
        var result = _calculator.CalculateTax(taxable, rate, "24", "27");

        // Assert
        result.IsInterstate.Should().BeTrue();
        result.CgstRate.Should().Be(0.00m);
        result.SgstRate.Should().Be(0.00m);
        result.IgstRate.Should().Be(18.00m);
        result.CgstAmount.Should().Be(0.00m);
        result.SgstAmount.Should().Be(0.00m);
        result.IgstAmount.Should().Be(1800.00m);
        result.TotalTaxAmount.Should().Be(1800.00m);
    }

    [Theory]
    [InlineData(0, 18)]
    [InlineData(-100, 18)]
    [InlineData(1000, 0)]
    [InlineData(1000, -5)]
    public void CalculateTax_ZeroOrNegativeValues_ReturnsZeroTax(decimal taxable, decimal rate)
    {
        // Act
        var result = _calculator.CalculateTax(taxable, rate, "27", "27");

        // Assert
        result.TotalTaxAmount.Should().Be(0m);
        result.CgstAmount.Should().Be(0m);
        result.SgstAmount.Should().Be(0m);
        result.IgstAmount.Should().Be(0m);
    }

    [Fact]
    public void CalculateTax_FractionalAmounts_RoundsCorrectlyToTwoDecimalPlaces()
    {
        // 123.45 * 18% = 22.221 => CGST 11.11, SGST 11.11
        decimal taxable = 123.45m;
        decimal rate = 18.00m;

        // Act
        var result = _calculator.CalculateTax(taxable, rate, "27", "27");

        // Assert
        result.CgstAmount.Should().Be(11.11m);
        result.SgstAmount.Should().Be(11.11m);
        result.TotalTaxAmount.Should().Be(22.22m);
    }

    [Fact]
    public void CalculateDetailedTax_ReverseCharge_SetsTaxPayableByRecipient()
    {
        // Arrange: Transport service (GTA) under RCM (5%)
        var request = new TaxCalculationRequest(
            TaxableAmount: 5000.00m,
            TaxRatePercent: 5.00m,
            HsnCode: "9965",
            Regime: TaxRegime.GST_India,
            PartyStateCode: "27",
            BranchStateCode: "27",
            IsReverseCharge: true
        );

        // Act
        var detail = _calculator.CalculateDetailedTax(request);

        // Assert
        detail.IsReverseCharge.Should().BeTrue();
        detail.TaxPayableByRecipient.Should().BeTrue();
        detail.CgstRate.Should().Be(2.50m);
        detail.SgstRate.Should().Be(2.50m);
        detail.CgstAmount.Should().Be(125.00m);
        detail.SgstAmount.Should().Be(125.00m);
        detail.TotalTaxAmount.Should().Be(250.00m);
    }

    [Fact]
    public void CalculateDetailedTax_VatStandardRegime_AppliesSingleVatRate()
    {
        // Arrange: International VAT at 20%
        var request = new TaxCalculationRequest(
            TaxableAmount: 1000.00m,
            TaxRatePercent: 20.00m,
            Regime: TaxRegime.VAT_Standard
        );

        // Act
        var detail = _calculator.CalculateDetailedTax(request);

        // Assert
        detail.Regime.Should().Be(TaxRegime.VAT_Standard);
        detail.VatRate.Should().Be(20.00m);
        detail.VatAmount.Should().Be(200.00m);
        detail.CgstAmount.Should().Be(0m);
        detail.SgstAmount.Should().Be(0m);
        detail.IgstAmount.Should().Be(0m);
        detail.TotalTaxAmount.Should().Be(200.00m);
        detail.TotalLineAmount.Should().Be(1200.00m);
    }

    [Theory]
    [InlineData("27AAPFU0939F1ZV", "27")]
    [InlineData("24AAACA1111A1Z1", "24")]
    [InlineData("07AAAAA0000A1Z5", "07")]
    [InlineData("27", "27")]
    public void ExtractStateCodeFromGstin_ValidInputs_ReturnsExpectedTwoDigitCode(string gstin, string expectedState)
    {
        // Act
        var state = _calculator.ExtractStateCodeFromGstin(gstin);

        // Assert
        state.Should().Be(expectedState);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("INVALID_LONG_CODE")]
    public void ExtractStateCodeFromGstin_InvalidInputs_ReturnsNull(string? input)
    {
        // Act
        var state = _calculator.ExtractStateCodeFromGstin(input);

        // Assert
        state.Should().BeNull();
    }
}
