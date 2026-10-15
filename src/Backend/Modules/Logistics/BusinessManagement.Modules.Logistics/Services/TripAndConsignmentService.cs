using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Logistics.Services;

public class TripAndConsignmentService : ITripAndConsignmentService
{
    private readonly LogisticsDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public TripAndConsignmentService(LogisticsDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<ConsignmentDto>> GetConsignmentsAsync(bool? deliveredOnly = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ShipmentConsignments.AsNoTracking();

        if (deliveredOnly.HasValue)
        {
            query = query.Where(c => c.IsDelivered == deliveredOnly.Value);
        }

        var list = await query.OrderByDescending(c => c.CreatedAt).ToListAsync(cancellationToken);
        return list.Select(MapConsignment).ToList();
    }

    public async Task<ConsignmentDto> CreateConsignmentAsync(CreateConsignmentRequest request, CancellationToken cancellationToken = default)
    {
        var consignment = new ShipmentConsignment(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.ConsignmentNumber,
            request.ConsignorPartyId,
            request.ConsignorName,
            request.OriginAddress,
            request.ConsigneePartyId,
            request.ConsigneeName,
            request.DestinationAddress,
            request.CargoDescription,
            request.WeightKg,
            request.VolumeCbm,
            request.DeclaredValue,
            request.SalesOrderId,
            request.DeliveryNoteId
        );

        _dbContext.ShipmentConsignments.Add(consignment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapConsignment(consignment);
    }

    public async Task<List<TripDto>> GetTripsAsync(TripStatus? status = null, Guid? vehicleId = null, Guid? driverId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Trips
            .Include(t => t.Stops)
            .Include(t => t.Consignments)
            .AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (vehicleId.HasValue)
        {
            query = query.Where(t => t.VehicleId == vehicleId.Value);
        }

        if (driverId.HasValue)
        {
            query = query.Where(t => t.DriverId == driverId.Value);
        }

        var list = await query.OrderByDescending(t => t.EstimatedDepartureDate).ToListAsync(cancellationToken);
        return list.Select(MapTrip).ToList();
    }

    public async Task<TripDto> GetTripByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Stops)
            .Include(t => t.Consignments)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {id} was not found.");

        return MapTrip(trip);
    }

    public async Task<TripDto> CreateTripAsync(CreateTripRequest request, CancellationToken cancellationToken = default)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == request.VehicleId, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {request.VehicleId} was not found.");

        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, cancellationToken)
            ?? throw new NotFoundException($"Driver with ID {request.DriverId} was not found.");

        var count = await _dbContext.Trips.CountAsync(cancellationToken);
        var tripNumber = $"TRP-{DateTime.UtcNow:yyyyMM}-{count + 1:D4}";

        var trip = new Trip(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            tripNumber,
            vehicle.Id,
            vehicle.VehicleNumber,
            driver.Id,
            driver.FullName,
            request.OriginLocation,
            request.DestinationLocation,
            request.EstimatedDepartureDate,
            request.EstimatedArrivalDate,
            request.RouteNotes
        );

        if (request.Stops != null && request.Stops.Any())
        {
            foreach (var s in request.Stops)
            {
                var stop = trip.AddStop(s.StopType, s.LocationName, s.Address, s.ScheduledArrival, s.ScheduledDeparture, s.Notes);
                _dbContext.TripStops.Add(stop);
            }
        }

        if (request.ConsignmentIds != null && request.ConsignmentIds.Any())
        {
            var consignments = await _dbContext.ShipmentConsignments
                .Where(c => request.ConsignmentIds.Contains(c.Id))
                .ToListAsync(cancellationToken);

            foreach (var c in consignments)
            {
                trip.AddConsignment(c);
            }
        }

        _dbContext.Trips.Add(trip);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapTrip(trip);
    }

    public async Task<TripStopDto> AddTripStopAsync(Guid tripId, CreateTripStopRequest request, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Stops)
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {tripId} was not found.");

        var stop = trip.AddStop(request.StopType, request.LocationName, request.Address, request.ScheduledArrival, request.ScheduledDeparture, request.Notes);
        _dbContext.TripStops.Add(stop);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapStop(stop);
    }

    public async Task<TripDto> DispatchTripAsync(Guid id, DispatchTripRequest request, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Stops)
            .Include(t => t.Consignments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {id} was not found.");

        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == trip.VehicleId, cancellationToken)
            ?? throw new NotFoundException($"Vehicle with ID {trip.VehicleId} was not found.");

        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == trip.DriverId, cancellationToken)
            ?? throw new NotFoundException($"Driver with ID {trip.DriverId} was not found.");

        trip.Dispatch(request.StartOdometer, request.DepartureTime);
        vehicle.Dispatch();
        driver.AssignToTrip(trip.Id);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapTrip(trip);
    }

    public async Task<TripDto> RecordPodAsync(Guid id, RecordProofOfDeliveryRequest request, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Stops)
            .Include(t => t.Consignments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {id} was not found.");

        trip.RecordProofOfDelivery(
            request.ReceiverName,
            request.ReceiverPhone,
            request.DeliveredAt ?? DateTime.UtcNow,
            request.SignatureUrl,
            request.Remarks
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapTrip(trip);
    }

    public async Task<TripDto> CompleteTripAsync(Guid id, CompleteTripRequest request, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Stops)
            .Include(t => t.Consignments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {id} was not found.");

        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == trip.VehicleId, cancellationToken);
        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == trip.DriverId, cancellationToken);

        trip.CompleteTrip(request.EndOdometer, request.CompletionTime);
        vehicle?.ReturnFromTrip(request.EndOdometer);
        driver?.ReleaseFromTrip();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapTrip(trip);
    }

    public async Task<TripDto> CancelTripAsync(Guid id, string reason, CancellationToken cancellationToken = default)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Stops)
            .Include(t => t.Consignments)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Trip with ID {id} was not found.");

        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == trip.VehicleId, cancellationToken);
        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.Id == trip.DriverId, cancellationToken);

        trip.Cancel(reason);
        if (vehicle != null && vehicle.Status == VehicleStatus.Dispatched)
        {
            vehicle.ReturnFromTrip(trip.StartOdometerKm);
        }
        if (driver != null && driver.CurrentTripId == trip.Id)
        {
            driver.ReleaseFromTrip();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapTrip(trip);
    }

    private static TripDto MapTrip(Trip t) => new(
        t.Id,
        t.TripNumber,
        t.VehicleId,
        t.VehicleNumber,
        t.DriverId,
        t.DriverName,
        t.Status,
        t.EstimatedDepartureDate,
        t.ActualDepartureDate,
        t.EstimatedArrivalDate,
        t.ActualArrivalDate,
        t.StartOdometerKm,
        t.EndOdometerKm,
        t.TotalDistanceKm,
        t.OriginLocation,
        t.DestinationLocation,
        t.RouteNotes,
        t.IsPodConfirmed,
        t.PodReceiverName,
        t.PodReceiverPhone,
        t.PodDeliveredAt,
        t.PodSignatureUrl,
        t.PodRemarks,
        t.TotalCargoWeightKg,
        t.TotalCargoVolumeCbm,
        t.Stops.Select(MapStop).OrderBy(s => s.StopSequence).ToList(),
        t.Consignments.Select(MapConsignment).ToList()
    );

    private static TripStopDto MapStop(TripStop s) => new(
        s.Id,
        s.TripId,
        s.StopSequence,
        s.StopType,
        s.LocationName,
        s.Address,
        s.ScheduledArrival,
        s.ScheduledDeparture,
        s.ActualArrival,
        s.ActualDeparture,
        s.Status,
        s.Notes
    );

    private static ConsignmentDto MapConsignment(ShipmentConsignment c) => new(
        c.Id,
        c.ConsignmentNumber,
        c.TripId,
        c.ConsignorPartyId,
        c.ConsignorName,
        c.OriginAddress,
        c.ConsigneePartyId,
        c.ConsigneeName,
        c.DestinationAddress,
        c.CargoDescription,
        c.WeightKg,
        c.VolumeCbm,
        c.DeclaredValue,
        c.SalesOrderId,
        c.DeliveryNoteId,
        c.IsDelivered,
        c.DeliveredAt
    );
}
