using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Core.Entities;

public class FiscalYear : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public bool IsClosed { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigations
    public ICollection<FinancialPeriod> Periods { get; private set; } = new List<FinancialPeriod>();

    protected FiscalYear() { }

    public FiscalYear(
        Guid id,
        Guid tenantId,
        string name,
        DateTime startDate,
        DateTime endDate) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Fiscal year name cannot be empty.", nameof(name));
        if (endDate <= startDate)
            throw new ArgumentException("Fiscal year end date must be after start date.");

        TenantId = tenantId;
        Name = name.Trim();
        StartDate = startDate.Date;
        EndDate = endDate.Date;
        IsClosed = false;
        CreatedAt = DateTime.UtcNow;
    }

    public void CloseYear()
    {
        IsClosed = true;
        UpdatedAt = DateTime.UtcNow;
        foreach (var period in Periods)
        {
            if (period.Status == FiscalPeriodStatus.Open)
            {
                period.Close();
            }
        }
    }

    public void ReopenYear()
    {
        IsClosed = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
