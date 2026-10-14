using BusinessManagement.Modules.Manufacturing.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Manufacturing.Persistence;

public class ManufacturingDbContext : BaseDbContext
{
    public DbSet<BillOfMaterials> BillOfMaterials => Set<BillOfMaterials>();
    public DbSet<BomItem> BomItems => Set<BomItem>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<ProductionIssue> ProductionIssues => Set<ProductionIssue>();
    public DbSet<ProductionIssueItem> ProductionIssueItems => Set<ProductionIssueItem>();
    public DbSet<ProductionReceipt> ProductionReceipts => Set<ProductionReceipt>();

    public ManufacturingDbContext(
        DbContextOptions<ManufacturingDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("manufacturing");

        // BillOfMaterials
        modelBuilder.Entity<BillOfMaterials>(b =>
        {
            b.ToTable("BillOfMaterials");
            b.HasKey(m => m.Id);
            b.Property(m => m.BomCode).HasMaxLength(64).IsRequired();
            b.Property(m => m.Name).HasMaxLength(128).IsRequired();
            b.Property(m => m.FinishedGoodProductCode).HasMaxLength(64).IsRequired();
            b.Property(m => m.FinishedGoodProductName).HasMaxLength(256).IsRequired();
            b.Property(m => m.OutputQuantity).HasPrecision(18, 4);
            b.Property(m => m.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(m => m.LaborCostPerBatch).HasPrecision(18, 2);
            b.Property(m => m.OverheadCostPerBatch).HasPrecision(18, 2);
            b.Property(m => m.Notes).HasMaxLength(512);

            b.HasMany(m => m.Items)
                .WithOne(i => i.BillOfMaterials)
                .HasForeignKey(i => i.BomId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(m => new { m.TenantId, m.BomCode }).IsUnique();
            b.HasIndex(m => new { m.TenantId, m.FinishedGoodProductId });
        });

        // BomItem
        modelBuilder.Entity<BomItem>(b =>
        {
            b.ToTable("BomItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.RawMaterialProductCode).HasMaxLength(64).IsRequired();
            b.Property(i => i.RawMaterialProductName).HasMaxLength(256).IsRequired();
            b.Property(i => i.QuantityPerBatch).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.ScrapPercent).HasPrecision(8, 2);
            b.Property(i => i.EstimatedUnitCost).HasPrecision(18, 2);

            b.HasIndex(i => new { i.TenantId, i.RawMaterialProductId });
        });

        // ProductionOrder
        modelBuilder.Entity<ProductionOrder>(b =>
        {
            b.ToTable("ProductionOrders");
            b.HasKey(o => o.Id);
            b.Property(o => o.OrderNumber).HasMaxLength(64).IsRequired();
            b.Property(o => o.FinishedGoodProductCode).HasMaxLength(64).IsRequired();
            b.Property(o => o.FinishedGoodProductName).HasMaxLength(256).IsRequired();
            b.Property(o => o.PlannedQuantity).HasPrecision(18, 4);
            b.Property(o => o.CompletedQuantity).HasPrecision(18, 4);
            b.Property(o => o.ScrappedQuantity).HasPrecision(18, 4);
            b.Property(o => o.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(o => o.Notes).HasMaxLength(512);

            b.HasOne(o => o.BillOfMaterials)
                .WithMany()
                .HasForeignKey(o => o.BomId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(o => new { o.TenantId, o.OrderNumber }).IsUnique();
            b.HasIndex(o => new { o.TenantId, o.Status });
            b.HasIndex(o => new { o.TenantId, o.ScheduledStartDate });
        });

        // ProductionIssue
        modelBuilder.Entity<ProductionIssue>(b =>
        {
            b.ToTable("ProductionIssues");
            b.HasKey(i => i.Id);
            b.Property(i => i.IssueNumber).HasMaxLength(64).IsRequired();
            b.Property(i => i.Notes).HasMaxLength(512);

            b.HasOne(i => i.ProductionOrder)
                .WithMany()
                .HasForeignKey(i => i.ProductionOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(i => i.Items)
                .WithOne(it => it.ProductionIssue)
                .HasForeignKey(it => it.IssueId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(i => new { i.TenantId, i.IssueNumber }).IsUnique();
            b.HasIndex(i => new { i.TenantId, i.ProductionOrderId });
        });

        // ProductionIssueItem
        modelBuilder.Entity<ProductionIssueItem>(b =>
        {
            b.ToTable("ProductionIssueItems");
            b.HasKey(it => it.Id);
            b.Property(it => it.RawMaterialProductCode).HasMaxLength(64).IsRequired();
            b.Property(it => it.RawMaterialProductName).HasMaxLength(256).IsRequired();
            b.Property(it => it.QuantityIssued).HasPrecision(18, 4);
            b.Property(it => it.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(it => it.UnitCost).HasPrecision(18, 2);

            b.HasIndex(it => new { it.TenantId, it.RawMaterialProductId });
        });

        // ProductionReceipt
        modelBuilder.Entity<ProductionReceipt>(b =>
        {
            b.ToTable("ProductionReceipts");
            b.HasKey(r => r.Id);
            b.Property(r => r.ReceiptNumber).HasMaxLength(64).IsRequired();
            b.Property(r => r.FinishedGoodProductCode).HasMaxLength(64).IsRequired();
            b.Property(r => r.FinishedGoodProductName).HasMaxLength(256).IsRequired();
            b.Property(r => r.QuantityProduced).HasPrecision(18, 4);
            b.Property(r => r.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(r => r.UnitCost).HasPrecision(18, 2);
            b.Property(r => r.BatchNumber).HasMaxLength(64);
            b.Property(r => r.Notes).HasMaxLength(512);

            b.HasOne(r => r.ProductionOrder)
                .WithMany()
                .HasForeignKey(r => r.ProductionOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(r => new { r.TenantId, r.ReceiptNumber }).IsUnique();
            b.HasIndex(r => new { r.TenantId, r.ProductionOrderId });
        });
    }
}
