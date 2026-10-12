using BusinessManagement.Modules.MasterData.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.MasterData;

public class PartyDomainTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public void Party_Creation_ShouldExtractPanFromGstin()
    {
        // Arrange
        // Standard 15-char GSTIN: 27 AABCU9603R 1 Z M
        var gstin = "27AABCU9603R1ZM";

        // Act
        var party = new Party(
            Guid.NewGuid(),
            _tenantId,
            "SUPP-001",
            "Reliance Petrochem Distributors",
            PartyType.Supplier,
            gstin,
            "Maharashtra",
            "27",
            500000m,
            30);

        // Assert
        party.Code.Should().Be("SUPP-001");
        party.GstNumber.Should().Be("27AABCU9603R1ZM");
        party.PanNumber.Should().Be("AABCU9603R");
        party.CreditLimit.Should().Be(500000m);
        party.CreditDays.Should().Be(30);
        party.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Party_UpdateTaxIdentification_ShouldUpdatePanAndState()
    {
        // Arrange
        var party = new Party(
            Guid.NewGuid(),
            _tenantId,
            "CUST-001",
            "Apex Plastic Moulds Ltd",
            PartyType.Customer);

        // Act - Update GSTIN from Gujarat (24)
        party.UpdateTaxIdentification("24AAACA1234B1Z5");

        // Assert
        party.GstNumber.Should().Be("24AAACA1234B1Z5");
        party.PanNumber.Should().Be("AAACA1234B");
        party.StateCode.Should().Be("24");
    }

    [Fact]
    public void Party_UpdateCreditTerms_ShouldUpdateLimitAndDays()
    {
        // Arrange
        var party = new Party(
            Guid.NewGuid(),
            _tenantId,
            "CUST-002",
            "Polymer Tech Industries",
            PartyType.Customer,
            creditLimit: 100000m,
            creditDays: 15);

        // Act
        party.UpdateCreditTerms(250000m, 45, "INR");

        // Assert
        party.CreditLimit.Should().Be(250000m);
        party.CreditDays.Should().Be(45);
        party.CreditLimitCurrency.Should().Be("INR");
    }
}
