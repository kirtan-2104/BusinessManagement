using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;
using BusinessManagement.Modules.RealEstate.Persistence;
using BusinessManagement.Modules.RealEstate.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.RealEstate;

public class RealEstateLifecycleIntegrationTests
{
    private static (
        RealEstateDbContext dbContext,
        PropertyService propertyService,
        LeaseService leaseService,
        MaintenanceAndUtilityService maintenanceService,
        Guid tenantId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<RealEstateDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var dbContext = new RealEstateDbContext(options, tenantContext, userContext);

        var propertyService = new PropertyService(dbContext, tenantContext);
        var leaseService = new LeaseService(dbContext, tenantContext);
        var maintenanceService = new MaintenanceAndUtilityService(dbContext, tenantContext);

        return (dbContext, propertyService, leaseService, maintenanceService, tenantId);
    }

    [Fact]
    public async Task FullRealEstateLifecycle_Property_Units_LeaseActivation_RentRoll_Maintenance_Utilities_AndTermination()
    {
        var dbName = $"RealEstateTestDb_{Guid.NewGuid()}";
        var (dbContext, propertyService, leaseService, maintenanceService, tenantId) =
            CreateTestEnvironment(dbName);

        // 1. Create Commercial Property
        var property = await propertyService.CreatePropertyAsync(new CreatePropertyRequest(
            PropertyCode: "PROP-NYC-01",
            Name: "Empire Business Center",
            Type: PropertyType.Commercial,
            Address: "350 5th Ave",
            City: "New York",
            State: "NY",
            PostalCode: "10118",
            Country: "USA",
            TotalAreaSqFt: 80000m,
            Notes: "Prime Midtown Commercial Complex"
        ));

        property.Should().NotBeNull();
        property.PropertyCode.Should().Be("PROP-NYC-01");
        property.TotalUnits.Should().Be(0);
        property.OccupancyRatePercentage.Should().Be(0);

        // 2. Add Two Units
        var unit1 = await propertyService.AddUnitAsync(property.Id, new CreatePropertyUnitRequest(
            UnitNumber: "Suite 100",
            FloorNumber: 1,
            UnitType: UnitType.RetailShop,
            AreaSqFt: 2500m,
            BaseRentAmount: 12000m,
            Notes: "Ground floor retail space"
        ));

        var unit2 = await propertyService.AddUnitAsync(property.Id, new CreatePropertyUnitRequest(
            UnitNumber: "Suite 200",
            FloorNumber: 2,
            UnitType: UnitType.Office,
            AreaSqFt: 5000m,
            BaseRentAmount: 20000m,
            Notes: "Second floor executive office suite"
        ));

        unit1.Status.Should().Be(UnitStatus.Available);
        unit2.Status.Should().Be(UnitStatus.Available);

        var refreshedProp = await propertyService.GetPropertyByIdAsync(property.Id);
        refreshedProp.TotalUnits.Should().Be(2);
        refreshedProp.OccupiedUnits.Should().Be(0);
        refreshedProp.OccupancyRatePercentage.Should().Be(0m);

        // 3. Draft & Activate Lease for Unit 1
        var tenantPartyId = Guid.NewGuid();
        var lease = await leaseService.CreateLeaseAsync(new CreateLeaseRequest(
            PropertyId: property.Id,
            UnitId: unit1.Id,
            TenantPartyId: tenantPartyId,
            TenantName: "Apex Retailers Inc",
            StartDate: new DateTime(2026, 1, 1),
            EndDate: new DateTime(2027, 1, 1),
            MonthlyRentAmount: 12000m,
            SecurityDepositAmount: 24000m,
            DepositReceived: true,
            EscalationPercentage: 5.0m,
            BillingCycleDay: 1,
            Notes: "1-year standard commercial lease"
        ));

        lease.Status.Should().Be(LeaseStatus.Active);
        lease.DepositReceived.Should().BeTrue();
        lease.ScheduleItems.Count.Should().Be(12);

        // Verify Unit 1 is now Occupied and Property occupancy is 50%
        var propAfterLease = await propertyService.GetPropertyByIdAsync(property.Id);
        propAfterLease.OccupiedUnits.Should().Be(1);
        propAfterLease.OccupancyRatePercentage.Should().Be(50.00m);

        var leasedUnit1 = propAfterLease.Units.First(u => u.Id == unit1.Id);
        leasedUnit1.Status.Should().Be(UnitStatus.Occupied);
        leasedUnit1.CurrentTenantPartyId.Should().Be(tenantPartyId);
        leasedUnit1.CurrentTenantName.Should().Be("Apex Retailers Inc");

        // 4. Generate Rent Roll Invoices
        var rentRollResult = await leaseService.GenerateRentRollAsync(new GenerateRentRollRequest(
            DueUpToDate: new DateTime(2026, 3, 15)
        ));

        rentRollResult.GeneratedInvoicesCount.Should().BeGreaterThanOrEqualTo(3);
        rentRollResult.TotalBilledAmount.Should().Be(36000m); // 3 months * 12,000

        // 5. File Maintenance Request & Complete
        var ticket = await maintenanceService.CreateMaintenanceRequestAsync(new CreateMaintenanceRequest(
            PropertyId: property.Id,
            UnitId: unit1.Id,
            Title: "HVAC Thermostat Calibration",
            Description: "Thermostat in main showroom reading 8 degrees above set temperature",
            Priority: MaintenancePriority.High,
            TenantPartyId: tenantPartyId,
            TenantName: "Apex Retailers Inc",
            EstimatedCost: 250m,
            IsBilledToTenant: false
        ));

        ticket.Status.Should().Be(MaintenanceStatus.Reported);

        await maintenanceService.UpdateMaintenanceStatusAsync(ticket.Id, new UpdateMaintenanceStatusRequest(
            Status: MaintenanceStatus.InProgress
        ));

        var completedTicket = await maintenanceService.UpdateMaintenanceStatusAsync(ticket.Id, new UpdateMaintenanceStatusRequest(
            Status: MaintenanceStatus.Completed,
            ActualCost: 280.00m,
            ResolutionNotes: "Calibrated digital thermostat and replaced sensor battery"
        ));

        completedTicket.Status.Should().Be(MaintenanceStatus.Completed);
        completedTicket.ActualCost.Should().Be(280.00m);
        completedTicket.CompletedDate.Should().NotBeNull();

        // 6. Record Utility Meter Reading
        var meterReading = await maintenanceService.LogUtilityReadingAsync(new LogUtilityReadingRequest(
            PropertyId: property.Id,
            UnitId: unit1.Id,
            UtilityType: UtilityType.Electricity,
            ReadingDate: new DateTime(2026, 1, 31),
            PreviousReading: 15200.00m,
            CurrentReading: 16800.50m,
            RatePerUnit: 0.22m
        ));

        meterReading.ConsumptionUnits.Should().Be(1600.50m);
        meterReading.TotalUtilityCost.Should().Be(352.11m); // 1600.50 * 0.22 = 352.11

        // 7. Terminate Lease & Verify Unit is Vacated
        var terminatedLease = await leaseService.TerminateLeaseAsync(lease.Id, new TerminateLeaseRequest(
            TerminationDate: new DateTime(2026, 12, 31),
            Reason: "Lease concluded successfully"
        ));

        terminatedLease.Status.Should().Be(LeaseStatus.Terminated);

        var propAfterTermination = await propertyService.GetPropertyByIdAsync(property.Id);
        propAfterTermination.OccupiedUnits.Should().Be(0);
        propAfterTermination.OccupancyRatePercentage.Should().Be(0m);

        var finalUnit1 = propAfterTermination.Units.First(u => u.Id == unit1.Id);
        finalUnit1.Status.Should().Be(UnitStatus.Available);
        finalUnit1.CurrentTenantPartyId.Should().BeNull();
        finalUnit1.CurrentLeaseId.Should().BeNull();
    }
}
