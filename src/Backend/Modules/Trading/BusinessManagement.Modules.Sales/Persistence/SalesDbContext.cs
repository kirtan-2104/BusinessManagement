using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Sales.Persistence;

public class SalesDbContext : BaseDbContext
{
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
    public DbSet<DeliveryNote> DeliveryNotes => Set<DeliveryNote>();
    public DbSet<DeliveryNoteItem> DeliveryNoteItems => Set<DeliveryNoteItem>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<SalesInvoiceItem> SalesInvoiceItems => Set<SalesInvoiceItem>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnItem> SalesReturnItems => Set<SalesReturnItem>();

    public SalesDbContext(
        DbContextOptions<SalesDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("sales");

        // SalesOrder
        modelBuilder.Entity<SalesOrder>(b =>
        {
            b.ToTable("SalesOrders");
            b.HasKey(o => o.Id);
            b.Property(o => o.OrderNumber).HasMaxLength(64).IsRequired();
            b.Property(o => o.Currency).HasMaxLength(3).IsRequired();
            b.Property(o => o.SubTotal).HasPrecision(18, 2);
            b.Property(o => o.TotalTaxAmount).HasPrecision(18, 2);
            b.Property(o => o.TotalAmount).HasPrecision(18, 2);
            b.Property(o => o.Notes).HasMaxLength(512);
            b.Property(o => o.CancellationReason).HasMaxLength(256);

            b.HasMany(o => o.Items)
                .WithOne(i => i.SalesOrder)
                .HasForeignKey(i => i.SalesOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(o => new { o.TenantId, o.OrderNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(o => new { o.TenantId, o.CustomerId });
            b.HasIndex(o => new { o.TenantId, o.Status });
        });

        // SalesOrderItem
        modelBuilder.Entity<SalesOrderItem>(b =>
        {
            b.ToTable("SalesOrderItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.OrderedQty).HasPrecision(18, 4);
            b.Property(i => i.DeliveredQty).HasPrecision(18, 4);
            b.Property(i => i.InvoicedQty).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.SecondaryQty).HasPrecision(18, 4);
            b.Property(i => i.SecondaryUnitCode).HasMaxLength(16);
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.DiscountPercent).HasPrecision(5, 2);
            b.Property(i => i.TaxPercent).HasPrecision(5, 2);
            b.Property(i => i.LineTotalBeforeTax).HasPrecision(18, 2);
            b.Property(i => i.TaxAmount).HasPrecision(18, 2);
            b.Property(i => i.LineTotal).HasPrecision(18, 2);

            b.HasIndex(i => i.SalesOrderId);
            b.HasIndex(i => i.ProductId);
        });

        // DeliveryNote
        modelBuilder.Entity<DeliveryNote>(b =>
        {
            b.ToTable("DeliveryNotes");
            b.HasKey(d => d.Id);
            b.Property(d => d.DeliveryNumber).HasMaxLength(64).IsRequired();
            b.Property(d => d.VehicleNumber).HasMaxLength(32);
            b.Property(d => d.TransporterName).HasMaxLength(128);
            b.Property(d => d.DispatchedBy).HasMaxLength(128);
            b.Property(d => d.Notes).HasMaxLength(512);

            b.HasMany(d => d.Items)
                .WithOne(i => i.DeliveryNote)
                .HasForeignKey(i => i.DeliveryNoteId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(d => new { d.TenantId, d.DeliveryNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(d => new { d.TenantId, d.CustomerId });
            b.HasIndex(d => new { d.TenantId, d.WarehouseId });
            b.HasIndex(d => new { d.TenantId, d.SalesOrderId });
            b.HasIndex(d => new { d.TenantId, d.Status });
        });

        // DeliveryNoteItem
        modelBuilder.Entity<DeliveryNoteItem>(b =>
        {
            b.ToTable("DeliveryNoteItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.DispatchedQty).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.SecondaryQty).HasPrecision(18, 4);
            b.Property(i => i.SecondaryUnitCode).HasMaxLength(16);
            b.Property(i => i.BatchNumber).HasMaxLength(64);

            b.HasIndex(i => i.DeliveryNoteId);
            b.HasIndex(i => i.ProductId);
        });

        // SalesInvoice
        modelBuilder.Entity<SalesInvoice>(b =>
        {
            b.ToTable("SalesInvoices");
            b.HasKey(inv => inv.Id);
            b.Property(inv => inv.InvoiceNumber).HasMaxLength(64).IsRequired();
            b.Property(inv => inv.Currency).HasMaxLength(3).IsRequired();
            b.Property(inv => inv.PlaceOfSupplyStateCode).HasMaxLength(16).IsRequired();
            b.Property(inv => inv.CustomerGstNumber).HasMaxLength(32);
            b.Property(inv => inv.SubTotal).HasPrecision(18, 2);
            b.Property(inv => inv.CgstAmount).HasPrecision(18, 2);
            b.Property(inv => inv.SgstAmount).HasPrecision(18, 2);
            b.Property(inv => inv.IgstAmount).HasPrecision(18, 2);
            b.Property(inv => inv.TotalTaxAmount).HasPrecision(18, 2);
            b.Property(inv => inv.TotalAmount).HasPrecision(18, 2);
            b.Property(inv => inv.PaidAmount).HasPrecision(18, 2);
            b.Property(inv => inv.OutstandingBalance).HasPrecision(18, 2);
            b.Property(inv => inv.PostedBy).HasMaxLength(128);
            b.Property(inv => inv.Notes).HasMaxLength(512);
            b.Property(inv => inv.CancellationReason).HasMaxLength(256);

            b.HasMany(inv => inv.Items)
                .WithOne(i => i.SalesInvoice)
                .HasForeignKey(i => i.SalesInvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(inv => new { inv.TenantId, inv.InvoiceNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(inv => new { inv.TenantId, inv.CustomerId });
            b.HasIndex(inv => new { inv.TenantId, inv.SalesOrderId });
            b.HasIndex(inv => new { inv.TenantId, inv.DeliveryNoteId });
            b.HasIndex(inv => new { inv.TenantId, inv.Status });
        });

        // SalesInvoiceItem
        modelBuilder.Entity<SalesInvoiceItem>(b =>
        {
            b.ToTable("SalesInvoiceItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.Quantity).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.SecondaryQuantity).HasPrecision(18, 4);
            b.Property(i => i.SecondaryUnitCode).HasMaxLength(16);
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.DiscountPercent).HasPrecision(5, 2);
            b.Property(i => i.TaxPercent).HasPrecision(5, 2);
            b.Property(i => i.HsnCode).HasMaxLength(32);
            b.Property(i => i.TaxableAmount).HasPrecision(18, 2);
            b.Property(i => i.CgstRate).HasPrecision(5, 2);
            b.Property(i => i.CgstAmount).HasPrecision(18, 2);
            b.Property(i => i.SgstRate).HasPrecision(5, 2);
            b.Property(i => i.SgstAmount).HasPrecision(18, 2);
            b.Property(i => i.IgstRate).HasPrecision(5, 2);
            b.Property(i => i.IgstAmount).HasPrecision(18, 2);
            b.Property(i => i.LineTotal).HasPrecision(18, 2);

            b.HasIndex(i => i.SalesInvoiceId);
            b.HasIndex(i => i.ProductId);
        });

        // SalesReturn
        modelBuilder.Entity<SalesReturn>(b =>
        {
            b.ToTable("SalesReturns");
            b.HasKey(r => r.Id);
            b.Property(r => r.ReturnNumber).HasMaxLength(64).IsRequired();
            b.Property(r => r.Reason).HasMaxLength(256).IsRequired();
            b.Property(r => r.Notes).HasMaxLength(512);
            b.Property(r => r.SubTotal).HasPrecision(18, 2);
            b.Property(r => r.TotalTaxAmount).HasPrecision(18, 2);
            b.Property(r => r.TotalCreditAmount).HasPrecision(18, 2);

            b.HasMany(r => r.Items)
                .WithOne(i => i.SalesReturn)
                .HasForeignKey(i => i.SalesReturnId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(r => new { r.TenantId, r.ReturnNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(r => new { r.TenantId, r.CustomerId });
            b.HasIndex(r => new { r.TenantId, r.WarehouseId });
            b.HasIndex(r => new { r.TenantId, r.SalesInvoiceId });
            b.HasIndex(r => new { r.TenantId, r.Status });
        });

        // SalesReturnItem
        modelBuilder.Entity<SalesReturnItem>(b =>
        {
            b.ToTable("SalesReturnItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.ReturnQty).HasPrecision(18, 4);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.SecondaryQty).HasPrecision(18, 4);
            b.Property(i => i.SecondaryUnitCode).HasMaxLength(16);
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.TaxPercent).HasPrecision(5, 2);
            b.Property(i => i.CreditAmount).HasPrecision(18, 2);
            b.Property(i => i.BatchNumber).HasMaxLength(64);

            b.HasIndex(i => i.SalesReturnId);
            b.HasIndex(i => i.ProductId);
        });
    }
}
