using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Trade.DTOs;
using BusinessManagement.Modules.Trade.Entities;
using BusinessManagement.Modules.Trade.Persistence;
using BusinessManagement.Modules.Trade.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Trade;

public class TradeLifecycleIntegrationTests
{
    private static (
        TradeDbContext dbContext,
        LetterOfCreditService lcService,
        CustomsClearanceService customsService,
        ShippingAndContainerService shippingService,
        ForexHedgingService forexService,
        Guid tenantId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<TradeDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var dbContext = new TradeDbContext(options, tenantContext, userContext);

        var lcService = new LetterOfCreditService(dbContext);
        var customsService = new CustomsClearanceService(dbContext);
        var shippingService = new ShippingAndContainerService(dbContext);
        var forexService = new ForexHedgingService(dbContext);

        return (dbContext, lcService, customsService, shippingService, forexService, tenantId);
    }

    [Fact]
    public async Task FullTradeLifecycle_ImportLC_ForexHedge_ShippingConsignment_CustomsDuty_Clearance_AndMultiTenantIsolation()
    {
        var dbName = $"TradeTestDb_{Guid.NewGuid()}";
        var (dbContext, lcService, customsService, shippingService, forexService, tenantId) =
            CreateTestEnvironment(dbName);

        // 1. Create Letter of Credit
        var applicantId = Guid.NewGuid();
        var beneficiaryId = Guid.NewGuid();
        var lc = await lcService.CreateAsync(new CreateLetterOfCreditRequest(
            LCNumber: "LC-2026-IND-0089",
            Direction: TradeDirection.Import,
            IssueDate: new DateTime(2026, 4, 1),
            ExpiryDate: new DateTime(2026, 10, 1),
            IssuingBank: "Citibank N.A. Mumbai",
            AdvisingBank: "Bank of China Shanghai",
            ApplicantPartyId: applicantId,
            ApplicantName: "Bharat Industrial Systems Ltd",
            BeneficiaryPartyId: beneficiaryId,
            BeneficiaryName: "Shanghai Automation Corp",
            Currency: "USD",
            Amount: 250000.00m,
            TenorDays: 90,
            IsRevolving: false,
            TermsAndConditions: "Full set clean on-board marine bills of lading required"
        ));

        lc.Should().NotBeNull();
        lc.Amount.Should().Be(250000.00m);
        lc.RemainingAmount.Should().Be(250000.00m);
        lc.Status.Should().Be(LetterOfCreditStatus.Draft);

        // 2. Issue Letter of Credit
        var issuedLc = await lcService.IssueAsync(lc.Id);
        issuedLc.Status.Should().Be(LetterOfCreditStatus.Issued);

        // 3. Book Forex Forward Hedge
        var fwd = await forexService.CreateAsync(new CreateForexContractRequest(
            ContractReference: "FX-FWD-USDINR-2604",
            Type: HedgingType.Forward,
            BaseCurrency: "USD",
            QuoteCurrency: "INR",
            NotionalAmount: 250000.00m,
            ContractExchangeRate: 83.5000m,
            ValueDate: new DateTime(2026, 9, 30),
            LetterOfCreditId: lc.Id
        ));

        fwd.Should().NotBeNull();
        fwd.ContractExchangeRate.Should().Be(83.5000m);
        fwd.IsSettled.Should().BeFalse();

        // 4. Mark to Market Revaluation (USD reaches 84.10)
        var revaluedFwd = await forexService.RevalueAsync(fwd.Id, new RevalueForexContractRequest(84.1000m));
        // Gain = (84.10 - 83.50) * 250,000 = 0.60 * 250,000 = 150,000 INR
        revaluedFwd.UnrealizedGainLoss.Should().Be(150000.00m);

        // 5. Create Ocean Shipping Consignment
        var consignment = await shippingService.CreateConsignmentAsync(new CreateShippingConsignmentRequest(
            ConsignmentNumber: "SCON-2026-SHAIN-04",
            Direction: TradeDirection.Import,
            BillOfLadingOrAWB: "MSKU-SHA-NSA-99120",
            CarrierName: "Maersk Line",
            VesselOrFlightNumber: "MAERSK MC-KINNEY MOLLER V.2604",
            PortOfLoading: "CNSHA (Shanghai)",
            PortOfDischarge: "INNSA (Nhava Sheva)",
            EstimatedDepartureDate: new DateTime(2026, 4, 15),
            EstimatedArrivalDate: new DateTime(2026, 5, 5),
            Incoterm: Incoterm.CIF,
            GrossWeightKg: 42000.00m,
            VolumeCbm: 68.50m,
            LetterOfCreditId: lc.Id,
            CustomsDeclarationId: null
        ));

        consignment.Should().NotBeNull();
        consignment.Status.Should().Be(ConsignmentStatus.Booked);

        // 6. Add 40ft High Cube Container
        var container = await shippingService.AddContainerAsync(consignment.Id, new AddContainerRequest(
            ContainerNumber: "MSKU4829104",
            Type: ContainerType.FortyFootHighCube,
            SealNumber: "SEAL-SHA-9921",
            PayloadWeightKg: 22000.00m,
            TareWeightKg: 3900.00m,
            InitialLocation: "Shanghai CFS Terminal"
        ));

        container.Should().NotBeNull();
        container.Status.Should().Be(ContainerStatus.GateIn);

        // 7. Consignment Departure
        var departed = await shippingService.MarkDepartedAsync(consignment.Id, new UpdateConsignmentDepartureRequest(new DateTime(2026, 4, 16)));
        departed.Status.Should().Be(ConsignmentStatus.InTransit);
        departed.Containers.First().Status.Should().Be(ContainerStatus.InTransit);

        // 8. Consignment Port Arrival
        var arrived = await shippingService.MarkArrivedAsync(consignment.Id, new UpdateConsignmentArrivalRequest(new DateTime(2026, 5, 6)));
        arrived.Status.Should().Be(ConsignmentStatus.ArrivedPort);
        arrived.Containers.First().Status.Should().Be(ContainerStatus.DischargedAtPort);

        // 9. File Bill of Entry Customs Declaration
        var boe = await customsService.CreateAsync(new CreateCustomsDeclarationRequest(
            DeclarationNumber: "BOE-INNSA1-2026-00452",
            DeclarationType: CustomsDeclarationType.BillOfEntry,
            FilingDate: new DateTime(2026, 5, 7),
            PortOfClearance: "INNSA1 (Nhava Sheva Sea Port)",
            HSCode: "8471.30.10",
            GoodsDescription: "Industrial Automation Controllers and Servers",
            Currency: "USD",
            AssessableValueForeignCurrency: 250000.00m,
            ExchangeRate: 83.5000m,
            BasicCustomsDutyRate: 7.50m, // 7.5%
            SocialWelfareSurchargeRate: 10.00m, // 10% of BCD
            IGSTRate: 18.00m, // 18% on (Assessable + BCD + SWS)
            AntiDumpingDutyAmount: 0m,
            ConsignmentId: consignment.Id
        ));

        // Assessable local = 250,000 * 83.50 = 20,875,000.00
        boe.AssessableValueLocalCurrency.Should().Be(20875000.00m);
        // BCD = 7.5% of 20,875,000 = 1,565,625.00
        boe.BasicCustomsDutyAmount.Should().Be(1565625.00m);
        // SWS = 10% of 1,565,625 = 156,562.50
        boe.SocialWelfareSurchargeAmount.Should().Be(156562.50m);
        // IGST base = 20,875,000 + 1,565,625 + 156,562.50 = 22,597,187.50
        // IGST = 18% of 22,597,187.50 = 4,067,493.75
        boe.IGSTAmount.Should().Be(4067493.75m);
        // Total duty = 1,565,625 + 156,562.50 + 4,067,493.75 = 5,789,681.25
        boe.TotalDutyPayable.Should().Be(5789681.25m);

        // 10. Pay Duty
        var paidBoe = await customsService.PayDutyAsync(boe.Id, new PayDutyRequest(
            PaymentReference: "CHALLAN-ICEGATE-883719",
            PaidDate: new DateTime(2026, 5, 8)
        ));
        paidBoe.Status.Should().Be(CustomsClearanceStatus.DutyPaid);

        // 11. Grant Customs Clearance
        var clearedBoe = await customsService.GrantClearanceAsync(boe.Id, new GrantCustomsClearanceRequest(
            InspectorRemarks: "Physical verification matches declaration. Duty confirmed.",
            ClearedDate: new DateTime(2026, 5, 9)
        ));
        clearedBoe.Status.Should().Be(CustomsClearanceStatus.ClearedForHomeConsumption);

        // Consignment should be updated to CustomsCleared
        var clearedConsignment = await shippingService.GetConsignmentByIdAsync(consignment.Id);
        clearedConsignment!.Status.Should().Be(ConsignmentStatus.CustomsCleared);

        // 12. Final Warehouse Delivery
        var deliveredConsignment = await shippingService.MarkDeliveredAsync(consignment.Id);
        deliveredConsignment.Status.Should().Be(ConsignmentStatus.Delivered);
        deliveredConsignment.Containers.First().Status.Should().Be(ContainerStatus.GateOutDelivered);

        // 13. Settle LC
        var utilizedLc = await lcService.UtilizeAsync(lc.Id, new UtilizeLetterOfCreditRequest(250000.00m));
        utilizedLc.UtilizedAmount.Should().Be(250000.00m);
        utilizedLc.RemainingAmount.Should().Be(0m);

        var settledLc = await lcService.SettleAsync(lc.Id);
        settledLc.Status.Should().Be(LetterOfCreditStatus.Settled);

        // 14. Settle Forex Forward Contract
        var settledFwd = await forexService.SettleAsync(fwd.Id, new SettleForexContractRequest(
            FinalSettlementRate: 84.1000m,
            SettledDate: new DateTime(2026, 9, 30)
        ));
        settledFwd.IsSettled.Should().BeTrue();
        settledFwd.RealizedGainLoss.Should().Be(150000.00m);
        settledFwd.UnrealizedGainLoss.Should().Be(0m);

        // 15. Verify Multi-Tenant Isolation
        var otherTenantId = Guid.NewGuid();
        var otherTenantContext = new TestTenantContext { TenantId = otherTenantId };
        var otherUserContext = new TestCurrentUserContext();
        var otherDbContext = new TradeDbContext(
            new DbContextOptionsBuilder<TradeDbContext>().UseInMemoryDatabase(dbName).Options,
            otherTenantContext,
            otherUserContext);

        var otherLcService = new LetterOfCreditService(otherDbContext);
        var otherLcs = await otherLcService.GetAllAsync();
        otherLcs.Should().BeEmpty("Tenant isolation must ensure LCs are not visible across tenants.");

        var otherCustomsService = new CustomsClearanceService(otherDbContext);
        var otherDeclarations = await otherCustomsService.GetAllAsync();
        otherDeclarations.Should().BeEmpty("Tenant isolation must ensure customs declarations are isolated.");

        var otherShippingService = new ShippingAndContainerService(otherDbContext);
        var otherConsignments = await otherShippingService.GetAllConsignmentsAsync();
        otherConsignments.Should().BeEmpty("Tenant isolation must ensure consignments are isolated.");

        var otherForexService = new ForexHedgingService(otherDbContext);
        var otherForex = await otherForexService.GetAllAsync();
        otherForex.Should().BeEmpty("Tenant isolation must ensure forex contracts are isolated.");
    }
}
