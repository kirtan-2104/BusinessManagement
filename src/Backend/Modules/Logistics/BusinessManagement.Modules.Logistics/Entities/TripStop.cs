using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class TripStop : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid TripId { get; private set; }
    public int StopSequence { get; private set; }
    public StopType StopType { get; private set; } = StopType.Delivery;
    public string LocationName { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;

    public DateTime? ScheduledArrival { get; private set; }
    public DateTime? ScheduledDeparture { get; private set; }
    public DateTime? ActualArrival { get; private set; }
    public DateTime? ActualDeparture { get; private set; }
    public StopStatus Status { get; private set; } = StopStatus.Pending;
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected TripStop() : base(Guid.NewGuid()) { }

    public TripStop(
        Guid id,
        Guid tenantId,
        Guid tripId,
        int stopSequence,
        StopType stopType,
        string locationName,
        string address,
        DateTime? scheduledArrival = null,
        DateTime? scheduledDeparture = null,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        TripId = tripId;
        StopSequence = stopSequence;
        StopType = stopType;
        LocationName = locationName;
        Address = address;
        ScheduledArrival = scheduledArrival;
        ScheduledDeparture = scheduledDeparture;
        Notes = notes;
        Status = StopStatus.Pending;
    }

    public void Arrive(DateTime arrivalTime)
    {
        ActualArrival = arrivalTime;
        Status = StopStatus.Reached;
    }

    public void Depart(DateTime departureTime)
    {
        ActualDeparture = departureTime;
        Status = StopStatus.Completed;
    }

    public void Skip(string reason)
    {
        Status = StopStatus.Skipped;
        Notes = (Notes != null ? Notes + " | Skipped: " : "Skipped: ") + reason;
    }
}
