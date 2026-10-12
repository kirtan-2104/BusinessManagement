using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.MasterData.Persistence;

public class MasterDataDbContext : BaseDbContext
{
    public DbSet<ProductCategory> Categories => Set<ProductCategory>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Party> Parties => Set<Party>();

    public MasterDataDbContext(
        DbContextOptions<MasterDataDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("masterdata");

        // ProductCategory Configuration
        modelBuilder.Entity<ProductCategory>(b =>
        {
            b.ToTable("Categories");
            b.HasKey(c => c.Id);
            b.Property(c => c.Code).HasMaxLength(32).IsRequired();
            b.Property(c => c.Name).HasMaxLength(128).IsRequired();

            b.HasOne(c => c.Parent)
                .WithMany(p => p.SubCategories)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(c => new { c.TenantId, c.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        // UnitOfMeasure Configuration
        modelBuilder.Entity<UnitOfMeasure>(b =>
        {
            b.ToTable("UnitsOfMeasure");
            b.HasKey(u => u.Id);
            b.Property(u => u.Code).HasMaxLength(16).IsRequired();
            b.Property(u => u.Name).HasMaxLength(64).IsRequired();
            b.Property(u => u.Symbol).HasMaxLength(16).IsRequired();

            b.HasIndex(u => new { u.TenantId, u.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        // Product Configuration
        modelBuilder.Entity<Product>(b =>
        {
            b.ToTable("Products");
            b.HasKey(p => p.Id);
            b.Property(p => p.Code).HasMaxLength(64).IsRequired();
            b.Property(p => p.Name).HasMaxLength(256).IsRequired();
            b.Property(p => p.HsnCode).HasMaxLength(16);
            b.Property(p => p.BaseUnitCode).HasMaxLength(16).IsRequired();
            b.Property(p => p.SecondaryUnitCode).HasMaxLength(16);
            b.Property(p => p.ConversionFactor).HasPrecision(18, 4);
            b.Property(p => p.PurchasePrice).HasPrecision(18, 2);
            b.Property(p => p.PurchaseCurrency).HasMaxLength(3).IsRequired();
            b.Property(p => p.SellingPrice).HasPrecision(18, 2);
            b.Property(p => p.SellingCurrency).HasMaxLength(3).IsRequired();
            b.Property(p => p.GstRatePercent).HasPrecision(5, 2);
            b.Property(p => p.AttributesJson).HasColumnType("nvarchar(max)");

            b.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(p => new { p.TenantId, p.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.CategoryId });
        });

        // Party Configuration (Customer/Supplier)
        modelBuilder.Entity<Party>(b =>
        {
            b.ToTable("Parties");
            b.HasKey(p => p.Id);
            b.Property(p => p.Code).HasMaxLength(64).IsRequired();
            b.Property(p => p.Name).HasMaxLength(256).IsRequired();
            b.Property(p => p.GstNumber).HasMaxLength(15);
            b.Property(p => p.PanNumber).HasMaxLength(10);
            b.Property(p => p.Email).HasMaxLength(256);
            b.Property(p => p.Phone).HasMaxLength(32);
            b.Property(p => p.StateCode).HasMaxLength(2);
            b.Property(p => p.Country).HasMaxLength(3).IsRequired();
            b.Property(p => p.CreditLimit).HasPrecision(18, 2);
            b.Property(p => p.CreditLimitCurrency).HasMaxLength(3).IsRequired();

            b.HasIndex(p => new { p.TenantId, p.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.GstNumber })
                .HasFilter("[GstNumber] IS NOT NULL AND [IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.PartyType });
        });
    }
}
