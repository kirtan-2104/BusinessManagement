using BusinessManagement.Modules.Logistics.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Logistics;

public class VehicleAndDriverTests
{
    [Fact]
    public void Vehicle_CreationAndProperties_ShouldInitializeCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var vehicle = new Vehicle(
            Guid.NewGuid(),
            tenantId,
            "VEH-101",
            "TRK-9872",
            VehicleType.Truck,
            "Volvo",
            "FH16",
            2023,
            FuelType.Diesel,
            payloadCapacityKg: 25000m,
            volumeCapacityCbm: 85m,
            currentOdometerKm: 12500m,
            DateTime.UtcNow.AddYears(1),
            DateTime.UtcNow.AddMonths(6),
            "Heavy cargo long-haul truck"
        );

        Assert.Equal("VEH-101", vehicle.VehicleNumber);
        Assert.Equal("TRK-9872", vehicle.PlateNumber);
        Assert.Equal(VehicleType.Truck, vehicle.VehicleType);
        Assert.Equal(VehicleStatus.Available, vehicle.Status);
        Assert.Equal(25000m, vehicle.PayloadCapacityKg);
        Assert.Equal(85m, vehicle.VolumeCapacityCbm);
        Assert.Equal(12500m, vehicle.CurrentOdometerKm);
    }

    [Fact]
    public void Vehicle_LifecycleAndStatusTransitions_ShouldWorkCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var vehicle = new Vehicle(
            Guid.NewGuid(),
            tenantId,
            "VEH-VAN-01",
            "VAN-5521",
            VehicleType.Van,
            "Mercedes-Benz",
            "Sprinter",
            2024,
            FuelType.Diesel,
            payloadCapacityKg: 1500m,
            volumeCapacityCbm: 14m,
            currentOdometerKm: 5000m
        );

        vehicle.Dispatch();
        Assert.Equal(VehicleStatus.Dispatched, vehicle.Status);

        vehicle.ReturnFromTrip(5300m);
        Assert.Equal(VehicleStatus.Available, vehicle.Status);
        Assert.Equal(5300m, vehicle.CurrentOdometerKm);

        vehicle.SendToMaintenance();
        Assert.Equal(VehicleStatus.InMaintenance, vehicle.Status);

        // Dispathing while in maintenance throws
        Assert.Throws<InvalidOperationException>(() => vehicle.Dispatch());

        vehicle.ReleaseFromMaintenance();
        Assert.Equal(VehicleStatus.Available, vehicle.Status);

        vehicle.UpdateOdometer(5800m);
        Assert.Equal(5800m, vehicle.CurrentOdometerKm);
    }

    [Fact]
    public void Driver_LicenseValidityAndAssignment_ShouldTrackAccurately()
    {
        var tenantId = Guid.NewGuid();
        var validDriver = new Driver(
            Guid.NewGuid(),
            tenantId,
            "DRV-001",
            "Alexander Wright",
            "+1-555-0199",
            "DL-992819",
            LicenseType.HeavyCommercial,
            licenseExpiryDate: DateTime.UtcNow.AddYears(2),
            "Experienced hazmat driver"
        );

        Assert.Equal(DriverStatus.Available, validDriver.Status);
        Assert.True(validDriver.IsLicenseValid(DateTime.UtcNow));

        var tripId = Guid.NewGuid();
        validDriver.AssignToTrip(tripId);
        Assert.Equal(DriverStatus.OnTrip, validDriver.Status);
        Assert.Equal(tripId, validDriver.CurrentTripId);

        // Assigning an already assigned driver throws
        Assert.Throws<InvalidOperationException>(() => validDriver.AssignToTrip(Guid.NewGuid()));

        validDriver.ReleaseFromTrip();
        Assert.Equal(DriverStatus.Available, validDriver.Status);
        Assert.Null(validDriver.CurrentTripId);

        validDriver.SetStatus(DriverStatus.Suspended);
        Assert.Equal(DriverStatus.Suspended, validDriver.Status);

        validDriver.SetStatus(DriverStatus.Available);
        Assert.Equal(DriverStatus.Available, validDriver.Status);

        // Expired driver check
        var expiredDriver = new Driver(
            Guid.NewGuid(),
            tenantId,
            "DRV-002",
            "Robert Stone",
            "+1-555-0200",
            "DL-112233",
            LicenseType.MediumCommercial,
            licenseExpiryDate: DateTime.UtcNow.AddDays(-1)
        );

        Assert.False(expiredDriver.IsLicenseValid(DateTime.UtcNow));
    }
}
