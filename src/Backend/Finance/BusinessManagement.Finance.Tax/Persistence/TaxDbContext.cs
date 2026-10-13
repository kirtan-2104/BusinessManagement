using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Tax.Persistence;

public class TaxDbContext : BaseDbContext
{
    public DbSet<TenantTaxConfiguration> TenantTaxConfigurations => Set<TenantTaxConfiguration>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    public DbSet<HsnSacCode> HsnSacCodes => Set<HsnSacCode>();
    public DbSet<TaxExemptionReason> TaxExemptionReasons => Set<TaxExemptionReason>();
    public DbSet<TaxRule> TaxRules => Set<TaxRule>();

    public TaxDbContext(
        DbContextOptions<TaxDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("tax");

        modelBuilder.Entity<TenantTaxConfiguration>(b =>
        {
            b.ToTable("TenantTaxConfigurations");
            b.HasKey(c => c.Id);
            b.Property(c => c.TaxRegistrationNumber).HasMaxLength(32).IsRequired();
            b.Property(c => c.RegisteredCountryCode).HasMaxLength(3).IsRequired();
            b.Property(c => c.RegisteredStateCode).HasMaxLength(16).IsRequired();
            b.Property(c => c.LegalName).HasMaxLength(256).IsRequired();
            b.Property(c => c.TradeName).HasMaxLength(256);
            b.Property(c => c.PanNumber).HasMaxLength(16);

            b.HasIndex(c => c.TenantId)
                .IsUnique();
        });

        modelBuilder.Entity<TaxRate>(b =>
        {
            b.ToTable("TaxRates");
            b.HasKey(r => r.Id);
            b.Property(r => r.Code).HasMaxLength(32).IsRequired();
            b.Property(r => r.Name).HasMaxLength(128).IsRequired();
            b.Property(r => r.Description).HasMaxLength(512);

            b.Property(r => r.RatePercent).HasPrecision(6, 4);
            b.Property(r => r.CgstRate).HasPrecision(6, 4);
            b.Property(r => r.SgstRate).HasPrecision(6, 4);
            b.Property(r => r.IgstRate).HasPrecision(6, 4);
            b.Property(r => r.VatRate).HasPrecision(6, 4);
            b.Property(r => r.CessRate).HasPrecision(6, 4);

            b.HasIndex(r => new { r.TenantId, r.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(r => new { r.TenantId, r.Regime, r.IsActive });
            b.HasIndex(r => new { r.TenantId, r.EffectiveFrom, r.EffectiveTo });
        });

        modelBuilder.Entity<HsnSacCode>(b =>
        {
            b.ToTable("HsnSacCodes");
            b.HasKey(h => h.Id);
            b.Property(h => h.Code).HasMaxLength(16).IsRequired();
            b.Property(h => h.Description).HasMaxLength(512).IsRequired();
            b.Property(h => h.Chapter).HasMaxLength(8);
            b.Property(h => h.Heading).HasMaxLength(8);
            b.Property(h => h.DefaultRatePercent).HasPrecision(6, 4);

            b.HasIndex(h => new { h.TenantId, h.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(h => new { h.TenantId, h.Type, h.IsActive });
            b.HasIndex(h => new { h.TenantId, h.Chapter });
        });

        modelBuilder.Entity<TaxExemptionReason>(b =>
        {
            b.ToTable("TaxExemptionReasons");
            b.HasKey(e => e.Id);
            b.Property(e => e.Code).HasMaxLength(64).IsRequired();
            b.Property(e => e.Name).HasMaxLength(128).IsRequired();
            b.Property(e => e.LegalReference).HasMaxLength(256);

            b.HasIndex(e => new { e.TenantId, e.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        modelBuilder.Entity<TaxRule>(b =>
        {
            b.ToTable("TaxRules");
            b.HasKey(r => r.Id);
            b.Property(r => r.OriginCountry).HasMaxLength(3);
            b.Property(r => r.OriginStateCode).HasMaxLength(16);
            b.Property(r => r.DestinationCountry).HasMaxLength(3);
            b.Property(r => r.DestinationStateCode).HasMaxLength(16);

            b.HasOne(r => r.TaxRate)
                .WithMany()
                .HasForeignKey(r => r.TaxRateId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(r => new { r.TenantId, r.Regime, r.IsActive });
            b.HasIndex(r => new { r.TenantId, r.Priority });
        });
    }
}
