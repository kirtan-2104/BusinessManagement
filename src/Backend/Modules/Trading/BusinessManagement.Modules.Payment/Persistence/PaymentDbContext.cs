using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payment.Persistence;

public class PaymentDbContext : BaseDbContext
{
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<CustomerReceipt> CustomerReceipts => Set<CustomerReceipt>();
    public DbSet<CustomerReceiptAllocation> CustomerReceiptAllocations => Set<CustomerReceiptAllocation>();

    public PaymentDbContext(
        DbContextOptions<PaymentDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("payment");

        modelBuilder.Entity<SupplierPayment>(b =>
        {
            b.ToTable("SupplierPayments");
            b.HasKey(p => p.Id);
            b.Property(p => p.PaymentNumber).HasMaxLength(64).IsRequired();
            b.Property(p => p.Amount).HasPrecision(18, 2);
            b.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            b.Property(p => p.ReferenceNumber).HasMaxLength(128);
            b.Property(p => p.Notes).HasMaxLength(512);

            b.HasMany(p => p.Allocations)
                .WithOne(a => a.SupplierPayment)
                .HasForeignKey(a => a.SupplierPaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(p => new { p.TenantId, p.PaymentNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.SupplierId });
            b.HasIndex(p => new { p.TenantId, p.PaymentDate });
        });

        modelBuilder.Entity<PaymentAllocation>(b =>
        {
            b.ToTable("PaymentAllocations");
            b.HasKey(a => a.Id);
            b.Property(a => a.AllocatedAmount).HasPrecision(18, 2);

            b.HasIndex(a => new { a.TenantId, a.SupplierPaymentId });
            b.HasIndex(a => new { a.TenantId, a.PurchaseBillId });
        });

        modelBuilder.Entity<CustomerReceipt>(b =>
        {
            b.ToTable("CustomerReceipts");
            b.HasKey(p => p.Id);
            b.Property(p => p.ReceiptNumber).HasMaxLength(64).IsRequired();
            b.Property(p => p.Amount).HasPrecision(18, 2);
            b.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            b.Property(p => p.ReferenceNumber).HasMaxLength(128);
            b.Property(p => p.Notes).HasMaxLength(512);
            b.Property(p => p.ReversalReason).HasMaxLength(256);
            b.Property(p => p.ReversedBy).HasMaxLength(128);

            b.HasMany(p => p.Allocations)
                .WithOne(a => a.CustomerReceipt)
                .HasForeignKey(a => a.CustomerReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(p => new { p.TenantId, p.ReceiptNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.CustomerId });
            b.HasIndex(p => new { p.TenantId, p.ReceiptDate });
        });

        modelBuilder.Entity<CustomerReceiptAllocation>(b =>
        {
            b.ToTable("CustomerReceiptAllocations");
            b.HasKey(a => a.Id);
            b.Property(a => a.AllocatedAmount).HasPrecision(18, 2);

            b.HasIndex(a => new { a.TenantId, a.CustomerReceiptId });
            b.HasIndex(a => new { a.TenantId, a.SalesInvoiceId });
        });
    }
}
