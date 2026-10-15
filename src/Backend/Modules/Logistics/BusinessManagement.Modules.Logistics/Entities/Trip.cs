using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class Trip : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<TripStop> _stops = new();
    private readonly List<ShipmentConsignment> _consignments = new();

    public Guid TenantId { get; set; }
    public string TripNumber { get; private set; } = string.Empty;

    public Guid VehicleId { get; private set; }
    public string VehicleNumber { get; private set; } = string.Empty;

    public Guid DriverId { get; private set; }
    public string DriverName { get; private set; } = string.Empty;

    public TripStatus Status { get; private set; } = TripStatus.Planned;

    public DateTime EstimatedDepartureDate { get; private set; }
    public DateTime? ActualDepartureDate { get; private set; }
    public DateTime EstimatedArrivalDate { get; private set; }
    public DateTime? ActualArrivalDate { get; private set; }

    public decimal StartOdometerKm { get; private set; }
    public decimal EndOdometerKm { get; private set; }
    public decimal TotalDistanceKm => Math.Max(0, EndOdometerKm - StartOdometerKm);

    public string OriginLocation { get; private set; } = string.Empty;
    public string DestinationLocation { get; private set; } = string.Empty;
    public string? RouteNotes { get; private set; }

    // Proof of Delivery (POD)
    public bool IsPodConfirmed { get; private set; }
    public string? PodReceiverName { get; private set; }
    public string? PodReceiverPhone { get; private set; }
    public DateTime? PodDeliveredAt { get; private set; }
    public string? PodSignatureUrl { get; private set; }
    public string? PodRemarks { get; private set; }

    public IReadOnlyCollection<TripStop> Stops => _stops.AsReadOnly();
    public IReadOnlyCollection<ShipmentConsignment> Consignments => _consignments.AsReadOnly();

    public decimal TotalCargoWeightKg => _consignments.Sum(c => c.WeightKg);
    public decimal TotalCargoVolumeCbm => _consignments.Sum(c => c.VolumeCbm);

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected Trip() : base(Guid.NewGuid()) { }

    public Trip(
        Guid id,
        Guid tenantId,
        string tripNumber,
        Guid vehicleId,
        string vehicleNumber,
        Guid driverId,
        string driverName,
        string originLocation,
        string destinationLocation,
        DateTime estimatedDepartureDate,
        DateTime estimatedArrivalDate,
        string? routeNotes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        TripNumber = tripNumber;
        VehicleId = vehicleId;
        VehicleNumber = vehicleNumber;
        DriverId = driverId;
        DriverName = driverName;
        OriginLocation = originLocation;
        DestinationLocation = destinationLocation;
        EstimatedDepartureDate = estimatedDepartureDate;
        EstimatedArrivalDate = estimatedArrivalDate;
        RouteNotes = routeNotes;
        Status = TripStatus.Planned;
    }

    public TripStop AddStop(
        StopType stopType,
        string locationName,
        string address,
        DateTime? scheduledArrival = null,
        DateTime? scheduledDeparture = null,
        string? notes = null,
        Guid? stopId = null)
    {
        var seq = _stops.Count + 1;
        var stop = new TripStop(
            stopId ?? Guid.NewGuid(),
            TenantId,
            Id,
            seq,
            stopType,
            locationName,
            address,
            scheduledArrival,
            scheduledDeparture,
            notes
        );
        _stops.Add(stop);
        return stop;
    }

    public void AddConsignment(ShipmentConsignment consignment)
    {
        consignment.AssignToTrip(Id);
        _consignments.Add(consignment);
    }

    public void Dispatch(decimal startOdometer, DateTime departureTime)
    {
        if (Status != TripStatus.Planned)
        {
            throw new InvalidOperationException($"Trip {TripNumber} cannot be dispatched from status {Status}.");
        }
        StartOdometerKm = startOdometer;
        EndOdometerKm = startOdometer;
        ActualDepartureDate = departureTime;
        Status = TripStatus.Dispatched;
    }

    public void MarkInTransit()
    {
        if (Status == TripStatus.Dispatched)
        {
            Status = TripStatus.InTransit;
        }
    }

    public void RecordProofOfDelivery(
        string receiverName,
        string? receiverPhone,
        DateTime deliveredAt,
        string? signatureUrl = null,
        string? remarks = null)
    {
        PodReceiverName = receiverName;
        PodReceiverPhone = receiverPhone;
        PodDeliveredAt = deliveredAt;
        PodSignatureUrl = signatureUrl;
        PodRemarks = remarks;
        IsPodConfirmed = true;
        Status = TripStatus.Delivered;

        foreach (var c in _consignments)
        {
            c.MarkDelivered(deliveredAt);
        }
    }

    public void CompleteTrip(decimal endOdometer, DateTime completionTime)
    {
        if (endOdometer < StartOdometerKm)
        {
            throw new ArgumentException("End odometer cannot be less than start odometer.");
        }
        EndOdometerKm = endOdometer;
        ActualArrivalDate = completionTime;
        Status = TripStatus.Completed;
    }

    public void Cancel(string reason)
    {
        Status = TripStatus.Cancelled;
        RouteNotes = (RouteNotes != null ? RouteNotes + " | Cancelled: " : "Cancelled: ") + reason;
    }
}
