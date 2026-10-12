using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BusinessManagement.SharedKernel.Infrastructure.Persistence;

/// <summary>
/// EF Core interceptor that intercepts Delete operations on ISoftDeletable entities,
/// converting hard deletes into soft-deletes (IsDeleted = true, DeletedAt = UtcNow).
/// </summary>
public class SoftDeleteInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserContext _currentUserContext;

    public SoftDeleteInterceptor(ICurrentUserContext currentUserContext)
    {
        _currentUserContext = currentUserContext;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplySoftDeletes(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplySoftDeletes(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplySoftDeletes(DbContext? context)
    {
        if (context == null) return;

        var utcNow = DateTime.UtcNow;
        var currentUserId = _currentUserContext.Email 
                            ?? _currentUserContext.UserId?.ToString() 
                            ?? "SYSTEM";

        foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Property(nameof(ISoftDeletable.IsDeleted)).CurrentValue = true;
                entry.Property(nameof(ISoftDeletable.DeletedAt)).CurrentValue = utcNow;
                entry.Property(nameof(ISoftDeletable.DeletedBy)).CurrentValue = currentUserId;
            }
        }
    }
}
