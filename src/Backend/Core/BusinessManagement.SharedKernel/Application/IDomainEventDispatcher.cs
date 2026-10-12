using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.SharedKernel.Application;

/// <summary>
/// Dispatches domain events after database transaction commits.
/// Ensures events are handled without blocking primary transactional work.
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchEventsAsync(IEnumerable<DomainEvent> events, CancellationToken cancellationToken = default);
}
