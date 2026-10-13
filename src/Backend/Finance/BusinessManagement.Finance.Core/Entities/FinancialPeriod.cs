using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Core.Entities;

public class FinancialPeriod : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public Guid FiscalYearId { get; private set; }
    public int PeriodNumber { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public FiscalPeriodStatus Status { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigation
    public FiscalYear FiscalYear { get; private set; } = null!;

    protected FinancialPeriod() { }

    public FinancialPeriod(
        Guid id,
        Guid tenantId,
        Guid fiscalYearId,
        int periodNumber,
        string name,
        DateTime startDate,
        DateTime endDate,
        FiscalPeriodStatus status = FiscalPeriodStatus.Open) : base(id)
    {
        if (periodNumber < 1 || periodNumber > 12)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), "Period number must be between 1 and 12.");
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Period name cannot be empty.", nameof(name));
        if (endDate < startDate)
            throw new ArgumentException("Period end date cannot be earlier than start date.");

        TenantId = tenantId;
        FiscalYearId = fiscalYearId;
        PeriodNumber = periodNumber;
        Name = name.Trim();
        StartDate = startDate.Date;
        EndDate = endDate.Date;
        Status = status;
        CreatedAt = DateTime.UtcNow;
    }

    public void Close()
    {
        Status = FiscalPeriodStatus.Closed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Lock()
    {
        Status = FiscalPeriodStatus.Locked;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reopen()
    {
        if (FiscalYear != null && FiscalYear.IsClosed)
            throw new InvalidOperationException("Cannot reopen a period in a closed fiscal year.");

        Status = FiscalPeriodStatus.Open;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsDateWithinPeriod(DateTime date)
    {
        var d = date.Date;
        return d >= StartDate && d <= EndDate;
    }
}
