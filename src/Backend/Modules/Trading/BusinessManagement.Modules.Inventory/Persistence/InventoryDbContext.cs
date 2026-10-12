using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Inventory.Persistence;

public class InventoryDbContext : BaseDbContext
{
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public InventoryDbContext(
        DbContextOptions<InventoryDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("inventory");

        modelBuilder.Entity<StockMovement>(b =>
        {
            b.ToTable("StockMovements");
            b.HasKey(m => m.Id);
            b.Property(m => m.Quantity).HasPrecision(18, 4);
            b.Property(m => m.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(m => m.SecondaryQuantity).HasPrecision(18, 4);
            b.Property(m => m.SecondaryUnitCode).HasMaxLength(16);
            b.Property(m => m.BatchNumber).HasMaxLength(64);
            b.Property(m => m.ReferenceType).HasMaxLength(64).IsRequired();
            b.Property(m => m.ReferenceNumber).HasMaxLength(64).IsRequired();
            b.Property(m => m.UnitCost).HasPrecision(18, 2);
            b.Property(m => m.Notes).HasMaxLength(512);

            b.HasIndex(m => new { m.TenantId, m.WarehouseId, m.ProductId });
            b.HasIndex(m => new { m.TenantId, m.ReferenceType, m.ReferenceId });
            b.HasIndex(m => new { m.TenantId, m.MovementDate });
        });
    }
}
