using BusinessManagement.Finance.Tax;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Purchase;

public class GstTaxCalculatorTests
{
    private readonly GstTaxCalculator _calculator = new();

    [Fact]
    public void CalculateTax_Intrastate_SplitsEquallyIntoCgstAndSgst()
    {
        // Maharashtra to Maharashtra (StateCode 27)
        decimal taxable = 10000m;
        decimal gstRate = 18m;
        string supplierState = "27";
        string branchState = "27";

        var result = _calculator.CalculateTax(taxable, gstRate, supplierState, branchState);

        result.IsInterstate.Should().BeFalse();
        result.TaxableAmount.Should().Be(10000m);
        result.CgstRate.Should().Be(9m);
        result.CgstAmount.Should().Be(900m);
        result.SgstRate.Should().Be(9m);
        result.SgstAmount.Should().Be(900m);
        result.IgstRate.Should().Be(0m);
        result.IgstAmount.Should().Be(0m);
        result.TotalTaxAmount.Should().Be(1800m);
    }

    [Fact]
    public void CalculateTax_Interstate_ChargesFullIgst()
    {
        // Gujarat (24) to Maharashtra (27)
        decimal taxable = 50000m;
        decimal gstRate = 18m;
        string supplierState = "24";
        string branchState = "27";

        var result = _calculator.CalculateTax(taxable, gstRate, supplierState, branchState);

        result.IsInterstate.Should().BeTrue();
        result.TaxableAmount.Should().Be(50000m);
        result.CgstRate.Should().Be(0m);
        result.CgstAmount.Should().Be(0m);
        result.SgstRate.Should().Be(0m);
        result.SgstAmount.Should().Be(0m);
        result.IgstRate.Should().Be(18m);
        result.IgstAmount.Should().Be(9000m);
        result.TotalTaxAmount.Should().Be(9000m);
    }

    [Fact]
    public void CalculateTax_ZeroTaxableOrZeroRate_ReturnsZeroTax()
    {
        var zeroTaxable = _calculator.CalculateTax(0m, 18m, "27", "27");
        zeroTaxable.TotalTaxAmount.Should().Be(0m);

        var zeroRate = _calculator.CalculateTax(1000m, 0m, "27", "27");
        zeroRate.TotalTaxAmount.Should().Be(0m);
    }

    [Fact]
    public void CalculateTax_NullOrEmptyStateCode_DefaultsToInterstate()
    {
        var result = _calculator.CalculateTax(1000m, 18m, null, "27");
        result.IsInterstate.Should().BeTrue();
        result.IgstAmount.Should().Be(180m);
    }
}
