using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Customization.Entities;

public class ApprovalRequest : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public string EntityType { get; private set; } = string.Empty; // "SalesOrder", "PurchaseOrder", "Expense"
    public Guid EntityId { get; private set; }
    public Guid RuleId { get; private set; }
    public decimal TriggerValue { get; private set; }
    public ApprovalStatus Status { get; private set; } = ApprovalStatus.Pending;
    public string RequestedBy { get; private set; } = string.Empty;
    public DateTime RequestedAt { get; private set; } = DateTime.UtcNow;
    public string? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? Comments { get; private set; }

    public ApprovalRule? Rule { get; private set; }

    protected ApprovalRequest() { }

    public ApprovalRequest(
        Guid id,
        Guid tenantId,
        string entityType,
        Guid entityId,
        Guid ruleId,
        decimal triggerValue,
        string requestedBy) : base(id)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Entity type is required.", nameof(entityType));
        if (string.IsNullOrWhiteSpace(requestedBy))
            throw new ArgumentException("Requested by user is required.", nameof(requestedBy));

        TenantId = tenantId;
        EntityType = entityType.Trim();
        EntityId = entityId;
        RuleId = ruleId;
        TriggerValue = triggerValue;
        RequestedBy = requestedBy.Trim();
        RequestedAt = DateTime.UtcNow;
        Status = ApprovalStatus.Pending;
    }

    public void Approve(string reviewedBy, string? comments = null)
    {
        if (Status != ApprovalStatus.Pending)
            throw new InvalidOperationException($"Cannot approve request in '{Status}' status.");

        Status = ApprovalStatus.Approved;
        ReviewedBy = reviewedBy;
        ReviewedAt = DateTime.UtcNow;
        Comments = comments;
    }

    public void Reject(string reviewedBy, string comments)
    {
        if (Status != ApprovalStatus.Pending)
            throw new InvalidOperationException($"Cannot reject request in '{Status}' status.");
        if (string.IsNullOrWhiteSpace(comments))
            throw new ArgumentException("Rejection comments are required.", nameof(comments));

        Status = ApprovalStatus.Rejected;
        ReviewedBy = reviewedBy;
        ReviewedAt = DateTime.UtcNow;
        Comments = comments.Trim();
    }
}
