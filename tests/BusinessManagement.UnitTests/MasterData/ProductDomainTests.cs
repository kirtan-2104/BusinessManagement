using BusinessManagement.Modules.MasterData.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.MasterData;

public class ProductDomainTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public void Product_Creation_ShouldSetPropertiesCorrectly()
    {
        // Arrange & Act
        var product = new Product(
            Guid.NewGuid(),
            _tenantId,
            "PP-RAF-01",
            "Polypropylene Raffia Grade",
            "KG",
            105.50m,
            112.00m,
            "INR",
            null,
            "39021000",
            18.00m,
            false);

        // Assert
        product.Code.Should().Be("PP-RAF-01");
        product.Name.Should().Be("Polypropylene Raffia Grade");
        product.BaseUnitCode.Should().Be("KG");
        product.PurchasePrice.Should().Be(105.50m);
        product.SellingPrice.Should().Be(112.00m);
        product.GstRatePercent.Should().Be(18.00m);
        product.HsnCode.Should().Be("39021000");
        product.IsActive.Should().BeTrue();
    }

    [Fact]
    public void DualUnit_Conversion_ShouldCalculateCorrectly()
    {
        // Arrange
        var product = new Product(
            Guid.NewGuid(),
            _tenantId,
            "HDPE-BLOW-01",
            "HDPE Blow Moulding",
            "KG",
            110m,
            118m);

        // 1 BAG = 25 KG
        product.SetSecondaryUnit("BAG", 25.0000m);

        // Act - Convert 1,000 KG to Bags
        var bagCount = product.ConvertToSecondaryUnit(1000m);

        // Convert 40 Bags to KG
        var baseKg = product.ConvertToBaseUnit(40m);

        // Assert
        bagCount.Should().Be(40.0000m);
        baseKg.Should().Be(1000.0000m);
    }

    [Fact]
    public void UpdatePrices_ShouldChangePricesAndCurrency()
    {
        // Arrange
        var product = new Product(
            Guid.NewGuid(),
            _tenantId,
            "LLDPE-FILM-01",
            "LLDPE Film Grade",
            "KG",
            100m,
            110m,
            "INR");

        // Act
        product.UpdatePrices(105m, 115m, "USD");

        // Assert
        product.PurchasePrice.Should().Be(105m);
        product.SellingPrice.Should().Be(115m);
        product.PurchaseCurrency.Should().Be("USD");
        product.SellingCurrency.Should().Be("USD");
    }

    [Fact]
    public void PolymerAttributes_CanBeStoredAsJson()
    {
        // Arrange
        var product = new Product(
            Guid.NewGuid(),
            _tenantId,
            "PP-INJ-01",
            "PP Injection Grade",
            "KG",
            102m,
            111m);

        var json = "{\"polymerType\":\"PP\",\"mfi\":12.5,\"density\":0.905,\"grade\":\"Injection\",\"color\":\"Natural\"}";

        // Act
        product.SetAttributes(json);

        // Assert
        product.AttributesJson.Should().Be(json);
    }

    [Fact]
    public void Deactivate_And_Activate_ShouldToggleStatus()
    {
        // Arrange
        var product = new Product(
            Guid.NewGuid(),
            _tenantId,
            "TEST-01",
            "Test Product",
            "KG",
            10m,
            12m);

        // Act & Assert
        product.Deactivate();
        product.IsActive.Should().BeFalse();

        product.Activate();
        product.IsActive.Should().BeTrue();
    }
}
