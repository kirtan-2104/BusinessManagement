using BusinessManagement.Modules.Trade.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Trade.Persistence;

public class TradeDbContext : BaseDbContext
{
    public TradeDbContext(
        DbContextOptions<TradeDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
        : base(options, tenantContext, currentUserContext)
    {
    }

    public DbSet<LetterOfCredit> LettersOfCredit => Set<LetterOfCredit>();
    public DbSet<CustomsDeclaration> CustomsDeclarations => Set<CustomsDeclaration>();
    public DbSet<ShippingConsignment> ShippingConsignments => Set<ShippingConsignment>();
    public DbSet<ShippingContainer> ShippingContainers => Set<ShippingContainer>();
    public DbSet<ForexContract> ForexContracts => Set<ForexContract>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("trade");

        // LetterOfCredit
        modelBuilder.Entity<LetterOfCredit>(b =>
        {
            b.ToTable("letters_of_credit");
            b.HasKey(e => e.Id);
            b.Property(e => e.LCNumber).IsRequired().HasMaxLength(100);
            b.Property(e => e.IssuingBank).IsRequired().HasMaxLength(150);
            b.Property(e => e.AdvisingBank).IsRequired().HasMaxLength(150);
            b.Property(e => e.ApplicantName).IsRequired().HasMaxLength(150);
            b.Property(e => e.BeneficiaryName).IsRequired().HasMaxLength(150);
            b.Property(e => e.Currency).IsRequired().HasMaxLength(10);
            b.Property(e => e.Amount).HasPrecision(18, 2);
            b.Property(e => e.UtilizedAmount).HasPrecision(18, 2);
            b.Property(e => e.TermsAndConditions).HasMaxLength(2000);
            b.HasIndex(e => new { e.TenantId, e.LCNumber });
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // CustomsDeclaration
        modelBuilder.Entity<CustomsDeclaration>(b =>
        {
            b.ToTable("customs_declarations");
            b.HasKey(e => e.Id);
            b.Property(e => e.DeclarationNumber).IsRequired().HasMaxLength(100);
            b.Property(e => e.PortOfClearance).IsRequired().HasMaxLength(100);
            b.Property(e => e.HSCode).IsRequired().HasMaxLength(50);
            b.Property(e => e.GoodsDescription).IsRequired().HasMaxLength(500);
            b.Property(e => e.Currency).IsRequired().HasMaxLength(10);
            b.Property(e => e.AssessableValueForeignCurrency).HasPrecision(18, 2);
            b.Property(e => e.ExchangeRate).HasPrecision(18, 4);
            b.Property(e => e.AssessableValueLocalCurrency).HasPrecision(18, 2);
            b.Property(e => e.BasicCustomsDutyRate).HasPrecision(5, 2);
            b.Property(e => e.BasicCustomsDutyAmount).HasPrecision(18, 2);
            b.Property(e => e.SocialWelfareSurchargeRate).HasPrecision(5, 2);
            b.Property(e => e.SocialWelfareSurchargeAmount).HasPrecision(18, 2);
            b.Property(e => e.IGSTRate).HasPrecision(5, 2);
            b.Property(e => e.IGSTAmount).HasPrecision(18, 2);
            b.Property(e => e.AntiDumpingDutyAmount).HasPrecision(18, 2);
            b.Property(e => e.TotalDutyPayable).HasPrecision(18, 2);
            b.Property(e => e.DutyPaymentReference).HasMaxLength(100);
            b.Property(e => e.InspectorRemarks).HasMaxLength(1000);
            b.HasIndex(e => new { e.TenantId, e.DeclarationNumber });
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // ShippingConsignment
        modelBuilder.Entity<ShippingConsignment>(b =>
        {
            b.ToTable("shipping_consignments");
            b.HasKey(e => e.Id);
            b.Property(e => e.ConsignmentNumber).IsRequired().HasMaxLength(100);
            b.Property(e => e.BillOfLadingOrAWB).IsRequired().HasMaxLength(100);
            b.Property(e => e.CarrierName).IsRequired().HasMaxLength(150);
            b.Property(e => e.VesselOrFlightNumber).IsRequired().HasMaxLength(100);
            b.Property(e => e.PortOfLoading).IsRequired().HasMaxLength(100);
            b.Property(e => e.PortOfDischarge).IsRequired().HasMaxLength(100);
            b.Property(e => e.GrossWeightKg).HasPrecision(12, 2);
            b.Property(e => e.VolumeCbm).HasPrecision(12, 2);
            b.HasMany(e => e.Containers)
             .WithOne()
             .HasForeignKey(c => c.ShippingConsignmentId)
             .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(e => new { e.TenantId, e.ConsignmentNumber });
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // ShippingContainer
        modelBuilder.Entity<ShippingContainer>(b =>
        {
            b.ToTable("shipping_containers");
            b.HasKey(e => e.Id);
            b.Property(e => e.ContainerNumber).IsRequired().HasMaxLength(50);
            b.Property(e => e.SealNumber).IsRequired().HasMaxLength(50);
            b.Property(e => e.CurrentLocation).IsRequired().HasMaxLength(150);
            b.Property(e => e.PayloadWeightKg).HasPrecision(12, 2);
            b.Property(e => e.TareWeightKg).HasPrecision(12, 2);
            b.Property(e => e.StatusNotes).HasMaxLength(500);
            b.HasIndex(e => new { e.TenantId, e.ContainerNumber });
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // ForexContract
        modelBuilder.Entity<ForexContract>(b =>
        {
            b.ToTable("forex_contracts");
            b.HasKey(e => e.Id);
            b.Property(e => e.ContractReference).IsRequired().HasMaxLength(100);
            b.Property(e => e.BaseCurrency).IsRequired().HasMaxLength(10);
            b.Property(e => e.QuoteCurrency).IsRequired().HasMaxLength(10);
            b.Property(e => e.NotionalAmount).HasPrecision(18, 2);
            b.Property(e => e.ContractExchangeRate).HasPrecision(18, 4);
            b.Property(e => e.CurrentMarketSpotRate).HasPrecision(18, 4);
            b.Property(e => e.UnrealizedGainLoss).HasPrecision(18, 2);
            b.Property(e => e.RealizedGainLoss).HasPrecision(18, 2);
            b.HasIndex(e => new { e.TenantId, e.ContractReference });
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });
    }
}
