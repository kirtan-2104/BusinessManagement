using BusinessManagement.Platform.Notifications.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Notifications.Persistence;

public class NotificationsDbContext : BaseDbContext
{
    public DbSet<InAppNotification> Notifications => Set<InAppNotification>();

    public NotificationsDbContext(
        DbContextOptions<NotificationsDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("notifications");

        modelBuilder.Entity<InAppNotification>(b =>
        {
            b.ToTable("InAppNotifications");
            b.HasKey(n => n.Id);
            b.Property(n => n.Title).HasMaxLength(256).IsRequired();
            b.Property(n => n.Message).HasMaxLength(2000).IsRequired();
            b.Property(n => n.LinkUrl).HasMaxLength(512);

            b.HasIndex(n => new { n.TenantId, n.UserId, n.IsRead, n.CreatedAtUtc });
        });
    }
}
