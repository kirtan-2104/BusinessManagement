namespace BusinessManagement.SharedKernel.Domain;

/// <summary>
/// Base class for Domain Events.
/// Domain events are raised within the domain and dispatched after transaction commit.
/// </summary>
public abstract record DomainEvent
{
    protected DomainEvent()
    {
        EventId = Guid.NewGuid();
        OccurredAt = DateTime.UtcNow;
    }

    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
}
