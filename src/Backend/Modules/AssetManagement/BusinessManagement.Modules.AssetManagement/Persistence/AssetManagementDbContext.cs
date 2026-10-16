using BusinessManagement.Modules.AssetManagement.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.AssetManagement.Persistence;

public class AssetManagementDbContext : BaseDbContext
{
    public AssetManagementDbContext(
        DbContextOptions<AssetManagementDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<DepreciationLedgerEntry> DepreciationLedger => Set<DepreciationLedgerEntry>();
    public DbSet<AssetMaintenanceSchedule> MaintenanceSchedules => Set<AssetMaintenanceSchedule>();
    public DbSet<AssetInsurancePolicy> InsurancePolicies => Set<AssetInsurancePolicy>();
    public DbSet<AssetDisposal> AssetDisposals => Set<AssetDisposal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Fixed Asset
        modelBuilder.Entity<FixedAsset>(e =>
        {
            e.ToTable("Asset_FixedAssets");
            e.HasKey(x => x.Id);
            e.Property(x => x.AssetCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.PurchaseCost).HasColumnType("decimal(18,2)");
            e.Property(x => x.AdditionalCost).HasColumnType("decimal(18,2)");
            e.Property(x => x.SalvageValue).HasColumnType("decimal(18,2)");
            e.Property(x => x.AccumulatedDepreciation).HasColumnType("decimal(18,2)");
            e.Property(x => x.DepreciationRate).HasColumnType("decimal(8,4)");
            e.Property(x => x.RevaluedAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.SerialNumber).HasMaxLength(100);
            e.Property(x => x.ModelNumber).HasMaxLength(100);
            e.Property(x => x.InvoiceNumber).HasMaxLength(80);
            e.HasIndex(x => new { x.TenantId, x.AssetCode }).IsUnique();
            e.HasMany(x => x.DepreciationLedger).WithOne(d => d.FixedAsset)
                .HasForeignKey(d => d.FixedAssetId);
            e.HasMany(x => x.MaintenanceSchedules).WithOne(m => m.FixedAsset)
                .HasForeignKey(m => m.FixedAssetId);
            e.HasMany(x => x.InsurancePolicies).WithOne(i => i.FixedAsset)
                .HasForeignKey(i => i.FixedAssetId);
            e.HasOne(x => x.Disposal).WithOne(d => d.FixedAsset)
                .HasForeignKey<AssetDisposal>(d => d.FixedAssetId);
        });

        // Depreciation Ledger
        modelBuilder.Entity<DepreciationLedgerEntry>(e =>
        {
            e.ToTable("Asset_DepreciationLedger");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.FixedAssetId, x.Year, x.Month }).IsUnique();
            e.Property(x => x.DepreciationAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.AccumulatedDepreciation).HasColumnType("decimal(18,2)");
            e.Property(x => x.NetBookValue).HasColumnType("decimal(18,2)");
        });

        // Maintenance
        modelBuilder.Entity<AssetMaintenanceSchedule>(e =>
        {
            e.ToTable("Asset_MaintenanceSchedules");
            e.HasKey(x => x.Id);
            e.Property(x => x.MaintenanceNumber).HasMaxLength(40).IsRequired();
            e.Property(x => x.EstimatedCost).HasColumnType("decimal(18,2)");
            e.Property(x => x.ActualCost).HasColumnType("decimal(18,2)");
            e.Property(x => x.Description).HasMaxLength(500);
        });

        // Insurance
        modelBuilder.Entity<AssetInsurancePolicy>(e =>
        {
            e.ToTable("Asset_InsurancePolicies");
            e.HasKey(x => x.Id);
            e.Property(x => x.PolicyNumber).HasMaxLength(100).IsRequired();
            e.Property(x => x.InsurerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.SumInsured).HasColumnType("decimal(18,2)");
            e.Property(x => x.AnnualPremium).HasColumnType("decimal(18,2)");
        });

        // Disposal
        modelBuilder.Entity<AssetDisposal>(e =>
        {
            e.ToTable("Asset_Disposals");
            e.HasKey(x => x.Id);
            e.Property(x => x.DisposalNumber).HasMaxLength(40).IsRequired();
            e.Property(x => x.NetBookValueAtDisposal).HasColumnType("decimal(18,2)");
            e.Property(x => x.SaleProceeds).HasColumnType("decimal(18,2)");
            e.Property(x => x.ScrapValue).HasColumnType("decimal(18,2)");
            e.HasIndex(x => new { x.TenantId, x.DisposalNumber }).IsUnique();
        });
    }
}
