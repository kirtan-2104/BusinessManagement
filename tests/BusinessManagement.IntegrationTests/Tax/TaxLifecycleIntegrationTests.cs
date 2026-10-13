using BusinessManagement.Finance.Tax;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.Finance.Tax.Services;
using BusinessManagement.IntegrationTests.Database;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Tax;

public class TaxLifecycleIntegrationTests
{
    private static (
        TaxDbContext db,
        TaxRateService rateService,
        HsnSacService hsnService,
        TenantTaxConfigurationService configService,
        TaxEngine taxEngine,
        TestTenantContext tenantContext
    ) CreateTestContext(string dbName)
    {
        var tenantContext = new TestTenantContext { TenantId = Guid.NewGuid() };
        var userContext = new TestCurrentUserContext();
        var options = new DbContextOptionsBuilder<TaxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var db = new TaxDbContext(options, tenantContext, userContext);
        var taxCalc = new GstTaxCalculator();
        var rateService = new TaxRateService(db, tenantContext, userContext);
        var hsnService = new HsnSacService(db, tenantContext, userContext);
        var configService = new TenantTaxConfigurationService(db, tenantContext, userContext, taxCalc);
        var taxEngine = new TaxEngine(taxCalc, configService, hsnService);

        return (db, rateService, hsnService, configService, taxEngine, tenantContext);
    }

    [Fact]
    public async Task SeedStandardRates_AndPlasticsHsnCatalog_PopulatesBaselineTaxData()
    {
        // Arrange
        var (_, rateService, hsnService, _, _, _) = CreateTestContext(nameof(SeedStandardRates_AndPlasticsHsnCatalog_PopulatesBaselineTaxData));

        // Act
        int ratesAdded = await rateService.SeedStandardRatesAsync();
        int hsnAdded = await hsnService.SeedPlasticsHsnCatalogAsync();

        // Assert
        ratesAdded.Should().BeGreaterThanOrEqualTo(7);
        hsnAdded.Should().BeGreaterThanOrEqualTo(11);

        var rates = await rateService.GetRatesAsync();
        rates.Should().Contain(r => r.Code == "GST_18" && r.RatePercent == 18.00m && r.CgstRate == 9.00m && r.SgstRate == 9.00m);
        rates.Should().Contain(r => r.Code == "GST_0" && r.RatePercent == 0.00m);
        rates.Should().Contain(r => r.Code == "VAT_20" && r.VatRate == 20.00m);

        var hsnCodes = await hsnService.GetCodesAsync();
        hsnCodes.Should().Contain(h => h.Code == "3901" && h.Chapter == "39" && h.DefaultRatePercent == 18.00m);
        hsnCodes.Should().Contain(h => h.Code == "9965" && h.IsReverseChargeDefault);
    }

    [Fact]
    public async Task TenantTaxConfiguration_AutoInitializes_AndSupportsUpdateWithGstin()
    {
        // Arrange
        var (_, _, _, configService, _, _) = CreateTestContext(nameof(TenantTaxConfiguration_AutoInitializes_AndSupportsUpdateWithGstin));

        // Act 1: Initial retrieval auto-initializes defaults
        var initial = await configService.GetConfigurationAsync();
        initial.Should().NotBeNull();
        initial.TaxRegime.Should().Be(TaxRegime.GST_India);

        // Act 2: Update with custom details
        var updateReq = new UpdateTaxConfigurationRequest(
            TaxRegime: TaxRegime.GST_India,
            TaxRegistrationNumber: "24AAACA1111A1Z1", // Gujarat GSTIN
            RegisteredCountryCode: "IN",
            RegisteredStateCode: "24",
            LegalName: "Gujarat Polymer Processors Pvt Ltd",
            TradeName: "GPP Plastics",
            PanNumber: "AAACA1111A",
            IsCompositionScheme: false,
            IsTaxInclusivePricing: false,
            EnableRcm: true,
            AcknowledgeCaVerification: true
        );

        var updated = await configService.UpdateConfigurationAsync(updateReq);

        // Assert
        updated.TaxRegistrationNumber.Should().Be("24AAACA1111A1Z1");
        updated.RegisteredStateCode.Should().Be("24");
        updated.PanNumber.Should().Be("AAACA1111A");
        updated.LegalName.Should().Be("Gujarat Polymer Processors Pvt Ltd");
        updated.CaVerificationAcknowledged.Should().BeTrue();
    }

    [Fact]
    public async Task TaxEngine_CalculateDocumentSummary_AggregatesMultiLineHsnBreakdown()
    {
        // Arrange
        var (_, rateService, hsnService, configService, taxEngine, _) = CreateTestContext(nameof(TaxEngine_CalculateDocumentSummary_AggregatesMultiLineHsnBreakdown));
        await rateService.SeedStandardRatesAsync();
        await hsnService.SeedPlasticsHsnCatalogAsync();

        // Configure tenant in Maharashtra ("27")
        await configService.UpdateConfigurationAsync(new UpdateTaxConfigurationRequest(
            TaxRegime: TaxRegime.GST_India,
            TaxRegistrationNumber: "27AAPFU0939F1ZV",
            RegisteredCountryCode: "IN",
            RegisteredStateCode: "27",
            LegalName: "Enterprise Polymers",
            TradeName: "EP Plastics",
            PanNumber: "AAPFU0939F",
            IsCompositionScheme: false,
            IsTaxInclusivePricing: false,
            EnableRcm: true,
            AcknowledgeCaVerification: true
        ));

        var lines = new List<TaxLineCalculationCommand>
        {
            // Line 1: HSN 3901 - 100 units @ 1000 = 100,000 (18% -> CGST 9000, SGST 9000)
            new(ProductId: Guid.NewGuid(), HsnCode: "3901", Quantity: 100m, UnitPrice: 1000m, DiscountPercent: 0m),
            // Line 2: HSN 3902 - 50 units @ 2000 = 100,000 (18% -> CGST 9000, SGST 9000)
            new(ProductId: Guid.NewGuid(), HsnCode: "3902", Quantity: 50m, UnitPrice: 2000m, DiscountPercent: 0m),
            // Line 3: SAC 9965 (GTA Transport) - 1 unit @ 5000 = 5,000 (5% RCM -> CGST 125, SGST 125)
            new(ProductId: Guid.NewGuid(), HsnCode: "9965", Quantity: 1m, UnitPrice: 5000m, DiscountPercent: 0m, IsReverseCharge: true)
        };

        // Act: Intrastate supply within Maharashtra ("27" to "27")
        var summary = await taxEngine.CalculateDocumentTaxSummaryAsync(
            lines: lines,
            originStateCode: "27",
            destinationStateCode: "27",
            transactionDate: DateTime.UtcNow
        );

        // Assert
        summary.SubTotalTaxable.Should().Be(205000.00m);
        summary.TotalCgst.Should().Be(18125.00m);
        summary.TotalSgst.Should().Be(18125.00m);
        summary.TotalIgst.Should().Be(0.00m);
        summary.TotalTax.Should().Be(36250.00m);
        summary.GrandTotal.Should().Be(241250.00m);
        summary.IsInterstate.Should().BeFalse();
        summary.HasRcm.Should().BeTrue();

        summary.HsnBreakdown.Should().HaveCount(3);
        summary.HsnBreakdown.Should().Contain(h => h.HsnCode == "3901" && h.TaxableAmount == 100000m && h.TotalTaxAmount == 18000m);
        summary.HsnBreakdown.Should().Contain(h => h.HsnCode == "3902" && h.TaxableAmount == 100000m && h.TotalTaxAmount == 18000m);
        summary.HsnBreakdown.Should().Contain(h => h.HsnCode == "9965" && h.TaxableAmount == 5000m && h.TotalTaxAmount == 250m);
    }

    [Fact]
    public async Task TaxEngine_InterstateTransaction_AppliesFullIgstAcrossAllLines()
    {
        // Arrange
        var (_, rateService, hsnService, _, taxEngine, _) = CreateTestContext(nameof(TaxEngine_InterstateTransaction_AppliesFullIgstAcrossAllLines));
        await rateService.SeedStandardRatesAsync();
        await hsnService.SeedPlasticsHsnCatalogAsync();

        var lines = new List<TaxLineCalculationCommand>
        {
            // Interstate sale: 3901 to Gujarat ("24") from Maharashtra ("27")
            new(ProductId: Guid.NewGuid(), HsnCode: "3901", Quantity: 10m, UnitPrice: 1000m, DiscountPercent: 10m) // 10 * 1000 * 0.9 = 9000
        };

        // Act
        var summary = await taxEngine.CalculateDocumentTaxSummaryAsync(
            lines: lines,
            originStateCode: "27",
            destinationStateCode: "24",
            transactionDate: DateTime.UtcNow
        );

        // Assert
        summary.SubTotalTaxable.Should().Be(9000.00m);
        summary.IsInterstate.Should().BeTrue();
        summary.TotalCgst.Should().Be(0.00m);
        summary.TotalSgst.Should().Be(0.00m);
        summary.TotalIgst.Should().Be(1620.00m); // 9000 * 18% = 1620
        summary.TotalTax.Should().Be(1620.00m);
        summary.GrandTotal.Should().Be(10620.00m);
    }

    [Fact]
    public async Task TaxRateService_GetEffectiveRate_ResolvesActiveRateCorrectly()
    {
        // Arrange
        var (_, rateService, _, _, _, _) = CreateTestContext(nameof(TaxRateService_GetEffectiveRate_ResolvesActiveRateCorrectly));
        await rateService.SeedStandardRatesAsync();

        // Act
        var rate = await rateService.GetEffectiveRateAsync("GST_18", DateTime.UtcNow);

        // Assert
        rate.Should().NotBeNull();
        rate!.Code.Should().Be("GST_18");
        rate.RatePercent.Should().Be(18.00m);
    }
}
