using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Core.Persistence;

public class FinanceDbContext : BaseDbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<FiscalYear> FiscalYears => Set<FiscalYear>();
    public DbSet<FinancialPeriod> FinancialPeriods => Set<FinancialPeriod>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();

    public FinanceDbContext(
        DbContextOptions<FinanceDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("finance");

        modelBuilder.Entity<Account>(b =>
        {
            b.ToTable("Accounts");
            b.HasKey(a => a.Id);
            b.Property(a => a.Code).HasMaxLength(32).IsRequired();
            b.Property(a => a.Name).HasMaxLength(128).IsRequired();
            b.Property(a => a.Description).HasMaxLength(512);
            b.Property(a => a.Currency).HasMaxLength(3).IsRequired();

            b.HasOne(a => a.ParentAccount)
                .WithMany(p => p.SubAccounts)
                .HasForeignKey(a => a.ParentAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(a => new { a.TenantId, a.Code })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(a => new { a.TenantId, a.Classification });
            b.HasIndex(a => new { a.TenantId, a.Category });
        });

        modelBuilder.Entity<FiscalYear>(b =>
        {
            b.ToTable("FiscalYears");
            b.HasKey(y => y.Id);
            b.Property(y => y.Name).HasMaxLength(64).IsRequired();

            b.HasMany(y => y.Periods)
                .WithOne(p => p.FiscalYear)
                .HasForeignKey(p => p.FiscalYearId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(y => new { y.TenantId, y.Name })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(y => new { y.TenantId, y.StartDate, y.EndDate });
        });

        modelBuilder.Entity<FinancialPeriod>(b =>
        {
            b.ToTable("FinancialPeriods");
            b.HasKey(p => p.Id);
            b.Property(p => p.Name).HasMaxLength(64).IsRequired();

            b.HasIndex(p => new { p.TenantId, p.FiscalYearId, p.PeriodNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(p => new { p.TenantId, p.StartDate, p.EndDate });
            b.HasIndex(p => new { p.TenantId, p.Status });
        });

        modelBuilder.Entity<JournalEntry>(b =>
        {
            b.ToTable("JournalEntries");
            b.HasKey(j => j.Id);
            b.Property(j => j.EntryNumber).HasMaxLength(64).IsRequired();
            b.Property(j => j.Narration).HasMaxLength(512).IsRequired();
            b.Property(j => j.SourceDocumentNumber).HasMaxLength(64);
            b.Property(j => j.TotalAmount).HasPrecision(18, 2);
            b.Property(j => j.ReversalReason).HasMaxLength(256);
            b.Property(j => j.ReversedBy).HasMaxLength(128);

            b.HasMany(j => j.Lines)
                .WithOne(l => l.JournalEntry)
                .HasForeignKey(l => l.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(j => new { j.TenantId, j.EntryNumber })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(j => new { j.TenantId, j.Date });
            b.HasIndex(j => new { j.TenantId, j.Status });
            b.HasIndex(j => new { j.TenantId, j.SourceType });
        });

        modelBuilder.Entity<JournalEntryLine>(b =>
        {
            b.ToTable("JournalEntryLines");
            b.HasKey(l => l.Id);
            b.Property(l => l.Debit).HasPrecision(18, 2);
            b.Property(l => l.Credit).HasPrecision(18, 2);
            b.Property(l => l.Description).HasMaxLength(256);

            b.HasOne(l => l.Account)
                .WithMany()
                .HasForeignKey(l => l.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(l => new { l.TenantId, l.JournalEntryId });
            b.HasIndex(l => new { l.TenantId, l.AccountId });
        });
    }
}
