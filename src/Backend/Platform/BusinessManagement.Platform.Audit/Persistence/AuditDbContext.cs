using BusinessManagement.Platform.Audit.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Audit.Persistence;

public class AuditDbContext : BaseDbContext
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public AuditDbContext(
        DbContextOptions<AuditDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("audit");

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.ToTable("AuditLogs");
            b.HasKey(a => a.Id);
            b.Property(a => a.Action).HasMaxLength(32).IsRequired();
            b.Property(a => a.EntityName).HasMaxLength(64).IsRequired();
            b.Property(a => a.EntityId).HasMaxLength(64).IsRequired();
            b.Property(a => a.UserEmail).HasMaxLength(256);
            b.Property(a => a.IpAddress).HasMaxLength(64);
            b.Property(a => a.OldValuesJson).HasColumnType("nvarchar(max)");
            b.Property(a => a.NewValuesJson).HasColumnType("nvarchar(max)");

            b.HasIndex(a => new { a.TenantId, a.TimestampUtc });
            b.HasIndex(a => new { a.TenantId, a.EntityName, a.EntityId });
        });
    }
}
