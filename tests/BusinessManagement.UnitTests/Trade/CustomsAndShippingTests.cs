using BusinessManagement.Modules.Trade.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Trade;

public class CustomsAndShippingTests
{
    [Fact]
    public void CustomsDeclaration_MultiTierDutyComputation_CalculatesAccurately()
    {
        var boe = new CustomsDeclaration
        {
            TenantId = Guid.NewGuid(),
            DeclarationNumber = "BOE-INNSA1-2026-00452",
            DeclarationType = CustomsDeclarationType.BillOfEntry,
            FilingDate = new DateTime(2026, 5, 10),
            PortOfClearance = "INNSA1 (Nhava Sheva Sea Port)",
            HSCode = "8471.30.10",
            GoodsDescription = "High Performance Multi-Tenant Industrial Gateways",
            Currency = "USD",
            AssessableValueForeignCurrency = 10000.00m,
            ExchangeRate = 83.5000m,
            BasicCustomsDutyRate = 10.00m, // 10%
            SocialWelfareSurchargeRate = 10.00m, // 10% of BCD
            IGSTRate = 18.00m, // 18% on (Assessable + BCD + SWS)
            AntiDumpingDutyAmount = 5000.00m,
            Status = CustomsClearanceStatus.PendingFiling
        };

        boe.CalculateDuty();

        // 1. Assessable value in local currency = 10,000 * 83.50 = 835,000.00
        Assert.Equal(835000.00m, boe.AssessableValueLocalCurrency);

        // 2. BCD = 10% of 835,000 = 83,500.00
        Assert.Equal(835000.00m * 0.10m, boe.BasicCustomsDutyAmount);
        Assert.Equal(83500.00m, boe.BasicCustomsDutyAmount);

        // 3. SWS = 10% of 83,500 = 8,350.00
        Assert.Equal(83500.00m * 0.10m, boe.SocialWelfareSurchargeAmount);
        Assert.Equal(8350.00m, boe.SocialWelfareSurchargeAmount);

        // 4. IGST base = 835,000 + 83,500 + 8,350 = 926,850.00
        // IGST = 18% of 926,850 = 166,833.00
        Assert.Equal(166833.00m, boe.IGSTAmount);

        // 5. Total duty = 83,500 + 8,350 + 166,833 + 5,000 = 263,683.00
        Assert.Equal(263683.00m, boe.TotalDutyPayable);

        // Duty payment
        var paidDate = new DateTime(2026, 5, 12);
        boe.PayDuty("CHALLAN-ICEGATE-883719", paidDate);
        Assert.Equal(CustomsClearanceStatus.DutyPaid, boe.Status);
        Assert.Equal("CHALLAN-ICEGATE-883719", boe.DutyPaymentReference);
        Assert.Equal(paidDate, boe.DutyPaidDate);

        // Customs release
        var clearedDate = new DateTime(2026, 5, 13);
        boe.GrantClearance("Inspection passed, goods verified against invoice", clearedDate);
        Assert.Equal(CustomsClearanceStatus.ClearedForHomeConsumption, boe.Status);
        Assert.Equal(clearedDate, boe.ClearedDate);
    }

    [Fact]
    public void CustomsDeclaration_ClearanceGuard_ThrowsIfNotPaid()
    {
        var boe = new CustomsDeclaration
        {
            TenantId = Guid.NewGuid(),
            DeclarationNumber = "BOE-TEST-001",
            DeclarationType = CustomsDeclarationType.BillOfEntry,
            Status = CustomsClearanceStatus.PendingFiling
        };

        var ex = Assert.Throws<InvalidOperationException>(() => 
            boe.GrantClearance("Attempting release", DateTime.UtcNow));
        Assert.Contains("Cannot grant clearance before duty is paid", ex.Message);
    }

    [Fact]
    public void ShippingConsignment_MilestonesAndContainerTracking_OperatesCorrectly()
    {
        var consignment = new ShippingConsignment
        {
            TenantId = Guid.NewGuid(),
            ConsignmentNumber = "SCON-2026-0091",
            Direction = TradeDirection.Import,
            BillOfLadingOrAWB = "MSKU-9988112233",
            CarrierName = "Maersk Line",
            VesselOrFlightNumber = "MAERSK MC-KINNEY MOLLER V.2604",
            PortOfLoading = "CNSHA (Shanghai)",
            PortOfDischarge = "INNSA (Nhava Sheva)",
            EstimatedDepartureDate = new DateTime(2026, 4, 15),
            EstimatedArrivalDate = new DateTime(2026, 5, 5),
            Incoterm = Incoterm.CIF,
            GrossWeightKg = 42000.00m,
            VolumeCbm = 68.50m,
            Status = ConsignmentStatus.Booked
        };

        var container = new ShippingContainer
        {
            TenantId = consignment.TenantId,
            ShippingConsignmentId = consignment.Id,
            ContainerNumber = "MSKU4829104",
            Type = ContainerType.FortyFootHighCube,
            SealNumber = "SEAL-SHA-9921",
            PayloadWeightKg = 22000.00m,
            TareWeightKg = 3900.00m,
            Status = ContainerStatus.GateIn,
            CurrentLocation = "Shanghai Port CFS"
        };
        consignment.Containers.Add(container);

        Assert.Equal(ConsignmentStatus.Booked, consignment.Status);
        Assert.Equal(ContainerStatus.GateIn, container.Status);

        // Vessel departure
        var depDate = new DateTime(2026, 4, 16);
        consignment.MarkDeparted(depDate);
        container.UpdateStatus(ContainerStatus.InTransit, "Vessel en route Indian Ocean");

        Assert.Equal(ConsignmentStatus.InTransit, consignment.Status);
        Assert.Equal(depDate, consignment.ActualDepartureDate);
        Assert.Equal(ContainerStatus.InTransit, container.Status);

        // Vessel arrival at port of discharge
        var arrDate = new DateTime(2026, 5, 6);
        consignment.MarkArrivedAtPort(arrDate);
        container.UpdateStatus(ContainerStatus.DischargedAtPort, "Nhava Sheva Container Terminal 4");

        Assert.Equal(ConsignmentStatus.ArrivedPort, consignment.Status);
        Assert.Equal(arrDate, consignment.ActualArrivalDate);
        Assert.Equal(ContainerStatus.DischargedAtPort, container.Status);

        // Customs clearance
        consignment.MarkCustomsCleared();
        Assert.Equal(ConsignmentStatus.CustomsCleared, consignment.Status);

        // Final delivery to warehouse
        consignment.MarkDelivered();
        container.UpdateStatus(ContainerStatus.GateOutDelivered, "Consignee Central Distribution Center");

        Assert.Equal(ConsignmentStatus.Delivered, consignment.Status);
        Assert.Equal(ContainerStatus.GateOutDelivered, container.Status);
    }
}
