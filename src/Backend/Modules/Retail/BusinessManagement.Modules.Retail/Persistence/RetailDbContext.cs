using BusinessManagement.Modules.Retail.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Retail.Persistence;

public class RetailDbContext : BaseDbContext
{
    public DbSet<PosRegister> PosRegisters => Set<PosRegister>();
    public DbSet<PosShift> PosShifts => Set<PosShift>();
    public DbSet<PosTransaction> PosTransactions => Set<PosTransaction>();
    public DbSet<PosTransactionItem> PosTransactionItems => Set<PosTransactionItem>();
    public DbSet<PosPayment> PosPayments => Set<PosPayment>();
    public DbSet<CustomerLoyalty> CustomerLoyalties => Set<CustomerLoyalty>();
    public DbSet<PosPromotion> PosPromotions => Set<PosPromotion>();

    public RetailDbContext(
        DbContextOptions<RetailDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("retail");

        // PosRegister
        modelBuilder.Entity<PosRegister>(b =>
        {
            b.ToTable("PosRegisters");
            b.HasKey(r => r.Id);
            b.Property(r => r.RegisterCode).HasMaxLength(32).IsRequired();
            b.Property(r => r.Name).HasMaxLength(128).IsRequired();
            b.Property(r => r.CreatedBy).HasMaxLength(128);
            b.Property(r => r.UpdatedBy).HasMaxLength(128);

            b.HasIndex(r => new { r.TenantId, r.BranchId, r.RegisterCode }).IsUnique();
        });

        // PosShift
        modelBuilder.Entity<PosShift>(b =>
        {
            b.ToTable("PosShifts");
            b.HasKey(s => s.Id);
            b.Property(s => s.CashierUserId).HasMaxLength(128).IsRequired();
            b.Property(s => s.CashierName).HasMaxLength(128).IsRequired();
            b.Property(s => s.OpeningCash).HasPrecision(18, 2);
            b.Property(s => s.ClosingCash).HasPrecision(18, 2);
            b.Property(s => s.ExpectedClosingCash).HasPrecision(18, 2);
            b.Property(s => s.TotalSalesAmount).HasPrecision(18, 2);
            b.Property(s => s.TotalCashPayments).HasPrecision(18, 2);
            b.Property(s => s.TotalCardPayments).HasPrecision(18, 2);
            b.Property(s => s.TotalUpiPayments).HasPrecision(18, 2);
            b.Property(s => s.TotalLoyaltyRedeemed).HasPrecision(18, 2);
            b.Property(s => s.TotalStoreCreditPayments).HasPrecision(18, 2);
            b.Property(s => s.Notes).HasMaxLength(512);

            b.HasOne(s => s.Register)
                .WithMany()
                .HasForeignKey(s => s.RegisterId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(s => new { s.TenantId, s.RegisterId, s.Status });
        });

        // PosTransaction
        modelBuilder.Entity<PosTransaction>(b =>
        {
            b.ToTable("PosTransactions");
            b.HasKey(t => t.Id);
            b.Property(t => t.ReceiptNumber).HasMaxLength(64).IsRequired();
            b.Property(t => t.CustomerName).HasMaxLength(128).IsRequired();
            b.Property(t => t.CustomerPhone).HasMaxLength(32);
            b.Property(t => t.SubTotal).HasPrecision(18, 2);
            b.Property(t => t.DiscountAmount).HasPrecision(18, 2);
            b.Property(t => t.TaxAmount).HasPrecision(18, 2);
            b.Property(t => t.GrandTotal).HasPrecision(18, 2);
            b.Property(t => t.RoundedAdjustment).HasPrecision(18, 2);
            b.Property(t => t.Notes).HasMaxLength(512);

            b.HasOne(t => t.Register)
                .WithMany()
                .HasForeignKey(t => t.RegisterId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(t => t.Shift)
                .WithMany()
                .HasForeignKey(t => t.ShiftId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasMany(t => t.Items)
                .WithOne(i => i.Transaction)
                .HasForeignKey(i => i.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(t => t.Payments)
                .WithOne(p => p.Transaction)
                .HasForeignKey(p => p.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(t => new { t.TenantId, t.ReceiptNumber }).IsUnique();
            b.HasIndex(t => new { t.TenantId, t.TransactionDate });
            b.HasIndex(t => new { t.TenantId, t.ShiftId });
        });

        // PosTransactionItem
        modelBuilder.Entity<PosTransactionItem>(b =>
        {
            b.ToTable("PosTransactionItems");
            b.HasKey(i => i.Id);
            b.Property(i => i.ProductCode).HasMaxLength(64).IsRequired();
            b.Property(i => i.ProductName).HasMaxLength(256).IsRequired();
            b.Property(i => i.Barcode).HasMaxLength(64);
            b.Property(i => i.UnitCode).HasMaxLength(16).IsRequired();
            b.Property(i => i.UnitPrice).HasPrecision(18, 2);
            b.Property(i => i.Quantity).HasPrecision(18, 4);
            b.Property(i => i.DiscountAmount).HasPrecision(18, 2);
            b.Property(i => i.TaxRate).HasPrecision(8, 2);
            b.Property(i => i.TaxAmount).HasPrecision(18, 2);
            b.Property(i => i.TotalPrice).HasPrecision(18, 2);

            b.HasIndex(i => new { i.TenantId, i.Barcode });
            b.HasIndex(i => new { i.TenantId, i.ProductId });
        });

        // PosPayment
        modelBuilder.Entity<PosPayment>(b =>
        {
            b.ToTable("PosPayments");
            b.HasKey(p => p.Id);
            b.Property(p => p.Amount).HasPrecision(18, 2);
            b.Property(p => p.ReferenceNumber).HasMaxLength(128);

            b.HasIndex(p => new { p.TenantId, p.PaymentMethod });
        });

        // CustomerLoyalty
        modelBuilder.Entity<CustomerLoyalty>(b =>
        {
            b.ToTable("CustomerLoyalties");
            b.HasKey(l => l.Id);
            b.Property(l => l.CustomerName).HasMaxLength(128).IsRequired();
            b.Property(l => l.PhoneNumber).HasMaxLength(32).IsRequired();
            b.Property(l => l.PointsBalance).HasPrecision(18, 2);
            b.Property(l => l.LifetimePointsEarned).HasPrecision(18, 2);
            b.Property(l => l.LifetimePointsRedeemed).HasPrecision(18, 2);

            b.HasIndex(l => new { l.TenantId, l.CustomerId }).IsUnique();
            b.HasIndex(l => new { l.TenantId, l.PhoneNumber });
        });

        // PosPromotion
        modelBuilder.Entity<PosPromotion>(b =>
        {
            b.ToTable("PosPromotions");
            b.HasKey(p => p.Id);
            b.Property(p => p.PromoCode).HasMaxLength(64).IsRequired();
            b.Property(p => p.Title).HasMaxLength(128).IsRequired();
            b.Property(p => p.DiscountValue).HasPrecision(18, 2);
            b.Property(p => p.MinimumSpend).HasPrecision(18, 2);

            b.HasIndex(p => new { p.TenantId, p.PromoCode }).IsUnique();
            b.HasIndex(p => new { p.TenantId, p.IsActive, p.StartDate, p.EndDate });
        });
    }
}
