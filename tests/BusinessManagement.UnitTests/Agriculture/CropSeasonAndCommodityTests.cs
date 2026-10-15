using BusinessManagement.Modules.Agriculture.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Agriculture;

public class CropSeasonAndCommodityTests
{
    [Fact]
    public void CropSeason_CreationAndActivation_ShouldWorkCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var season = new CropSeason(
            Guid.NewGuid(),
            tenantId,
            "Kharif 2026",
            SeasonType.Kharif,
            2026,
            new DateTime(2026, 6, 1),
            new DateTime(2026, 11, 30),
            "Monsoon harvest season for rice, cotton, and maize"
        );

        Assert.Equal("Kharif 2026", season.SeasonName);
        Assert.Equal(SeasonType.Kharif, season.SeasonType);
        Assert.Equal(2026, season.Year);
        Assert.True(season.IsActive);

        season.Close();
        Assert.False(season.IsActive);

        season.Activate();
        Assert.True(season.IsActive);
    }

    [Fact]
    public void Commodity_QualityStandardsAndTolerances_ShouldBePreserved()
    {
        var tenantId = Guid.NewGuid();
        var wheat = new Commodity(
            Guid.NewGuid(),
            tenantId,
            "CMD-WHT-01",
            "Sharbati Golden Wheat",
            CommodityCategory.Grains,
            standardUnit: "MT",
            moistureTolerancePercentage: 12.0m,
            foreignMatterTolerancePercentage: 1.5m,
            isPerishable: false,
            description: "Premium milling wheat"
        );

        Assert.Equal("CMD-WHT-01", wheat.CommodityCode);
        Assert.Equal("Sharbati Golden Wheat", wheat.Name);
        Assert.Equal(CommodityCategory.Grains, wheat.Category);
        Assert.Equal("MT", wheat.StandardUnit);
        Assert.Equal(12.0m, wheat.MoistureTolerancePercentage);
        Assert.Equal(1.5m, wheat.ForeignMatterTolerancePercentage);
        Assert.False(wheat.IsPerishable);
    }

    [Fact]
    public void WeighbridgeTicket_WeightCalculations_ShouldBeExact()
    {
        var tenantId = Guid.NewGuid();
        var ticket = new WeighbridgeTicket(
            Guid.NewGuid(),
            tenantId,
            "WB-2026-001",
            "MH-12-AQ-8899",
            "Sanjay Patil",
            grossWeightKg: 28500m,
            tareWeightKg: 8500m,
            weighmasterName: "Rajesh Sharma",
            ticketTime: DateTime.UtcNow,
            remarks: "First gross weighment for wheat harvest intake"
        );

        Assert.Equal(28500m, ticket.GrossWeightKg);
        Assert.Equal(8500m, ticket.TareWeightKg);
        Assert.Equal(20000m, ticket.NetWeightKg); // 28500 - 8500 = 20,000 kg (20 MT)

        // Update tare weight after unloading
        ticket.UpdateTareWeight(8450m);
        Assert.Equal(8450m, ticket.TareWeightKg);
        Assert.Equal(20050m, ticket.NetWeightKg); // 28500 - 8450 = 20,050 kg

        // Tare exceeding gross should throw
        Assert.Throws<InvalidOperationException>(() => ticket.UpdateTareWeight(30000m));
    }
}
