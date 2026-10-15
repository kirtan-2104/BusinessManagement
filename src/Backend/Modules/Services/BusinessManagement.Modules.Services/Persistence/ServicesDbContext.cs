using BusinessManagement.Modules.Services.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Services.Persistence;

public class ServicesDbContext : BaseDbContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<TimesheetEntry> TimesheetEntries => Set<TimesheetEntry>();
    public DbSet<ServiceContract> ServiceContracts => Set<ServiceContract>();
    public DbSet<ProjectExpenseClaim> ProjectExpenseClaims => Set<ProjectExpenseClaim>();

    public ServicesDbContext(
        DbContextOptions<ServicesDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("services");

        // Project
        modelBuilder.Entity<Project>(b =>
        {
            b.ToTable("Projects");
            b.HasKey(p => p.Id);
            b.Property(p => p.ProjectCode).HasMaxLength(64).IsRequired();
            b.Property(p => p.Name).HasMaxLength(128).IsRequired();
            b.Property(p => p.ClientName).HasMaxLength(256).IsRequired();
            b.Property(p => p.BudgetHours).HasPrecision(18, 2);
            b.Property(p => p.BudgetAmount).HasPrecision(18, 2);
            b.Property(p => p.DefaultHourlyRate).HasPrecision(18, 2);
            b.Property(p => p.DefaultCostRate).HasPrecision(18, 2);
            b.Property(p => p.Description).HasMaxLength(512);

            b.HasMany(p => p.Milestones)
                .WithOne(m => m.Project)
                .HasForeignKey(m => m.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(p => p.Timesheets)
                .WithOne(t => t.Project)
                .HasForeignKey(t => t.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(p => p.Expenses)
                .WithOne(e => e.Project)
                .HasForeignKey(e => e.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(p => new { p.TenantId, p.ProjectCode }).IsUnique();
            b.HasIndex(p => new { p.TenantId, p.ClientId });
            b.HasIndex(p => new { p.TenantId, p.Status });
        });

        // ProjectMilestone
        modelBuilder.Entity<ProjectMilestone>(b =>
        {
            b.ToTable("ProjectMilestones");
            b.HasKey(m => m.Id);
            b.Property(m => m.Title).HasMaxLength(128).IsRequired();
            b.Property(m => m.MilestoneAmount).HasPrecision(18, 2);
            b.Property(m => m.Description).HasMaxLength(512);

            b.HasIndex(m => new { m.TenantId, m.ProjectId });
            b.HasIndex(m => new { m.TenantId, m.Status });
        });

        // TimesheetEntry
        modelBuilder.Entity<TimesheetEntry>(b =>
        {
            b.ToTable("TimesheetEntries");
            b.HasKey(t => t.Id);
            b.Property(t => t.UserName).HasMaxLength(128).IsRequired();
            b.Property(t => t.Hours).HasPrecision(18, 2);
            b.Property(t => t.HourlyBillingRate).HasPrecision(18, 2);
            b.Property(t => t.HourlyCostRate).HasPrecision(18, 2);
            b.Property(t => t.Description).HasMaxLength(512).IsRequired();
            b.Property(t => t.RejectionReason).HasMaxLength(256);

            b.HasOne(t => t.ProjectMilestone)
                .WithMany()
                .HasForeignKey(t => t.ProjectMilestoneId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(t => new { t.TenantId, t.ProjectId });
            b.HasIndex(t => new { t.TenantId, t.UserId });
            b.HasIndex(t => new { t.TenantId, t.WorkDate });
            b.HasIndex(t => new { t.TenantId, t.Status });
        });

        // ServiceContract
        modelBuilder.Entity<ServiceContract>(b =>
        {
            b.ToTable("ServiceContracts");
            b.HasKey(c => c.Id);
            b.Property(c => c.ContractNumber).HasMaxLength(64).IsRequired();
            b.Property(c => c.Title).HasMaxLength(128).IsRequired();
            b.Property(c => c.ClientName).HasMaxLength(256).IsRequired();
            b.Property(c => c.RetainerAmount).HasPrecision(18, 2);
            b.Property(c => c.TermsAndConditions).HasMaxLength(1024);

            b.HasIndex(c => new { c.TenantId, c.ContractNumber }).IsUnique();
            b.HasIndex(c => new { c.TenantId, c.ClientId });
            b.HasIndex(c => new { c.TenantId, c.IsActive });
        });

        // ProjectExpenseClaim
        modelBuilder.Entity<ProjectExpenseClaim>(b =>
        {
            b.ToTable("ProjectExpenseClaims");
            b.HasKey(e => e.Id);
            b.Property(e => e.UserName).HasMaxLength(128).IsRequired();
            b.Property(e => e.Category).HasMaxLength(64).IsRequired();
            b.Property(e => e.Currency).HasMaxLength(8).IsRequired();
            b.Property(e => e.Amount).HasPrecision(18, 2);
            b.Property(e => e.MarkupPercent).HasPrecision(18, 2);
            b.Property(e => e.Description).HasMaxLength(512).IsRequired();
            b.Property(e => e.ReceiptAttachmentUrl).HasMaxLength(512);
            b.Property(e => e.RejectionReason).HasMaxLength(256);

            b.HasIndex(e => new { e.TenantId, e.ProjectId });
            b.HasIndex(e => new { e.TenantId, e.UserId });
            b.HasIndex(e => new { e.TenantId, e.Status });
        });
    }
}
