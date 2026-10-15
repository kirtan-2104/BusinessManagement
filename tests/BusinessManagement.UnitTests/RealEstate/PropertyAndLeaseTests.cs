using BusinessManagement.Modules.RealEstate.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.RealEstate;

public class PropertyAndLeaseTests
{
    [Fact]
    public void Property_OccupancyRate_ShouldCalculateAccurately()
    {
        var tenantId = Guid.NewGuid();
        var property = new Property(
            Guid.NewGuid(),
            tenantId,
            "PROP-001",
            "Metropolis Tower",
            PropertyType.Commercial,
            "100 Financial Way",
            "New York",
            "NY",
            "10001",
            "USA",
            totalAreaSqFt: 50000m
        );

        Assert.Equal(0, property.TotalUnits);
        Assert.Equal(0, property.OccupiedUnits);
        Assert.Equal(0m, property.OccupancyRatePercentage);

        // Add 4 units
        var u1 = property.AddUnit("101", 1, UnitType.RetailShop, 1000m, 5000m);
        var u2 = property.AddUnit("201", 2, UnitType.Office, 2500m, 8000m);
        var u3 = property.AddUnit("301", 3, UnitType.Office, 3000m, 9500m);
        var u4 = property.AddUnit("401", 4, UnitType.Apartment, 4000m, 15000m);

        Assert.Equal(4, property.TotalUnits);
        Assert.Equal(0, property.OccupiedUnits);
        Assert.Equal(0m, property.OccupancyRatePercentage);

        // Lease 1 unit -> 25%
        var tenantPartyId1 = Guid.NewGuid();
        var leaseId1 = Guid.NewGuid();
        u1.LeaseUnit(tenantPartyId1, "Coffee Shop LLC", leaseId1);

        Assert.Equal(1, property.OccupiedUnits);
        Assert.Equal(25.00m, property.OccupancyRatePercentage);

        // Lease 2 more units -> 3/4 = 75%
        u2.LeaseUnit(Guid.NewGuid(), "Tech Startups Inc", Guid.NewGuid());
        u3.LeaseUnit(Guid.NewGuid(), "Legal Associates", Guid.NewGuid());

        Assert.Equal(3, property.OccupiedUnits);
        Assert.Equal(75.00m, property.OccupancyRatePercentage);

        // Vacate unit 1 -> 2/4 = 50%
        u1.VacateUnit();
        Assert.Equal(UnitStatus.Available, u1.Status);
        Assert.Null(u1.CurrentTenantPartyId);
        Assert.Null(u1.CurrentLeaseId);
        Assert.Equal(2, property.OccupiedUnits);
        Assert.Equal(50.00m, property.OccupancyRatePercentage);
    }

    [Fact]
    public void PropertyUnit_StatusTransitions_ShouldWorkCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();
        var unit = new PropertyUnit(
            Guid.NewGuid(),
            tenantId,
            propertyId,
            "SUITE-500",
            5,
            UnitType.Office,
            1500m,
            4500m
        );

        Assert.Equal(UnitStatus.Available, unit.Status);

        unit.Reserve();
        Assert.Equal(UnitStatus.Reserved, unit.Status);

        unit.SetMaintenance();
        Assert.Equal(UnitStatus.UnderMaintenance, unit.Status);

        unit.MakeAvailable();
        Assert.Equal(UnitStatus.Available, unit.Status);

        var tenantPartyId = Guid.NewGuid();
        var leaseId = Guid.NewGuid();
        unit.LeaseUnit(tenantPartyId, "Acme Corp", leaseId);
        Assert.Equal(UnitStatus.Occupied, unit.Status);
        Assert.Equal(tenantPartyId, unit.CurrentTenantPartyId);
        Assert.Equal("Acme Corp", unit.CurrentTenantName);
        Assert.Equal(leaseId, unit.CurrentLeaseId);
    }

    [Fact]
    public void LeaseAgreement_LifecycleAndEscalation_ShouldFunctionCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();
        var unitId = Guid.NewGuid();
        var tenantPartyId = Guid.NewGuid();

        var lease = new LeaseAgreement(
            Guid.NewGuid(),
            tenantId,
            "LSE-2026-001",
            propertyId,
            "Metropolis Tower",
            unitId,
            "101",
            tenantPartyId,
            "Coffee Shop LLC",
            startDate: new DateTime(2026, 1, 1),
            endDate: new DateTime(2027, 1, 1),
            monthlyRentAmount: 5000m,
            securityDepositAmount: 10000m,
            depositReceived: false,
            escalationPercentage: 5.0m, // 5% escalation
            billingCycleDay: 1
        );

        Assert.Equal(LeaseStatus.Draft, lease.Status);
        Assert.False(lease.DepositReceived);

        lease.SetDepositReceived(true);
        Assert.True(lease.DepositReceived);

        lease.Activate();
        Assert.Equal(LeaseStatus.Active, lease.Status);

        // Escalation with percentage (5000 + 5% = 5250)
        lease.ApplyEscalation();
        Assert.Equal(5250.00m, lease.MonthlyRentAmount);

        // Explicit new rent
        lease.ApplyEscalation(5500m);
        Assert.Equal(5500.00m, lease.MonthlyRentAmount);

        // Terminate
        lease.Terminate(new DateTime(2026, 12, 31), "Mutual early termination agreement");
        Assert.Equal(LeaseStatus.Terminated, lease.Status);
        Assert.Equal(new DateTime(2026, 12, 31), lease.TerminationDate);
        Assert.Equal("Mutual early termination agreement", lease.TerminationReason);
    }
}
