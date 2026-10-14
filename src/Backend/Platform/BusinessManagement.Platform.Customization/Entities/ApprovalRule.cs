using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Customization.Entities;

public class ApprovalRule : Entity<Guid>, ITenantScopedEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public string EntityType { get; private set; } = string.Empty; // "SalesOrder", "PurchaseOrder", "Expense"
    public string RuleName { get; private set; } = string.Empty;
    public WorkflowTriggerCondition TriggerCondition { get; private set; }
    public decimal ThresholdValue { get; private set; }
    public string RequiredApproverRole { get; private set; } = string.Empty; // e.g. "SalesManager", "TenantAdmin", "FinanceManager"
    public int Priority { get; private set; }
    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    protected ApprovalRule() { }

    public ApprovalRule(
        Guid id,
        Guid tenantId,
        string entityType,
        string ruleName,
        WorkflowTriggerCondition triggerCondition,
        decimal thresholdValue,
        string requiredApproverRole,
        int priority = 0) : base(id)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Entity type is required.", nameof(entityType));
        if (string.IsNullOrWhiteSpace(ruleName))
            throw new ArgumentException("Rule name is required.", nameof(ruleName));
        if (string.IsNullOrWhiteSpace(requiredApproverRole))
            throw new ArgumentException("Required approver role is required.", nameof(requiredApproverRole));

        TenantId = tenantId;
        EntityType = entityType.Trim();
        RuleName = ruleName.Trim();
        TriggerCondition = triggerCondition;
        ThresholdValue = thresholdValue;
        RequiredApproverRole = requiredApproverRole.Trim();
        Priority = priority;
        IsActive = true;
    }

    public void Update(
        string ruleName,
        WorkflowTriggerCondition triggerCondition,
        decimal thresholdValue,
        string requiredApproverRole,
        int priority,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(ruleName))
            throw new ArgumentException("Rule name is required.", nameof(ruleName));
        if (string.IsNullOrWhiteSpace(requiredApproverRole))
            throw new ArgumentException("Required approver role is required.", nameof(requiredApproverRole));

        RuleName = ruleName.Trim();
        TriggerCondition = triggerCondition;
        ThresholdValue = thresholdValue;
        RequiredApproverRole = requiredApproverRole.Trim();
        Priority = priority;
        IsActive = isActive;
    }
}
