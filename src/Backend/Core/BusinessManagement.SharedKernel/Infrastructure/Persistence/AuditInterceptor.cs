using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BusinessManagement.SharedKernel.Infrastructure.Persistence;

/// <summary>
/// EF Core interceptor that automatically sets audit fields on IAuditableEntity.
/// Uses UTC timestamps everywhere. Never allows client-overriding of CreatedAt/CreatedBy.
/// </summary>
public class AuditInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserContext _currentUserContext;

    public AuditInterceptor(ICurrentUserContext currentUserContext)
    {
        _currentUserContext = currentUserContext;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateAuditEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        UpdateAuditEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateAuditEntities(DbContext? context)
    {
        if (context == null) return;

        var utcNow = DateTime.UtcNow;
        var currentUserId = _currentUserContext.Email 
                            ?? _currentUserContext.UserId?.ToString() 
                            ?? "SYSTEM";

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(IAuditableEntity.CreatedAt)).CurrentValue = utcNow;
                entry.Property(nameof(IAuditableEntity.CreatedBy)).CurrentValue = currentUserId;
                entry.Property(nameof(IAuditableEntity.UpdatedAt)).CurrentValue = null;
                entry.Property(nameof(IAuditableEntity.UpdatedBy)).CurrentValue = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                // Ensure CreatedAt and CreatedBy are never overwritten on update
                entry.Property(nameof(IAuditableEntity.CreatedAt)).IsModified = false;
                entry.Property(nameof(IAuditableEntity.CreatedBy)).IsModified = false;

                entry.Property(nameof(IAuditableEntity.UpdatedAt)).CurrentValue = utcNow;
                entry.Property(nameof(IAuditableEntity.UpdatedBy)).CurrentValue = currentUserId;
            }
        }
    }
}
