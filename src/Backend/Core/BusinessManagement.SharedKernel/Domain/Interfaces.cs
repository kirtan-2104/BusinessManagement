namespace BusinessManagement.SharedKernel.Domain;

/// <summary>
/// Marks an entity as belonging to a specific tenant.
/// All EF Core DbContexts apply a global query filter on this interface.
/// RULE: Never trust a client-supplied TenantId — always derive from authenticated claims.
/// </summary>
public interface ITenantScopedEntity
{
    Guid TenantId { get; }
}

/// <summary>
/// Marks an entity with standard audit columns.
/// Applied via EF Core interceptor — not manually in code.
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedAt { get; }
    string CreatedBy { get; }
    DateTime? UpdatedAt { get; }
    string? UpdatedBy { get; }
}

/// <summary>
/// Marks an entity with soft-delete capability.
/// EF Core global query filters exclude soft-deleted records.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTime? DeletedAt { get; }
    string? DeletedBy { get; }
}

/// <summary>
/// Marks an entity that supports optimistic concurrency via RowVersion.
/// </summary>
public interface IConcurrencyEntity
{
    byte[] RowVersion { get; }
}
