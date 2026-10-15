using BusinessManagement.Modules.RealEstate.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.RealEstate.Persistence;

public class RealEstateDbContext : BaseDbContext
{
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<PropertyUnit> PropertyUnits => Set<PropertyUnit>();
    public DbSet<LeaseAgreement> LeaseAgreements => Set<LeaseAgreement>();
    public DbSet<RentScheduleItem> RentScheduleItems => Set<RentScheduleItem>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<UtilityMeterReading> UtilityMeterReadings => Set<UtilityMeterReading>();

    public RealEstateDbContext(
        DbContextOptions<RealEstateDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("realestate");

        // Property
        modelBuilder.Entity<Property>(b =>
        {
            b.ToTable("Properties");
            b.HasKey(p => p.Id);
            b.Property(p => p.PropertyCode).HasMaxLength(64).IsRequired();
            b.Property(p => p.Name).HasMaxLength(128).IsRequired();
            b.Property(p => p.Address).HasMaxLength(256).IsRequired();
            b.Property(p => p.City).HasMaxLength(64).IsRequired();
            b.Property(p => p.State).HasMaxLength(64).IsRequired();
            b.Property(p => p.PostalCode).HasMaxLength(32).IsRequired();
            b.Property(p => p.Country).HasMaxLength(64).IsRequired();
            b.Property(p => p.TotalAreaSqFt).HasPrecision(18, 2);
            b.Property(p => p.Notes).HasMaxLength(512);

            b.HasMany(p => p.Units)
                .WithOne()
                .HasForeignKey(u => u.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(p => new { p.TenantId, p.PropertyCode }).IsUnique();
            b.HasQueryFilter(p => p.TenantId == CurrentTenantId);
        });

        // PropertyUnit
        modelBuilder.Entity<PropertyUnit>(b =>
        {
            b.ToTable("PropertyUnits");
            b.HasKey(u => u.Id);
            b.Property(u => u.UnitNumber).HasMaxLength(32).IsRequired();
            b.Property(u => u.AreaSqFt).HasPrecision(18, 2);
            b.Property(u => u.BaseRentAmount).HasPrecision(18, 2);
            b.Property(u => u.CurrentTenantName).HasMaxLength(128);
            b.Property(u => u.Notes).HasMaxLength(256);

            b.HasIndex(u => new { u.TenantId, u.PropertyId, u.UnitNumber }).IsUnique();
            b.HasQueryFilter(u => u.TenantId == CurrentTenantId);
        });

        // LeaseAgreement
        modelBuilder.Entity<LeaseAgreement>(b =>
        {
            b.ToTable("LeaseAgreements");
            b.HasKey(l => l.Id);
            b.Property(l => l.LeaseNumber).HasMaxLength(64).IsRequired();
            b.Property(l => l.PropertyName).HasMaxLength(128).IsRequired();
            b.Property(l => l.UnitNumber).HasMaxLength(32).IsRequired();
            b.Property(l => l.TenantName).HasMaxLength(128).IsRequired();
            b.Property(l => l.MonthlyRentAmount).HasPrecision(18, 2);
            b.Property(l => l.SecurityDepositAmount).HasPrecision(18, 2);
            b.Property(l => l.EscalationPercentage).HasPrecision(18, 2);
            b.Property(l => l.Notes).HasMaxLength(512);
            b.Property(l => l.TerminationReason).HasMaxLength(256);

            b.HasMany(l => l.ScheduleItems)
                .WithOne()
                .HasForeignKey(s => s.LeaseId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(l => new { l.TenantId, l.LeaseNumber }).IsUnique();
            b.HasQueryFilter(l => l.TenantId == CurrentTenantId);
        });

        // RentScheduleItem
        modelBuilder.Entity<RentScheduleItem>(b =>
        {
            b.ToTable("RentScheduleItems");
            b.HasKey(s => s.Id);
            b.Property(s => s.RentAmount).HasPrecision(18, 2);
            b.Property(s => s.UtilityAmount).HasPrecision(18, 2);
            b.Property(s => s.MaintenanceAmount).HasPrecision(18, 2);
            b.Property(s => s.TotalAmount).HasPrecision(18, 2);
            b.Property(s => s.PaidAmount).HasPrecision(18, 2);

            b.HasIndex(s => new { s.TenantId, s.LeaseId, s.DueDate });
            b.HasQueryFilter(s => s.TenantId == CurrentTenantId);
        });

        // MaintenanceRequest
        modelBuilder.Entity<MaintenanceRequest>(b =>
        {
            b.ToTable("MaintenanceRequests");
            b.HasKey(m => m.Id);
            b.Property(m => m.TicketNumber).HasMaxLength(64).IsRequired();
            b.Property(m => m.PropertyName).HasMaxLength(128).IsRequired();
            b.Property(m => m.UnitNumber).HasMaxLength(32).IsRequired();
            b.Property(m => m.TenantName).HasMaxLength(128);
            b.Property(m => m.Title).HasMaxLength(128).IsRequired();
            b.Property(m => m.Description).HasMaxLength(512).IsRequired();
            b.Property(m => m.EstimatedCost).HasPrecision(18, 2);
            b.Property(m => m.ActualCost).HasPrecision(18, 2);
            b.Property(m => m.ResolutionNotes).HasMaxLength(512);

            b.HasIndex(m => new { m.TenantId, m.TicketNumber }).IsUnique();
            b.HasQueryFilter(m => m.TenantId == CurrentTenantId);
        });

        // UtilityMeterReading
        modelBuilder.Entity<UtilityMeterReading>(b =>
        {
            b.ToTable("UtilityMeterReadings");
            b.HasKey(u => u.Id);
            b.Property(u => u.PropertyName).HasMaxLength(128).IsRequired();
            b.Property(u => u.UnitNumber).HasMaxLength(32).IsRequired();
            b.Property(u => u.PreviousReading).HasPrecision(18, 2);
            b.Property(u => u.CurrentReading).HasPrecision(18, 2);
            b.Property(u => u.ConsumptionUnits).HasPrecision(18, 2);
            b.Property(u => u.RatePerUnit).HasPrecision(18, 4);
            b.Property(u => u.TotalUtilityCost).HasPrecision(18, 2);

            b.HasQueryFilter(u => u.TenantId == CurrentTenantId);
        });
    }
}
