using BusinessManagement.Finance.Tax.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Tax;

public class TaxRateUnitTests
{
    [Fact]
    public void IsEffectiveAt_ReturnsTrue_WhenDateIsWithinRange()
    {
        // Arrange
        var effectiveFrom = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var effectiveTo = new DateTime(2025, 12, 31, 23, 59, 59, DateTimeKind.Utc);

        var rate = new TaxRate(
            tenantId: Guid.NewGuid(),
            code: "GST_18",
            name: "GST 18%",
            regime: TaxRegime.GST_India,
            ratePercent: 18m,
            cgstRate: 9m,
            sgstRate: 9m,
            igstRate: 18m,
            effectiveFrom: effectiveFrom,
            effectiveTo: effectiveTo
        );

        // Act & Assert
        rate.IsEffectiveAt(new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc)).Should().BeTrue();
        rate.IsEffectiveAt(effectiveFrom).Should().BeTrue();
        rate.IsEffectiveAt(effectiveTo).Should().BeTrue();
    }

    [Fact]
    public void IsEffectiveAt_ReturnsFalse_WhenDateIsOutsideRange()
    {
        // Arrange
        var effectiveFrom = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var effectiveTo = new DateTime(2025, 12, 31, 23, 59, 59, DateTimeKind.Utc);

        var rate = new TaxRate(
            tenantId: Guid.NewGuid(),
            code: "GST_18",
            name: "GST 18%",
            regime: TaxRegime.GST_India,
            ratePercent: 18m,
            cgstRate: 9m,
            sgstRate: 9m,
            igstRate: 18m,
            effectiveFrom: effectiveFrom,
            effectiveTo: effectiveTo
        );

        // Act & Assert: Before start or after end
        rate.IsEffectiveAt(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc)).Should().BeFalse();
        rate.IsEffectiveAt(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).Should().BeFalse();
    }

    [Fact]
    public void IsEffectiveAt_OpenEndedRate_RemainsValidForeverIntoFuture()
    {
        // Arrange
        var effectiveFrom = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var rate = new TaxRate(
            tenantId: Guid.NewGuid(),
            code: "GST_18",
            name: "GST 18%",
            regime: TaxRegime.GST_India,
            ratePercent: 18m,
            cgstRate: 9m,
            sgstRate: 9m,
            igstRate: 18m,
            effectiveFrom: effectiveFrom,
            effectiveTo: null // Open-ended
        );

        // Act & Assert
        rate.IsEffectiveAt(new DateTime(2035, 1, 1, 0, 0, 0, DateTimeKind.Utc)).Should().BeTrue();
    }
}
