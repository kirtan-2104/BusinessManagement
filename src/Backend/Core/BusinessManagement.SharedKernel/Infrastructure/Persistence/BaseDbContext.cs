using System.Reflection;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.SharedKernel.Infrastructure.Persistence;

/// <summary>
/// Base DbContext with multi-tenancy, soft-delete, audit tracking,
/// standard decimal precision, and domain event dispatching built-in.
/// </summary>
public abstract class BaseDbContext : DbContext
{
    protected readonly ITenantContext TenantContext;
    protected readonly ICurrentUserContext CurrentUserContext;
    private readonly IDomainEventDispatcher? _eventDispatcher;

    public Guid CurrentTenantId => TenantContext?.TenantId ?? Guid.Empty;

    protected BaseDbContext(
        DbContextOptions options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null) : base(options)
    {
        TenantContext = tenantContext;
        CurrentUserContext = currentUserContext;
        _eventDispatcher = eventDispatcher;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.AddInterceptors(
            new AuditInterceptor(CurrentUserContext),
            new SoftDeleteInterceptor(CurrentUserContext)
        );
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Ignore DomainEvent type globally so EF Core doesn't try to map it as an entity
        modelBuilder.Ignore<DomainEvent>();

        // Apply global tenant query filters and soft delete filters dynamically
        ApplyGlobalFilters(modelBuilder);

        // Apply standard decimal precisions (18,2 for money, 18,4 for quantities)
        modelBuilder.ApplyStandardPrecision();
    }

    protected virtual void ApplyGlobalFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType != null)
            {
                // Filters are inherited from base types
                continue;
            }

            var clrType = entityType.ClrType;
            var isTenantScoped = typeof(ITenantScopedEntity).IsAssignableFrom(clrType);
            var isSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(clrType);

            if (!isTenantScoped && !isSoftDeletable)
            {
                continue;
            }

            if (isTenantScoped && isSoftDeletable)
            {
                var method = typeof(BaseDbContext)
                    .GetMethod(nameof(ConfigureTenantAndSoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(clrType);
                method.Invoke(this, [modelBuilder]);
            }
            else if (isTenantScoped)
            {
                var method = typeof(BaseDbContext)
                    .GetMethod(nameof(ConfigureTenantOnlyFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(clrType);
                method.Invoke(this, [modelBuilder]);
            }
            else if (isSoftDeletable)
            {
                var method = typeof(BaseDbContext)
                    .GetMethod(nameof(ConfigureSoftDeleteOnlyFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(clrType);
                method.Invoke(this, [modelBuilder]);
            }
        }
    }

    private void ConfigureTenantAndSoftDeleteFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantScopedEntity, ISoftDeletable
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted && e.TenantId == CurrentTenantId);
    }

    private void ConfigureTenantOnlyFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantScopedEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
    }

    private void ConfigureSoftDeleteOnlyFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ISoftDeletable
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // 1. Collect pending domain events before saving
        var domainEvents = ChangeTracker.Entries()
            .Select(e => e.Entity)
            .OfType<Entity<Guid>>()
            .SelectMany(e =>
            {
                var events = e.DomainEvents.ToList();
                e.ClearDomainEvents();
                return events;
            })
            .ToList();

        // 2. Commit transaction to database
        var result = await base.SaveChangesAsync(cancellationToken);

        // 3. Dispatch domain events after transaction commit
        if (_eventDispatcher != null && domainEvents.Count > 0)
        {
            await _eventDispatcher.DispatchEventsAsync(domainEvents, cancellationToken);
        }

        return result;
    }
}
