using BusinessManagement.Modules.Trade.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Trade;

public class LetterOfCreditAndForexTests
{
    [Fact]
    public void LetterOfCredit_LifecycleAndUtilization_ShouldTrackBalancesCorrectly()
    {
        var lc = new LetterOfCredit
        {
            TenantId = Guid.NewGuid(),
            LCNumber = "LC-2026-US-001",
            Direction = TradeDirection.Import,
            IssueDate = new DateTime(2026, 4, 1),
            ExpiryDate = new DateTime(2026, 10, 1),
            IssuingBank = "JPMorgan Chase N.A.",
            AdvisingBank = "State Bank of India",
            ApplicantPartyId = Guid.NewGuid(),
            ApplicantName = "Enterprise Global Imports LLC",
            BeneficiaryPartyId = Guid.NewGuid(),
            BeneficiaryName = "Tokyo Precision Industrial Ltd",
            Currency = "USD",
            Amount = 500000.00m,
            UtilizedAmount = 0m,
            Status = LetterOfCreditStatus.Draft,
            TenorDays = 90,
            IsRevolving = false
        };

        Assert.Equal(500000.00m, lc.RemainingAmount);
        Assert.Equal(LetterOfCreditStatus.Draft, lc.Status);

        // Issue LC
        lc.Issue();
        Assert.Equal(LetterOfCreditStatus.Issued, lc.Status);

        // Drawing 1: 200,000 USD
        lc.Utilize(200000.00m);
        Assert.Equal(200000.00m, lc.UtilizedAmount);
        Assert.Equal(300000.00m, lc.RemainingAmount);
        Assert.Equal(LetterOfCreditStatus.Negotiated, lc.Status);

        // Drawing 2: 150,000 USD
        lc.Utilize(150000.00m);
        Assert.Equal(350000.00m, lc.UtilizedAmount);
        Assert.Equal(150000.00m, lc.RemainingAmount);

        // Drawing 3 exceeding remaining balance throws InvalidOperationException
        var ex = Assert.Throws<InvalidOperationException>(() => lc.Utilize(200000.00m));
        Assert.Contains("exceeds remaining LC balance", ex.Message);

        // Settle LC
        lc.Settle();
        Assert.Equal(LetterOfCreditStatus.Settled, lc.Status);

        // Cannot cancel settled LC
        Assert.Throws<InvalidOperationException>(() => lc.Cancel("Supplier dispute"));
    }

    [Fact]
    public void LetterOfCredit_InvalidDrawingAmount_ShouldThrowArgumentException()
    {
        var lc = new LetterOfCredit
        {
            TenantId = Guid.NewGuid(),
            Amount = 100000.00m,
            Status = LetterOfCreditStatus.Issued
        };

        Assert.Throws<ArgumentException>(() => lc.Utilize(0m));
        Assert.Throws<ArgumentException>(() => lc.Utilize(-500m));
    }

    [Fact]
    public void ForexContract_MarkToMarketAndSettlement_CalculatesGainLossAccurately()
    {
        var contract = new ForexContract
        {
            TenantId = Guid.NewGuid(),
            ContractReference = "FX-FWD-USDINR-0926",
            Type = HedgingType.Forward,
            BaseCurrency = "USD",
            QuoteCurrency = "INR",
            NotionalAmount = 100000.00m, // 100,000 USD
            ContractExchangeRate = 83.5000m, // Forward contracted rate: 83.50 INR per USD
            ValueDate = new DateTime(2026, 9, 30),
            CurrentMarketSpotRate = 83.5000m,
            UnrealizedGainLoss = 0m,
            RealizedGainLoss = 0m,
            IsSettled = false
        };

        // Revaluation 1: USD strengthens to 84.20 INR (+0.70 gain per USD)
        // Unrealized Gain = (84.20 - 83.50) * 100,000 = +70,000 INR
        contract.RevalueMarkToMarket(84.2000m);
        Assert.Equal(84.2000m, contract.CurrentMarketSpotRate);
        Assert.Equal(70000.00m, contract.UnrealizedGainLoss);

        // Revaluation 2: USD weakens to 83.10 INR (-0.40 loss per USD)
        // Unrealized Loss = (83.10 - 83.50) * 100,000 = -40,000 INR
        contract.RevalueMarkToMarket(83.1000m);
        Assert.Equal(83.1000m, contract.CurrentMarketSpotRate);
        Assert.Equal(-40000.00m, contract.UnrealizedGainLoss);

        // Final Settlement at maturity: Market spot rate is 84.00 INR
        // Realized Gain = (84.00 - 83.50) * 100,000 = +50,000 INR
        var settlementDate = new DateTime(2026, 9, 30);
        contract.Settle(84.0000m, settlementDate);

        Assert.True(contract.IsSettled);
        Assert.Equal(settlementDate, contract.SettledDate);
        Assert.Equal(50000.00m, contract.RealizedGainLoss);
        Assert.Equal(0m, contract.UnrealizedGainLoss);
        Assert.Equal(84.0000m, contract.CurrentMarketSpotRate);

        // Settled contract cannot be revalued or settled again
        Assert.Throws<InvalidOperationException>(() => contract.RevalueMarkToMarket(85.0000m));
        Assert.Throws<InvalidOperationException>(() => contract.Settle(85.0000m, DateTime.UtcNow));
    }
}
