using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Subscriptions.Entities;

public class TenantSubscription : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public Guid PlanId { get; private set; }
    public SubscriptionPlan Plan { get; private set; } = null!;
    public SubscriptionStatus Status { get; private set; }
    public BillingCycle BillingCycle { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime CurrentPeriodStart { get; private set; }
    public DateTime CurrentPeriodEnd { get; private set; }
    public DateTime? TrialEndsAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public bool AutoRenew { get; private set; } = true;
    public string? GatewayCustomerId { get; private set; }
    public string? GatewaySubscriptionId { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    protected TenantSubscription() { }

    public TenantSubscription(
        Guid id,
        Guid tenantId,
        Guid planId,
        SubscriptionStatus status,
        BillingCycle billingCycle,
        DateTime periodStart,
        DateTime periodEnd,
        DateTime? trialEndsAt = null) : base(id)
    {
        TenantId = tenantId;
        PlanId = planId;
        Status = status;
        BillingCycle = billingCycle;
        StartDate = periodStart;
        CurrentPeriodStart = periodStart;
        CurrentPeriodEnd = periodEnd;
        TrialEndsAt = trialEndsAt;
        AutoRenew = true;
    }

    public void ChangePlan(Guid newPlanId, BillingCycle cycle, DateTime newPeriodEnd)
    {
        PlanId = newPlanId;
        BillingCycle = cycle;
        CurrentPeriodEnd = newPeriodEnd;
        Status = SubscriptionStatus.Active;
        TrialEndsAt = null;
    }

    public void Renew(DateTime nextPeriodEnd)
    {
        CurrentPeriodStart = CurrentPeriodEnd;
        CurrentPeriodEnd = nextPeriodEnd;
        Status = SubscriptionStatus.Active;
    }

    public void MarkPastDue()
    {
        Status = SubscriptionStatus.PastDue;
    }

    public void Suspend()
    {
        Status = SubscriptionStatus.Suspended;
    }

    public void Reactivate()
    {
        Status = SubscriptionStatus.Active;
    }

    public void Cancel()
    {
        Status = SubscriptionStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        AutoRenew = false;
    }

    public void SetGatewayReference(string customerId, string subscriptionId)
    {
        GatewayCustomerId = customerId;
        GatewaySubscriptionId = subscriptionId;
    }
}
