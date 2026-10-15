using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.Modules.Logistics.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Logistics;

public class LogisticsLifecycleIntegrationTests
{
    private static (
        LogisticsDbContext dbContext,
        VehicleAndDriverService vehicleDriverService,
        TripAndConsignmentService tripService,
        FreightAndExpenseService expenseService,
        Guid tenantId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<LogisticsDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var dbContext = new LogisticsDbContext(options, tenantContext, userContext);

        var vehicleDriverService = new VehicleAndDriverService(dbContext, tenantContext);
        var tripService = new TripAndConsignmentService(dbContext, tenantContext);
        var expenseService = new FreightAndExpenseService(dbContext, tenantContext);

        return (dbContext, vehicleDriverService, tripService, expenseService, tenantId);
    }

    [Fact]
    public async Task FullLogisticsLifecycle_Vehicle_Driver_TripDispatch_POD_FreightInvoice_AndMultiTenantIsolation()
    {
        var dbName = $"LogisticsTestDb_{Guid.NewGuid()}";
        var (dbContext, vehicleDriverService, tripService, expenseService, tenantId) =
            CreateTestEnvironment(dbName);

        // 1. Onboard Heavy Truck
        var vehicle = await vehicleDriverService.CreateVehicleAsync(new CreateVehicleRequest(
            VehicleNumber: "TRK-CHI-01",
            PlateNumber: "IL-992-KLR",
            VehicleType: VehicleType.Truck,
            Make: "Kenworth",
            Model: "T680",
            Year: 2024,
            FuelType: FuelType.Diesel,
            PayloadCapacityKg: 22000m,
            VolumeCapacityCbm: 75m,
            CurrentOdometerKm: 15000m,
            InsuranceExpiryDate: DateTime.UtcNow.AddYears(1),
            FitnessCertificateExpiryDate: DateTime.UtcNow.AddMonths(9),
            Notes: "Class 8 Long-Haul Tractor"
        ));

        vehicle.Should().NotBeNull();
        vehicle.VehicleNumber.Should().Be("TRK-CHI-01");
        vehicle.Status.Should().Be(VehicleStatus.Available);

        // 2. Onboard Commercial Driver
        var driver = await vehicleDriverService.CreateDriverAsync(new CreateDriverRequest(
            DriverCode: "DRV-1001",
            FullName: "Marcus Vance",
            ContactPhone: "+1-312-555-8120",
            LicenseNumber: "CDL-IL-981244",
            LicenseType: LicenseType.HeavyCommercial,
            LicenseExpiryDate: DateTime.UtcNow.AddYears(2),
            Notes: "Hazardous Materials & Tanker endorsements"
        ));

        driver.Should().NotBeNull();
        driver.DriverCode.Should().Be("DRV-1001");
        driver.Status.Should().Be(DriverStatus.Available);

        // 3. Create Shipment Consignment
        var customerId = Guid.NewGuid();
        var consignorId = Guid.NewGuid();
        var consignment = await tripService.CreateConsignmentAsync(new CreateConsignmentRequest(
            ConsignmentNumber: "CSG-2026-001",
            ConsignorPartyId: consignorId,
            ConsignorName: "Midwest Logistics Hub",
            OriginAddress: "400 W Central Ave, Chicago, IL",
            ConsigneePartyId: customerId,
            ConsigneeName: "Apex MegaStore",
            DestinationAddress: "800 Industrial Blvd, Columbus, OH",
            CargoDescription: "Palletized Consumer Electronics",
            WeightKg: 8500m,
            VolumeCbm: 32m,
            DeclaredValue: 120000m
        ));

        consignment.Should().NotBeNull();
        consignment.IsDelivered.Should().BeFalse();

        // 4. Create Trip Manifest with Stops and Consignment
        var trip = await tripService.CreateTripAsync(new CreateTripRequest(
            VehicleId: vehicle.Id,
            DriverId: driver.Id,
            OriginLocation: "Chicago, IL",
            DestinationLocation: "Columbus, OH",
            EstimatedDepartureDate: DateTime.UtcNow.AddHours(2),
            EstimatedArrivalDate: DateTime.UtcNow.AddHours(10),
            RouteNotes: "Route via I-65 S and I-70 E",
            Stops: new List<CreateTripStopRequest>
            {
                new(1, StopType.Pickup, "Midwest Hub Chicago", "400 W Central Ave, Chicago, IL", DateTime.UtcNow.AddHours(2)),
                new(2, StopType.Delivery, "Apex MegaStore Columbus", "800 Industrial Blvd, Columbus, OH", DateTime.UtcNow.AddHours(9))
            },
            ConsignmentIds: new List<Guid> { consignment.Id }
        ));

        trip.Should().NotBeNull();
        trip.TripNumber.Should().StartWith("TRP-");
        trip.Status.Should().Be(TripStatus.Planned);
        trip.Stops.Should().HaveCount(2);
        trip.Consignments.Should().HaveCount(1);
        trip.TotalCargoWeightKg.Should().Be(8500m);

        // 5. Dispatch Trip
        var departureTime = DateTime.UtcNow;
        var dispatchedTrip = await tripService.DispatchTripAsync(trip.Id, new DispatchTripRequest(
            StartOdometer: 15000m,
            DepartureTime: departureTime
        ));

        dispatchedTrip.Status.Should().Be(TripStatus.Dispatched);
        dispatchedTrip.StartOdometerKm.Should().Be(15000m);

        // Verify Vehicle and Driver statuses updated
        var updatedVehicle = await vehicleDriverService.GetVehicleByIdAsync(vehicle.Id);
        updatedVehicle.Status.Should().Be(VehicleStatus.Dispatched);

        var updatedDriver = await vehicleDriverService.GetDriverByIdAsync(driver.Id);
        updatedDriver.Status.Should().Be(DriverStatus.OnTrip);
        updatedDriver.CurrentTripId.Should().Be(trip.Id);

        // 6. Record Proof of Delivery (POD)
        var deliveredTime = DateTime.UtcNow.AddHours(8);
        var podTrip = await tripService.RecordPodAsync(trip.Id, new RecordProofOfDeliveryRequest(
            ReceiverName: "Sarah Connor (Warehouse Mgr)",
            ReceiverPhone: "+1-614-555-0144",
            DeliveredAt: deliveredTime,
            SignatureUrl: "data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciPjwvc3ZnPg==",
            Remarks: "Received in pristine condition with all seals verified"
        ));

        podTrip.IsPodConfirmed.Should().BeTrue();
        podTrip.PodReceiverName.Should().Be("Sarah Connor (Warehouse Mgr)");
        podTrip.Status.Should().Be(TripStatus.Delivered);

        // Consignment marked delivered
        var deliveredConsignments = await tripService.GetConsignmentsAsync(deliveredOnly: true);
        deliveredConsignments.Should().ContainSingle(c => c.Id == consignment.Id);

        // 8. Complete Trip (End Odometer)
        var completedTrip = await tripService.CompleteTripAsync(trip.Id, new CompleteTripRequest(
            EndOdometer: 15570m,
            CompletionTime: DateTime.UtcNow.AddHours(9)
        ));

        completedTrip.Status.Should().Be(TripStatus.Completed);
        completedTrip.TotalDistanceKm.Should().Be(570m); // 15570 - 15000

        // Vehicle & Driver freed
        var finalVehicle = await vehicleDriverService.GetVehicleByIdAsync(vehicle.Id);
        finalVehicle.Status.Should().Be(VehicleStatus.Available);
        finalVehicle.CurrentOdometerKm.Should().Be(15570m);

        var finalDriver = await vehicleDriverService.GetDriverByIdAsync(driver.Id);
        finalDriver.Status.Should().Be(DriverStatus.Available);
        finalDriver.CurrentTripId.Should().BeNull();

        // 9. Generate Freight Invoice
        var freightInvoice = await expenseService.CreateFreightInvoiceAsync(new CreateFreightInvoiceRequest(
            TripId: trip.Id,
            CustomerPartyId: customerId,
            CustomerName: "Apex MegaStore",
            InvoiceDate: DateTime.UtcNow,
            BaseFreightRate: 2100m,
            FuelSurcharge: 285.50m,
            TollCharges: 48m,
            LoadingUnloadingCharges: 100m,
            DetentionCharges: 0m,
            Notes: "Full-truckload transit"
        ));

        freightInvoice.Should().NotBeNull();
        freightInvoice.TotalFreightAmount.Should().Be(2533.50m); // 2100 + 285.50 + 48 + 100
        freightInvoice.IsInvoiced.Should().BeFalse();

        // 10. Log Fuel and Fleet Maintenance
        var fuelLog = await expenseService.LogFuelAsync(new LogFuelRequest(
            VehicleId: vehicle.Id,
            DriverId: driver.Id,
            LogDate: DateTime.UtcNow,
            FuelQuantityLiters: 160m,
            RatePerLiter: 1.50m,
            OdometerKm: 15400m,
            FuelStationName: "Love's Travel Stop #52",
            ReceiptNumber: "RCPT-LOVES-7712",
            TripId: trip.Id
        ));

        fuelLog.TotalCost.Should().Be(240m); // 160 * 1.50

        var maintenance = await expenseService.LogFleetMaintenanceAsync(new LogFleetMaintenanceRequest(
            VehicleId: vehicle.Id,
            MaintenanceDate: DateTime.UtcNow,
            ServiceType: "Preventative Maintenance - 15k Inspection",
            Cost: 450m,
            OdometerKm: 15570m,
            ServiceProviderName: "Kenworth Service Center",
            InvoiceNumber: "INV-KW-88123",
            Description: "Oil, filter change, brake shoe inspection"
        ));

        maintenance.Cost.Should().Be(450m);

        // 11. Multi-Tenant Isolation Verification
        var otherTenantId = Guid.NewGuid();
        var otherTenantContext = new TestTenantContext { TenantId = otherTenantId };
        var otherUserContext = new TestCurrentUserContext();
        var otherDbContext = new LogisticsDbContext(
            new DbContextOptionsBuilder<LogisticsDbContext>().UseInMemoryDatabase(dbName).Options,
            otherTenantContext,
            otherUserContext
        );

        var otherVehicleService = new VehicleAndDriverService(otherDbContext, otherTenantContext);
        var otherVehicles = await otherVehicleService.GetVehiclesAsync();
        otherVehicles.Should().BeEmpty("Tenant isolation must ensure vehicles cannot be viewed across tenants.");

        var otherTripService = new TripAndConsignmentService(otherDbContext, otherTenantContext);
        var otherTrips = await otherTripService.GetTripsAsync();
        otherTrips.Should().BeEmpty("Tenant isolation must ensure trips cannot be viewed across tenants.");
    }
}
