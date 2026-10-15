using BusinessManagement.Modules.Logistics.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Logistics;

public class TripAndPodTests
{
    [Fact]
    public void Trip_ManifestStopsAndLifecycle_ShouldTrackAccurately()
    {
        var tenantId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var driverId = Guid.NewGuid();

        var trip = new Trip(
            Guid.NewGuid(),
            tenantId,
            "TRIP-2026-001",
            vehicleId,
            "TRK-9872",
            driverId,
            "Alexander Wright",
            originLocation: "Central Distribution Hub, Chicago, IL",
            destinationLocation: "Retail Depot, Minneapolis, MN",
            estimatedDepartureDate: DateTime.UtcNow.AddHours(1),
            estimatedArrivalDate: DateTime.UtcNow.AddHours(9),
            routeNotes: "Fragile cargo, temperature sensitive"
        );

        Assert.Equal(TripStatus.Planned, trip.Status);
        Assert.Empty(trip.Stops);

        // Add 2 stops: 1 Pickup, 1 Delivery
        var s1 = trip.AddStop(
            StopType.Pickup,
            locationName: "Central Distribution Hub",
            address: "100 Logistics Way, Chicago, IL",
            scheduledArrival: DateTime.UtcNow.AddHours(1)
        );

        var s2 = trip.AddStop(
            StopType.Delivery,
            locationName: "Retail Depot",
            address: "400 Commercial Ave, Minneapolis, MN",
            scheduledArrival: DateTime.UtcNow.AddHours(8)
        );

        Assert.Equal(2, trip.Stops.Count);
        Assert.Equal(1, s1.StopSequence);
        Assert.Equal(2, s2.StopSequence);

        // Dispatch trip with odometer
        var departureTime = DateTime.UtcNow;
        trip.Dispatch(startOdometer: 12500m, departureTime: departureTime);
        Assert.Equal(TripStatus.Dispatched, trip.Status);
        Assert.Equal(12500m, trip.StartOdometerKm);
        Assert.Equal(departureTime, trip.ActualDepartureDate);

        trip.MarkInTransit();
        Assert.Equal(TripStatus.InTransit, trip.Status);

        // Arrive & Depart Stop 1
        s1.Arrive(DateTime.UtcNow.AddMinutes(10));
        Assert.Equal(StopStatus.Reached, s1.Status);
        s1.Depart(DateTime.UtcNow.AddMinutes(30));
        Assert.Equal(StopStatus.Completed, s1.Status);

        // Complete Trip with End Odometer
        var completionTime = DateTime.UtcNow.AddHours(8);
        trip.CompleteTrip(endOdometer: 13150m, completionTime: completionTime);
        Assert.Equal(TripStatus.Completed, trip.Status);
        Assert.Equal(13150m, trip.EndOdometerKm);
        Assert.Equal(650m, trip.TotalDistanceKm); // 13150 - 12500
    }

    [Fact]
    public void ShipmentConsignment_AndDigitalPod_ShouldConfirmDelivery()
    {
        var tenantId = Guid.NewGuid();
        var consignment = new ShipmentConsignment(
            Guid.NewGuid(),
            tenantId,
            "CON-2026-901",
            consignorPartyId: Guid.NewGuid(),
            consignorName: "Apex Electronics Corp",
            originAddress: "Chicago, IL",
            consigneePartyId: Guid.NewGuid(),
            consigneeName: "BestStore North",
            destinationAddress: "Minneapolis, MN",
            cargoDescription: "High-end television displays",
            weightKg: 4200m,
            volumeCbm: 18.5m,
            declaredValue: 85000m
        );

        Assert.False(consignment.IsDelivered);
        Assert.Null(consignment.TripId);

        var tripId = Guid.NewGuid();
        var trip = new Trip(
            tripId,
            tenantId,
            "TRIP-2026-002",
            Guid.NewGuid(),
            "TRK-9872",
            Guid.NewGuid(),
            "Alexander Wright",
            "Chicago, IL",
            "Minneapolis, MN",
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(8)
        );

        trip.AddConsignment(consignment);
        Assert.Equal(tripId, consignment.TripId);
        Assert.Equal(4200m, trip.TotalCargoWeightKg);
        Assert.Equal(18.5m, trip.TotalCargoVolumeCbm);

        // Confirm POD on Trip
        var podTime = DateTime.UtcNow;
        trip.RecordProofOfDelivery("Jane Smith (Store Manager)", "+1-555-9988", podTime, "https://storage.cdn/pod/sig.png", "All boxes intact");

        Assert.True(trip.IsPodConfirmed);
        Assert.Equal("Jane Smith (Store Manager)", trip.PodReceiverName);
        Assert.Equal("+1-555-9988", trip.PodReceiverPhone);
        Assert.Equal(TripStatus.Delivered, trip.Status);
        Assert.True(consignment.IsDelivered);
        Assert.Equal(podTime, consignment.DeliveredAt);
    }

    [Fact]
    public void FreightInvoice_AndFuelLog_Calculations_ShouldBeExact()
    {
        var tenantId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // Freight Invoice
        var invoice = new FreightInvoice(
            Guid.NewGuid(),
            tenantId,
            "INV-FRT-001",
            tripId,
            "TRIP-2026-001",
            customerId,
            customerName: "BestStore North Inc",
            invoiceDate: DateTime.UtcNow,
            baseFreightRate: 1850.00m,
            fuelSurcharge: 245.50m,
            tollCharges: 42.00m,
            loadingUnloadingCharges: 0m,
            detentionCharges: 75.00m,
            notes: "Express freight haul"
        );

        // 1850 + 245.50 + 42.00 + 75.00 = 2212.50
        Assert.Equal(2212.50m, invoice.TotalFreightAmount);
        Assert.False(invoice.IsInvoiced);

        var salesInvoiceId = Guid.NewGuid();
        invoice.MarkInvoiced(salesInvoiceId);
        Assert.True(invoice.IsInvoiced);
        Assert.Equal(salesInvoiceId, invoice.SalesInvoiceId);

        // Fuel Log
        var vehicleId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var fuelLog = new FuelLog(
            Guid.NewGuid(),
            tenantId,
            vehicleId,
            "TRK-9872",
            driverId,
            "Alexander Wright",
            logDate: DateTime.UtcNow,
            fuelQuantityLiters: 180m,
            ratePerLiter: 1.45m,
            odometerKm: 13000m,
            fuelStationName: "Shell Highway Stop #41",
            receiptNumber: "RCPT-98112",
            tripId: tripId
        );

        // 180 * 1.45 = 261.00
        Assert.Equal(261.00m, fuelLog.TotalCost);
    }
}
