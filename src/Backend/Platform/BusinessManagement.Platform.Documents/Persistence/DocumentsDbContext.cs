using BusinessManagement.Platform.Documents.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Documents.Persistence;

public class DocumentsDbContext : BaseDbContext
{
    public DbSet<DocumentAttachment> DocumentAttachments => Set<DocumentAttachment>();

    public DocumentsDbContext(
        DbContextOptions<DocumentsDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("documents");

        modelBuilder.Entity<DocumentAttachment>(b =>
        {
            b.ToTable("DocumentAttachments");
            b.HasKey(d => d.Id);
            b.Property(d => d.EntityName).HasMaxLength(64).IsRequired();
            b.Property(d => d.EntityId).HasMaxLength(64).IsRequired();
            b.Property(d => d.FileName).HasMaxLength(256).IsRequired();
            b.Property(d => d.ContentType).HasMaxLength(128).IsRequired();
            b.Property(d => d.StoragePath).HasMaxLength(512).IsRequired();

            b.HasIndex(d => new { d.TenantId, d.EntityName, d.EntityId });
        });
    }
}
