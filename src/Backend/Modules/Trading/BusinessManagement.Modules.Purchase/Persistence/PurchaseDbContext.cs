using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Purchase.Persistence;

public class PurchaseDbContext : BaseDbContext
{
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<GoodsReceiptNote> GoodsReceiptNotes => Set<GoodsReceiptNote>();
    public DbSet<GoodsReceiptNoteItem> GoodsReceiptNoteItems => Set<GoodsReceiptNoteItem>();
    public DbSet<PurchaseBill> PurchaseBills => Set<PurchaseBill>();
    public DbSet<PurchaseBillItem> PurchaseBillItems => Set<PurchaseBillItem>();

    public PurchaseDbContext(
        DbContextOptions<PurchaseDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("purchase");

        // PurchaseOrder
        modelBuilder.Entity<PurchaseOrder>(b =>
        {
            b.ToTable("PurchaseOrders");
            b.HasKey(o => o.Id);
            b.Property(o => o.OrderNumber).HasMaxLength(64).IsRequired();
            b.Property(o => o.Currency).HasMaxLength(3).IsRequired();
            b.Property(o => o.SubTotal).HasPrecision(18, 2);
            b.Property(o => o.TotalTaxAmount).HasPrecision(18, 2);
            b.Property(o => o.TotalAmount).HasPrecision(18, 2);
            b.Property(o => o.Notes).HasMaxLength(512);

            b.HasMany(o => o.Items)
                .WithOne(i => i.PurchaseOrder)
                .HasForeignKey(i => i.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(o => new { o.TenantId, o.OrderNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(o => new { o.TenantId, o.SupplierId });
            b.HasIndex(o => new { o.TenantId, o.Status });
        });

        // PurchaseOrderItem
        modelBuilder.Entity<PurchaseOrderItem>(b =>
        {
            b.ToTable("PurchaseOrderItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.OrderedQty).HasPrecision(18, 4);
            b.Property(i => i.ReceivedQty).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.DiscountPercent).HasPrecision(5, 2);
            b.Property(i => i.TaxPercent).HasPrecision(5, 2);
            b.Property(i => i.LineTotalBeforeTax).HasPrecision(18, 2);
            b.Property(i => i.TaxAmount).HasPrecision(18, 2);
            b.Property(i => i.LineTotal).HasPrecision(18, 2);

            b.HasIndex(i => i.PurchaseOrderId);
            b.HasIndex(i => i.ProductId);
        });

        // GoodsReceiptNote
        modelBuilder.Entity<GoodsReceiptNote>(b =>
        {
            b.ToTable("GoodsReceiptNotes");
            b.HasKey(g => g.Id);
            b.Property(g => g.GrnNumber).HasMaxLength(64).IsRequired();
            b.Property(g => g.ChallanNumber).HasMaxLength(64);
            b.Property(g => g.VehicleNumber).HasMaxLength(32);
            b.Property(g => g.InspectedBy).HasMaxLength(128);
            b.Property(g => g.InspectionNotes).HasMaxLength(512);
            b.Property(g => g.PostedBy).HasMaxLength(128);
            b.Property(g => g.Notes).HasMaxLength(512);

            b.HasMany(g => g.Items)
                .WithOne(i => i.GoodsReceiptNote)
                .HasForeignKey(i => i.GoodsReceiptNoteId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(g => new { g.TenantId, g.GrnNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(g => new { g.TenantId, g.SupplierId });
            b.HasIndex(g => new { g.TenantId, g.PurchaseOrderId });
            b.HasIndex(g => new { g.TenantId, g.WarehouseId });
        });

        // GoodsReceiptNoteItem
        modelBuilder.Entity<GoodsReceiptNoteItem>(b =>
        {
            b.ToTable("GoodsReceiptNoteItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.ReceivedQty).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.ReceivedBags).HasPrecision(18, 4);
            b.Property(i => i.BatchNumber).HasMaxLength(64);
            b.Property(i => i.Remarks).HasMaxLength(256);

            b.HasIndex(i => i.GoodsReceiptNoteId);
            b.HasIndex(i => i.ProductId);
        });

        // PurchaseBill
        modelBuilder.Entity<PurchaseBill>(b =>
        {
            b.ToTable("PurchaseBills");
            b.HasKey(p => p.Id);
            b.Property(p => p.BillNumber).HasMaxLength(64).IsRequired();
            b.Property(p => p.SupplierInvoiceNumber).HasMaxLength(64).IsRequired();
            b.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            b.Property(p => p.SubTotal).HasPrecision(18, 2);
            b.Property(p => p.CgstAmount).HasPrecision(18, 2);
            b.Property(p => p.SgstAmount).HasPrecision(18, 2);
            b.Property(p => p.IgstAmount).HasPrecision(18, 2);
            b.Property(p => p.TotalTaxAmount).HasPrecision(18, 2);
            b.Property(p => p.TotalAmount).HasPrecision(18, 2);
            b.Property(p => p.PaidAmount).HasPrecision(18, 2);
            b.Property(p => p.BalanceDue).HasPrecision(18, 2);
            b.Property(p => p.PostedBy).HasMaxLength(128);
            b.Property(p => p.Notes).HasMaxLength(512);

            b.HasMany(p => p.Items)
                .WithOne(i => i.PurchaseBill)
                .HasForeignKey(i => i.PurchaseBillId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(p => new { p.TenantId, p.BillNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            // Duplicate protection for physical supplier invoice number within tenant
            b.HasIndex(p => new { p.TenantId, p.SupplierId, p.SupplierInvoiceNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.GoodsReceiptNoteId });
            b.HasIndex(p => new { p.TenantId, p.Status });
        });

        // PurchaseBillItem
        modelBuilder.Entity<PurchaseBillItem>(b =>
        {
            b.ToTable("PurchaseBillItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.Quantity).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.DiscountPercent).HasPrecision(5, 2);
            b.Property(i => i.TaxPercent).HasPrecision(5, 2);
            b.Property(i => i.LineTotalBeforeTax).HasPrecision(18, 2);
            b.Property(i => i.CgstAmount).HasPrecision(18, 2);
            b.Property(i => i.SgstAmount).HasPrecision(18, 2);
            b.Property(i => i.IgstAmount).HasPrecision(18, 2);
            b.Property(i => i.TotalTaxAmount).HasPrecision(18, 2);
            b.Property(i => i.LineTotal).HasPrecision(18, 2);

            b.HasIndex(i => i.PurchaseBillId);
            b.HasIndex(i => i.ProductId);
        });
    }
}
