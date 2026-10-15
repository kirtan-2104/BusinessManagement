using BusinessManagement.Modules.RealEstate.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.RealEstate;

public class RentRollAndMaintenanceTests
{
    [Fact]
    public void LeaseAgreement_GenerateSchedule_ShouldCreateCorrectMonthlyPeriods()
    {
        var tenantId = Guid.NewGuid();
        var lease = new LeaseAgreement(
            Guid.NewGuid(),
            tenantId,
            "LSE-2026-002",
            Guid.NewGuid(),
            "Sunrise Plaza",
            Guid.NewGuid(),
            "B-202",
            Guid.NewGuid(),
            "Modern Dynamics",
            startDate: new DateTime(2026, 1, 1),
            endDate: new DateTime(2026, 7, 1), // 6 months
            monthlyRentAmount: 3200m,
            securityDepositAmount: 3200m,
            depositReceived: true,
            billingCycleDay: 5
        );

        var items = lease.GenerateSchedule(6);

        Assert.Equal(6, items.Count);
        Assert.Equal(6, lease.ScheduleItems.Count);

        var first = items[0];
        Assert.Equal(new DateTime(2026, 1, 1), first.PeriodStartDate);
        Assert.Equal(new DateTime(2026, 1, 31), first.PeriodEndDate);
        Assert.Equal(new DateTime(2026, 1, 5), first.DueDate);
        Assert.Equal(3200m, first.RentAmount);
        Assert.Equal(3200m, first.TotalAmount);
        Assert.False(first.IsInvoiced);

        var sixth = items[5];
        Assert.Equal(new DateTime(2026, 6, 1), sixth.PeriodStartDate);
        Assert.Equal(new DateTime(2026, 6, 30), sixth.PeriodEndDate);
        Assert.Equal(new DateTime(2026, 6, 5), sixth.DueDate);
    }

    [Fact]
    public void RentScheduleItem_ChargesAndInvoicing_ShouldTrackStateAccurately()
    {
        var tenantId = Guid.NewGuid();
        var leaseId = Guid.NewGuid();
        var item = new RentScheduleItem(
            Guid.NewGuid(),
            tenantId,
            leaseId,
            dueDate: new DateTime(2026, 2, 1),
            periodStartDate: new DateTime(2026, 2, 1),
            periodEndDate: new DateTime(2026, 2, 28),
            rentAmount: 4000m
        );

        Assert.Equal(4000m, item.TotalAmount);
        Assert.False(item.IsInvoiced);

        // Add utilities and maintenance
        item.UpdateAdditionalCharges(utilityAmount: 250m, maintenanceAmount: 150m);
        Assert.Equal(4000m, item.RentAmount);
        Assert.Equal(250m, item.UtilityAmount);
        Assert.Equal(150m, item.MaintenanceAmount);
        Assert.Equal(4400m, item.TotalAmount);

        // Invoicing
        var invoiceId = Guid.NewGuid();
        item.MarkInvoiced(invoiceId);
        Assert.True(item.IsInvoiced);
        Assert.Equal(invoiceId, item.SalesInvoiceId);

        // Record payment
        item.RecordPayment(4400m);
        Assert.Equal(4400m, item.PaidAmount);
    }

    [Fact]
    public void MaintenanceRequest_Lifecycle_ShouldTrackStatusAndCosts()
    {
        var tenantId = Guid.NewGuid();
        var request = new MaintenanceRequest(
            Guid.NewGuid(),
            tenantId,
            "TICK-2026-0001",
            Guid.NewGuid(),
            "Metropolis Tower",
            Guid.NewGuid(),
            "Suite 101",
            "HVAC Leakage",
            "Water dripping from ceiling unit in conference room",
            MaintenancePriority.High,
            tenantPartyId: Guid.NewGuid(),
            tenantName: "Global Trade LLC",
            estimatedCost: 350m,
            isBilledToTenant: false
        );

        Assert.Equal(MaintenanceStatus.Reported, request.Status);
        Assert.Equal(350m, request.EstimatedCost);
        Assert.Equal(0m, request.ActualCost);

        request.StartWork();
        Assert.Equal(MaintenanceStatus.InProgress, request.Status);

        request.Complete(actualCost: 385.50m, resolutionNotes: "Replaced drainage pipe valve and resealed fitting");
        Assert.Equal(MaintenanceStatus.Completed, request.Status);
        Assert.Equal(385.50m, request.ActualCost);
        Assert.NotNull(request.CompletedDate);
        Assert.Equal("Replaced drainage pipe valve and resealed fitting", request.ResolutionNotes);
    }

    [Fact]
    public void UtilityMeterReading_ConsumptionCalculation_ShouldRecalculateAccurately()
    {
        var tenantId = Guid.NewGuid();
        var reading = new UtilityMeterReading(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            "Metropolis Tower",
            Guid.NewGuid(),
            "Suite 101",
            UtilityType.Electricity,
            readingDate: new DateTime(2026, 2, 1),
            previousReading: 12450.50m,
            currentReading: 13120.75m,
            ratePerUnit: 0.18m
        );

        // Consumption = 13120.75 - 12450.50 = 670.25 kWh
        Assert.Equal(670.25m, reading.ConsumptionUnits);

        // Total Cost = 670.25 * 0.18 = 120.645 -> 120.65
        Assert.Equal(120.65m, reading.TotalUtilityCost);

        // Update readings
        reading.UpdateReading(12450.50m, 13450.50m, 0.20m);
        // Consumption = 1000.00, Cost = 200.00
        Assert.Equal(1000m, reading.ConsumptionUnits);
        Assert.Equal(200m, reading.TotalUtilityCost);
    }
}
