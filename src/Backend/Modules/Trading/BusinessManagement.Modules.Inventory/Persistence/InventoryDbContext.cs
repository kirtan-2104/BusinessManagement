using BusinessManagement.Modules.Inventory.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Inventory.Persistence;

public class InventoryDbContext : BaseDbContext
{
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<WarehouseTransfer> WarehouseTransfers => Set<WarehouseTransfer>();
    public DbSet<WarehouseTransferItem> WarehouseTransferItems => Set<WarehouseTransferItem>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentItem> StockAdjustmentItems => Set<StockAdjustmentItem>();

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

        // Stock Movements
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

        // Warehouse Transfers
        modelBuilder.Entity<WarehouseTransfer>(b =>
        {
            b.ToTable("WarehouseTransfers");
            b.HasKey(t => t.Id);
            b.Property(t => t.TransferNumber).HasMaxLength(64).IsRequired();
            b.Property(t => t.Notes).HasMaxLength(512);

            b.HasMany(t => t.Items)
                .WithOne(i => i.WarehouseTransfer)
                .HasForeignKey(i => i.WarehouseTransferId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(t => new { t.TenantId, t.TransferNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(t => new { t.TenantId, t.SourceWarehouseId });
            b.HasIndex(t => new { t.TenantId, t.DestinationWarehouseId });
            b.HasIndex(t => new { t.TenantId, t.TransferDate });
        });

        // Warehouse Transfer Items
        modelBuilder.Entity<WarehouseTransferItem>(b =>
        {
            b.ToTable("WarehouseTransferItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.Quantity).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.SecondaryQuantity).HasPrecision(18, 4);
            b.Property(i => i.SecondaryUnitCode).HasMaxLength(16);
            b.Property(i => i.BatchNumber).HasMaxLength(64);

            b.HasIndex(i => i.WarehouseTransferId);
            b.HasIndex(i => i.ProductId);
        });

        // Stock Adjustments
        modelBuilder.Entity<StockAdjustment>(b =>
        {
            b.ToTable("StockAdjustments");
            b.HasKey(a => a.Id);
            b.Property(a => a.AdjustmentNumber).HasMaxLength(64).IsRequired();
            b.Property(a => a.ReasonDetails).HasMaxLength(256);
            b.Property(a => a.Notes).HasMaxLength(512);

            b.HasMany(a => a.Items)
                .WithOne(i => i.StockAdjustment)
                .HasForeignKey(i => i.StockAdjustmentId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(a => new { a.TenantId, a.AdjustmentNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(a => new { a.TenantId, a.WarehouseId });
            b.HasIndex(a => new { a.TenantId, a.AdjustmentDate });
        });

        // Stock Adjustment Items
        modelBuilder.Entity<StockAdjustmentItem>(b =>
        {
            b.ToTable("StockAdjustmentItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.QuantityChange).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.SecondaryQuantityChange).HasPrecision(18, 4);
            b.Property(i => i.SecondaryUnitCode).HasMaxLength(16);
            b.Property(i => i.BatchNumber).HasMaxLength(64);
            b.Property(i => i.UnitCost).HasPrecision(18, 2);
            b.Property(i => i.LineNotes).HasMaxLength(256);

            b.HasIndex(i => i.StockAdjustmentId);
            b.HasIndex(i => i.ProductId);
        });
    }
}
