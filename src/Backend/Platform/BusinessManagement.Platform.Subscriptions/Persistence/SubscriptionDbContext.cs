using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Subscriptions.Persistence;

public class SubscriptionDbContext : BaseDbContext
{
    public DbSet<SubscriptionPlan> Plans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> Subscriptions => Set<TenantSubscription>();
    public DbSet<SubscriptionInvoice> Invoices => Set<SubscriptionInvoice>();

    public SubscriptionDbContext(
        DbContextOptions<SubscriptionDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("subscriptions");

        // SubscriptionPlan (Global, not tenant-scoped)
        modelBuilder.Entity<SubscriptionPlan>(b =>
        {
            b.ToTable("SubscriptionPlans");
            b.HasKey(p => p.Id);
            b.Property(p => p.Code).HasMaxLength(32).IsRequired();
            b.Property(p => p.Name).HasMaxLength(128).IsRequired();
            b.Property(p => p.Description).HasMaxLength(512);
            b.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            b.Property(p => p.MonthlyPrice).HasPrecision(18, 2);
            b.Property(p => p.AnnualPrice).HasPrecision(18, 2);
            b.Property(p => p.AllowedModulesJson).HasMaxLength(2000);

            b.HasIndex(p => p.Code).IsUnique();
        });

        // TenantSubscription
        modelBuilder.Entity<TenantSubscription>(b =>
        {
            b.ToTable("TenantSubscriptions");
            b.HasKey(s => s.Id);

            b.HasOne(s => s.Plan)
                .WithMany()
                .HasForeignKey(s => s.PlanId)
                .OnDelete(DeleteBehavior.Restrict);

            b.Property(s => s.GatewayCustomerId).HasMaxLength(128);
            b.Property(s => s.GatewaySubscriptionId).HasMaxLength(128);

            b.HasIndex(s => s.TenantId);
        });

        // SubscriptionInvoice
        modelBuilder.Entity<SubscriptionInvoice>(b =>
        {
            b.ToTable("SubscriptionInvoices");
            b.HasKey(i => i.Id);
            b.Property(i => i.InvoiceNumber).HasMaxLength(64).IsRequired();
            b.Property(i => i.Amount).HasPrecision(18, 2);
            b.Property(i => i.Currency).HasMaxLength(3).IsRequired();
            b.Property(i => i.PaymentGateway).HasMaxLength(64);
            b.Property(i => i.PaymentReference).HasMaxLength(128);

            b.HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
        });
    }
}
