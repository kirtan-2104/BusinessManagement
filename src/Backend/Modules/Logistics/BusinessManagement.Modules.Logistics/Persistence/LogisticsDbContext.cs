using BusinessManagement.Modules.Logistics.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Logistics.Persistence;

public class LogisticsDbContext : BaseDbContext
{
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<ShipmentConsignment> ShipmentConsignments => Set<ShipmentConsignment>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripStop> TripStops => Set<TripStop>();
    public DbSet<FreightInvoice> FreightInvoices => Set<FreightInvoice>();
    public DbSet<FuelLog> FuelLogs => Set<FuelLog>();
    public DbSet<FleetMaintenanceRecord> FleetMaintenanceRecords => Set<FleetMaintenanceRecord>();

    public LogisticsDbContext(
        DbContextOptions<LogisticsDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("logistics");

        // Vehicle
        modelBuilder.Entity<Vehicle>(b =>
        {
            b.ToTable("Vehicles");
            b.HasKey(v => v.Id);
            b.Property(v => v.VehicleNumber).HasMaxLength(50).IsRequired();
            b.Property(v => v.PlateNumber).HasMaxLength(50).IsRequired();
            b.Property(v => v.Make).HasMaxLength(100);
            b.Property(v => v.Model).HasMaxLength(100);
            b.Property(v => v.PayloadCapacityKg).HasPrecision(18, 2);
            b.Property(v => v.VolumeCapacityCbm).HasPrecision(18, 2);
            b.Property(v => v.CurrentOdometerKm).HasPrecision(18, 2);
            b.HasIndex(v => new { v.TenantId, v.VehicleNumber }).IsUnique();
            b.HasQueryFilter(v => v.TenantId == CurrentTenantId);
        });

        // Driver
        modelBuilder.Entity<Driver>(b =>
        {
            b.ToTable("Drivers");
            b.HasKey(d => d.Id);
            b.Property(d => d.DriverCode).HasMaxLength(50).IsRequired();
            b.Property(d => d.FullName).HasMaxLength(150).IsRequired();
            b.Property(d => d.ContactPhone).HasMaxLength(30).IsRequired();
            b.Property(d => d.LicenseNumber).HasMaxLength(50).IsRequired();
            b.HasIndex(d => new { d.TenantId, d.DriverCode }).IsUnique();
            b.HasQueryFilter(d => d.TenantId == CurrentTenantId);
        });

        // Trip
        modelBuilder.Entity<Trip>(b =>
        {
            b.ToTable("Trips");
            b.HasKey(t => t.Id);
            b.Property(t => t.TripNumber).HasMaxLength(50).IsRequired();
            b.Property(t => t.StartOdometerKm).HasPrecision(18, 2);
            b.Property(t => t.EndOdometerKm).HasPrecision(18, 2);
            b.HasIndex(t => new { t.TenantId, t.TripNumber }).IsUnique();

            b.HasMany(t => t.Stops)
                .WithOne()
                .HasForeignKey(s => s.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(t => t.Consignments)
                .WithOne()
                .HasForeignKey(c => c.TripId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasQueryFilter(t => t.TenantId == CurrentTenantId);
        });

        // TripStop
        modelBuilder.Entity<TripStop>(b =>
        {
            b.ToTable("TripStops");
            b.HasKey(s => s.Id);
            b.Property(s => s.LocationName).HasMaxLength(150).IsRequired();
            b.Property(s => s.Address).HasMaxLength(250).IsRequired();
            b.HasQueryFilter(s => s.TenantId == CurrentTenantId);
        });

        // ShipmentConsignment
        modelBuilder.Entity<ShipmentConsignment>(b =>
        {
            b.ToTable("ShipmentConsignments");
            b.HasKey(c => c.Id);
            b.Property(c => c.ConsignmentNumber).HasMaxLength(50).IsRequired();
            b.Property(c => c.ConsignorName).HasMaxLength(150).IsRequired();
            b.Property(c => c.ConsigneeName).HasMaxLength(150).IsRequired();
            b.Property(c => c.WeightKg).HasPrecision(18, 2);
            b.Property(c => c.VolumeCbm).HasPrecision(18, 2);
            b.Property(c => c.DeclaredValue).HasPrecision(18, 2);
            b.HasIndex(c => new { c.TenantId, c.ConsignmentNumber }).IsUnique();
            b.HasQueryFilter(c => c.TenantId == CurrentTenantId);
        });

        // FreightInvoice
        modelBuilder.Entity<FreightInvoice>(b =>
        {
            b.ToTable("FreightInvoices");
            b.HasKey(f => f.Id);
            b.Property(f => f.InvoiceNumber).HasMaxLength(50).IsRequired();
            b.Property(f => f.BaseFreightRate).HasPrecision(18, 2);
            b.Property(f => f.FuelSurcharge).HasPrecision(18, 2);
            b.Property(f => f.TollCharges).HasPrecision(18, 2);
            b.Property(f => f.LoadingUnloadingCharges).HasPrecision(18, 2);
            b.Property(f => f.DetentionCharges).HasPrecision(18, 2);
            b.Property(f => f.TotalFreightAmount).HasPrecision(18, 2);
            b.HasIndex(f => new { f.TenantId, f.InvoiceNumber }).IsUnique();
            b.HasQueryFilter(f => f.TenantId == CurrentTenantId);
        });

        // FuelLog
        modelBuilder.Entity<FuelLog>(b =>
        {
            b.ToTable("FuelLogs");
            b.HasKey(f => f.Id);
            b.Property(f => f.FuelQuantityLiters).HasPrecision(18, 2);
            b.Property(f => f.RatePerLiter).HasPrecision(18, 2);
            b.Property(f => f.TotalCost).HasPrecision(18, 2);
            b.Property(f => f.OdometerKm).HasPrecision(18, 2);
            b.HasQueryFilter(f => f.TenantId == CurrentTenantId);
        });

        // FleetMaintenanceRecord
        modelBuilder.Entity<FleetMaintenanceRecord>(b =>
        {
            b.ToTable("FleetMaintenanceRecords");
            b.HasKey(m => m.Id);
            b.Property(m => m.Cost).HasPrecision(18, 2);
            b.Property(m => m.OdometerKm).HasPrecision(18, 2);
            b.HasQueryFilter(m => m.TenantId == CurrentTenantId);
        });
    }
}
