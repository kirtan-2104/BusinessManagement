using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Services.Entities;

public class ProjectMilestone : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal MilestoneAmount { get; private set; }
    public DateTime DueDate { get; private set; }
    public DateTime? CompletedDate { get; private set; }
    public MilestoneStatus Status { get; private set; } = MilestoneStatus.Pending;
    public Guid? SalesInvoiceId { get; private set; }

    // Navigation
    public virtual Project Project { get; private set; } = null!;

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    private ProjectMilestone() { }

    public ProjectMilestone(
        Guid id,
        Guid tenantId,
        Guid projectId,
        string title,
        decimal milestoneAmount,
        DateTime dueDate,
        string? description = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Title cannot be empty.", nameof(title)) : title.Trim();
        MilestoneAmount = milestoneAmount < 0 ? throw new ArgumentOutOfRangeException(nameof(milestoneAmount), "Amount cannot be negative.") : milestoneAmount;
        DueDate = dueDate;
        Description = description?.Trim();
        Status = MilestoneStatus.Pending;
    }

    public void StartProgress()
    {
        if (Status == MilestoneStatus.Pending)
        {
            Status = MilestoneStatus.InProgress;
        }
    }

    public void MarkComplete()
    {
        if (Status == MilestoneStatus.Billed)
            throw new InvalidOperationException("Milestone has already been billed.");

        Status = MilestoneStatus.Completed;
        CompletedDate = DateTime.UtcNow;
    }

    public void MarkBilled(Guid salesInvoiceId)
    {
        if (salesInvoiceId == Guid.Empty)
            throw new ArgumentException("Sales invoice ID is required.", nameof(salesInvoiceId));

        Status = MilestoneStatus.Billed;
        SalesInvoiceId = salesInvoiceId;
    }
}
