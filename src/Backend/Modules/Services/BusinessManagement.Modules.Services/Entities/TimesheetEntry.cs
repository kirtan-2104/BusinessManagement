using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Services.Entities;

public class TimesheetEntry : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; private set; }
    public Guid? ProjectMilestoneId { get; private set; }
    public Guid UserId { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public DateTime WorkDate { get; private set; }
    public decimal Hours { get; private set; }
    public bool IsBillable { get; private set; } = true;
    public decimal HourlyBillingRate { get; private set; }
    public decimal HourlyCostRate { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public TimesheetStatus Status { get; private set; } = TimesheetStatus.Draft;
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }

    public decimal TotalBillingAmount => IsBillable ? Math.Round(Hours * HourlyBillingRate, 2) : 0m;
    public decimal TotalCostAmount => Math.Round(Hours * HourlyCostRate, 2);

    // Navigation
    public virtual Project Project { get; private set; } = null!;
    public virtual ProjectMilestone? ProjectMilestone { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    private TimesheetEntry() { }

    public TimesheetEntry(
        Guid id,
        Guid tenantId,
        Guid projectId,
        Guid userId,
        string userName,
        DateTime workDate,
        decimal hours,
        bool isBillable,
        decimal hourlyBillingRate,
        decimal hourlyCostRate,
        string description,
        Guid? milestoneId = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        UserId = userId;
        UserName = string.IsNullOrWhiteSpace(userName) ? throw new ArgumentException("User name required.", nameof(userName)) : userName.Trim();
        WorkDate = workDate;
        Hours = hours <= 0 ? throw new ArgumentOutOfRangeException(nameof(hours), "Hours must be greater than zero.") : hours;
        IsBillable = isBillable;
        HourlyBillingRate = hourlyBillingRate < 0 ? 0 : hourlyBillingRate;
        HourlyCostRate = hourlyCostRate < 0 ? 0 : hourlyCostRate;
        Description = string.IsNullOrWhiteSpace(description) ? throw new ArgumentException("Description required.", nameof(description)) : description.Trim();
        ProjectMilestoneId = milestoneId;
        Status = TimesheetStatus.Draft;
    }

    public void Submit()
    {
        if (Status != TimesheetStatus.Draft && Status != TimesheetStatus.Rejected)
            throw new InvalidOperationException($"Cannot submit timesheet in status {Status}.");

        Status = TimesheetStatus.Submitted;
        RejectionReason = null;
    }

    public void Approve(Guid approverUserId)
    {
        if (Status != TimesheetStatus.Submitted)
            throw new InvalidOperationException("Only submitted timesheets can be approved.");

        Status = TimesheetStatus.Approved;
        ApprovedByUserId = approverUserId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (Status != TimesheetStatus.Submitted)
            throw new InvalidOperationException("Only submitted timesheets can be rejected.");

        Status = TimesheetStatus.Rejected;
        RejectionReason = reason?.Trim();
    }

    public void MarkBilled(Guid salesInvoiceId)
    {
        if (Status != TimesheetStatus.Approved)
            throw new InvalidOperationException("Only approved timesheets can be billed.");

        Status = TimesheetStatus.Billed;
        SalesInvoiceId = salesInvoiceId;
    }
}
