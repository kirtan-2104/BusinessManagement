using System.ComponentModel.DataAnnotations.Schema;

namespace BusinessManagement.SharedKernel.Domain;

/// <summary>
/// Base entity with strongly-typed ID.
/// All domain entities inherit from this.
/// Never exposes a public setter for Id after construction.
/// </summary>
public abstract class Entity<TId> where TId : notnull
{
    private readonly List<DomainEvent> _domainEvents = [];

    protected Entity(TId id) => Id = id;

    // EF Core requires parameterless constructor
    protected Entity() { }

    public TId Id { get; protected set; } = default!;

    [NotMapped]
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(DomainEvent domainEvent) =>
        _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();

    public override bool Equals(object? obj)
    {
        if (obj is not Entity<TId> other) return false;
        if (ReferenceEquals(this, other)) return true;
        if (GetType() != other.GetType()) return false;
        return Id.Equals(other.Id);
    }

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        left?.Equals(right) ?? right is null;

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) =>
        !(left == right);
}

/// <summary>
/// Convenient base class for standard Guid-keyed entities.
/// </summary>
public abstract class BaseEntity : Entity<Guid>
{
    protected BaseEntity() : base(Guid.NewGuid()) { }
    protected BaseEntity(Guid id) : base(id == Guid.Empty ? Guid.NewGuid() : id) { }
}

