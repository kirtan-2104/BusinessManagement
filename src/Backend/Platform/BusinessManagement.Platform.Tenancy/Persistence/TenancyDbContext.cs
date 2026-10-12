using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Tenancy.Persistence;

public class TenancyDbContext : BaseDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

    public TenancyDbContext(
        DbContextOptions<TenancyDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("platform");

        // Tenant Configuration
        modelBuilder.Entity<Tenant>(b =>
        {
            b.ToTable("Tenants");
            b.HasKey(t => t.Id);
            b.Property(t => t.Code).HasMaxLength(32).IsRequired();
            b.Property(t => t.Name).HasMaxLength(256).IsRequired();
            b.Property(t => t.BaseCurrencyCode).HasMaxLength(3).IsRequired();
            b.Property(t => t.ActiveModulesJson).HasColumnType("nvarchar(max)");

            b.HasIndex(t => t.Code)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        // Branch Configuration
        modelBuilder.Entity<Branch>(b =>
        {
            b.ToTable("Branches");
            b.HasKey(br => br.Id);
            b.Property(br => br.Code).HasMaxLength(32).IsRequired();
            b.Property(br => br.Name).HasMaxLength(256).IsRequired();
            b.Property(br => br.GstNumber).HasMaxLength(15);
            b.Property(br => br.StateCode).HasMaxLength(2);
            b.Property(br => br.Country).HasMaxLength(3).IsRequired();

            b.HasOne(br => br.Tenant)
                .WithMany(t => t.Branches)
                .HasForeignKey(br => br.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(br => new { br.TenantId, br.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        // Warehouse Configuration
        modelBuilder.Entity<Warehouse>(b =>
        {
            b.ToTable("Warehouses");
            b.HasKey(w => w.Id);
            b.Property(w => w.Code).HasMaxLength(32).IsRequired();
            b.Property(w => w.Name).HasMaxLength(256).IsRequired();

            b.HasOne(w => w.Branch)
                .WithMany(br => br.Warehouses)
                .HasForeignKey(w => w.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(w => new { w.TenantId, w.BranchId, w.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        // ExchangeRate Configuration
        modelBuilder.Entity<ExchangeRate>(b =>
        {
            b.ToTable("ExchangeRates");
            b.HasKey(er => er.Id);
            b.Property(er => er.FromCurrency).HasMaxLength(3).IsRequired();
            b.Property(er => er.ToCurrency).HasMaxLength(3).IsRequired();
            b.Property(er => er.Rate).HasPrecision(18, 6).IsRequired();

            b.HasIndex(er => new { er.TenantId, er.FromCurrency, er.ToCurrency, er.EffectiveDate })
                .IsUnique();
        });
    }
}
