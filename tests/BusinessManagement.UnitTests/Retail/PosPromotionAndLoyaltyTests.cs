using BusinessManagement.Modules.Retail.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Retail;

public class PosPromotionAndLoyaltyTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public void PosPromotion_PercentageDiscount_CalculatesAccurately()
    {
        var promo = new PosPromotion(
            Guid.NewGuid(),
            _tenantId,
            "SUMMER10",
            "10% Summer Sale",
            PromotionType.PercentageDiscount,
            discountValue: 10m,
            minimumSpend: 500m,
            startDate: DateTime.UtcNow.AddDays(-1),
            endDate: DateTime.UtcNow.AddDays(7));

        var discount = promo.CalculateDiscount(cartSubtotal: 1000m);
        discount.Should().Be(100m);
    }

    [Fact]
    public void PosPromotion_MinimumSpendNotMet_GivesZeroDiscount()
    {
        var promo = new PosPromotion(
            Guid.NewGuid(),
            _tenantId,
            "BIGSPEND50",
            "Flat 50 Off on 500+",
            PromotionType.FlatDiscount,
            discountValue: 50m,
            minimumSpend: 500m,
            startDate: DateTime.UtcNow.AddDays(-1),
            endDate: DateTime.UtcNow.AddDays(7));

        var discount = promo.CalculateDiscount(cartSubtotal: 350m);
        discount.Should().Be(0m);
    }

    [Fact]
    public void CustomerLoyalty_EarnPoints_CalculatesCorrectReward()
    {
        var customerId = Guid.NewGuid();
        var loyalty = new CustomerLoyalty(
            Guid.NewGuid(),
            _tenantId,
            customerId,
            "John Doe",
            "9876543210",
            initialPoints: 20m);

        // Spending 450 earns 4 points (1 pt per 100)
        var earned = loyalty.EarnPoints(eligibleAmount: 450m);

        earned.Should().Be(4m);
        loyalty.PointsBalance.Should().Be(24m);
        loyalty.LifetimePointsEarned.Should().Be(24m);
    }

    [Fact]
    public void CustomerLoyalty_RedeemPoints_SucceedsWhenBalanceSufficient()
    {
        var customerId = Guid.NewGuid();
        var loyalty = new CustomerLoyalty(
            Guid.NewGuid(),
            _tenantId,
            customerId,
            "John Doe",
            "9876543210",
            initialPoints: 100m);

        loyalty.RedeemPoints(30m);

        loyalty.PointsBalance.Should().Be(70m);
        loyalty.LifetimePointsRedeemed.Should().Be(30m);
    }

    [Fact]
    public void CustomerLoyalty_RedeemPoints_ThrowsWhenInsufficient()
    {
        var customerId = Guid.NewGuid();
        var loyalty = new CustomerLoyalty(
            Guid.NewGuid(),
            _tenantId,
            customerId,
            "John Doe",
            "9876543210",
            initialPoints: 50m);

        var act = () => loyalty.RedeemPoints(75m);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient loyalty points*");
    }
}
