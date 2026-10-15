using BusinessManagement.Modules.Agriculture.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Agriculture.Persistence;

public class AgricultureDbContext : BaseDbContext
{
    public AgricultureDbContext(
        DbContextOptions<AgricultureDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
        : base(options, tenantContext, currentUserContext)
    {
    }

    public DbSet<CropSeason> CropSeasons => Set<CropSeason>();
    public DbSet<Commodity> Commodities => Set<Commodity>();
    public DbSet<MandiMarketPrice> MandiMarketPrices => Set<MandiMarketPrice>();
    public DbSet<WeighbridgeTicket> WeighbridgeTickets => Set<WeighbridgeTicket>();
    public DbSet<HarvestLot> HarvestLots => Set<HarvestLot>();
    public DbSet<StorageBin> StorageBins => Set<StorageBin>();
    public DbSet<StorageEnvironmentalLog> StorageEnvironmentalLogs => Set<StorageEnvironmentalLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("agriculture");

        // CropSeason
        modelBuilder.Entity<CropSeason>(b =>
        {
            b.ToTable("crop_seasons");
            b.HasKey(e => e.Id);
            b.Property(e => e.SeasonName).IsRequired().HasMaxLength(100);
            b.Property(e => e.Description).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // Commodity
        modelBuilder.Entity<Commodity>(b =>
        {
            b.ToTable("commodities");
            b.HasKey(e => e.Id);
            b.Property(e => e.CommodityCode).IsRequired().HasMaxLength(50);
            b.Property(e => e.Name).IsRequired().HasMaxLength(150);
            b.Property(e => e.StandardUnit).IsRequired().HasMaxLength(20);
            b.Property(e => e.MoistureTolerancePercentage).HasPrecision(5, 2);
            b.Property(e => e.ForeignMatterTolerancePercentage).HasPrecision(5, 2);
            b.Property(e => e.Description).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // MandiMarketPrice
        modelBuilder.Entity<MandiMarketPrice>(b =>
        {
            b.ToTable("mandi_market_prices");
            b.HasKey(e => e.Id);
            b.Property(e => e.MandiMarketName).IsRequired().HasMaxLength(150);
            b.Property(e => e.State).IsRequired().HasMaxLength(100);
            b.Property(e => e.CommodityName).IsRequired().HasMaxLength(150);
            b.Property(e => e.MinPricePerQuintal).HasPrecision(18, 2);
            b.Property(e => e.MaxPricePerQuintal).HasPrecision(18, 2);
            b.Property(e => e.ModalPricePerQuintal).HasPrecision(18, 2);
            b.Property(e => e.ArrivalsQuantityMT).HasPrecision(18, 2);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // WeighbridgeTicket
        modelBuilder.Entity<WeighbridgeTicket>(b =>
        {
            b.ToTable("weighbridge_tickets");
            b.HasKey(e => e.Id);
            b.Property(e => e.TicketNumber).IsRequired().HasMaxLength(50);
            b.Property(e => e.VehicleNumber).IsRequired().HasMaxLength(50);
            b.Property(e => e.DriverName).IsRequired().HasMaxLength(150);
            b.Property(e => e.GrossWeightKg).HasPrecision(18, 2);
            b.Property(e => e.TareWeightKg).HasPrecision(18, 2);
            b.Property(e => e.WeighmasterName).IsRequired().HasMaxLength(150);
            b.Property(e => e.Remarks).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // HarvestLot
        modelBuilder.Entity<HarvestLot>(b =>
        {
            b.ToTable("harvest_lots");
            b.HasKey(e => e.Id);
            b.Property(e => e.LotNumber).IsRequired().HasMaxLength(50);
            b.Property(e => e.CropSeasonName).IsRequired().HasMaxLength(100);
            b.Property(e => e.CommodityName).IsRequired().HasMaxLength(150);
            b.Property(e => e.FarmerName).IsRequired().HasMaxLength(150);
            b.Property(e => e.WeighbridgeTicketNumber).HasMaxLength(50);
            b.Property(e => e.NetWeightKg).HasPrecision(18, 2);
            b.Property(e => e.MoisturePercentage).HasPrecision(5, 2);
            b.Property(e => e.AgreedPricePerKg).HasPrecision(18, 2);
            b.Property(e => e.TotalProcurementAmount).HasPrecision(18, 2);
            b.Property(e => e.StorageBinCode).HasMaxLength(50);
            b.Property(e => e.QualityInspectorRemarks).HasMaxLength(500);
            b.Property(e => e.Notes).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // StorageBin
        modelBuilder.Entity<StorageBin>(b =>
        {
            b.ToTable("storage_bins");
            b.HasKey(e => e.Id);
            b.Property(e => e.FacilityName).IsRequired().HasMaxLength(150);
            b.Property(e => e.BinCode).IsRequired().HasMaxLength(50);
            b.Property(e => e.CapacityMT).HasPrecision(18, 2);
            b.Property(e => e.CurrentUtilizationMT).HasPrecision(18, 2);
            b.Property(e => e.TargetTemperatureCelsius).HasPrecision(5, 2);
            b.Property(e => e.TargetHumidityPercentage).HasPrecision(5, 2);
            b.Property(e => e.Notes).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });

        // StorageEnvironmentalLog
        modelBuilder.Entity<StorageEnvironmentalLog>(b =>
        {
            b.ToTable("storage_environmental_logs");
            b.HasKey(e => e.Id);
            b.Property(e => e.BinCode).IsRequired().HasMaxLength(50);
            b.Property(e => e.RecordedTemperatureCelsius).HasPrecision(5, 2);
            b.Property(e => e.RecordedHumidityPercentage).HasPrecision(5, 2);
            b.Property(e => e.Remarks).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == CurrentTenantId);
        });
    }
}
