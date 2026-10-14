using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Subscriptions.Entities;

public class SubscriptionInvoice : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid SubscriptionId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "INR";
    public InvoiceStatus Status { get; private set; }
    public DateTime PeriodStart { get; private set; }
    public DateTime PeriodEnd { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string PaymentGateway { get; private set; } = "SIMULATED";
    public string? PaymentReference { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected SubscriptionInvoice() { }

    public SubscriptionInvoice(
        Guid id,
        Guid tenantId,
        Guid subscriptionId,
        string invoiceNumber,
        decimal amount,
        string currency,
        DateTime periodStart,
        DateTime periodEnd,
        string paymentGateway = "SIMULATED") : base(id)
    {
        TenantId = tenantId;
        SubscriptionId = subscriptionId;
        InvoiceNumber = invoiceNumber;
        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
        Status = InvoiceStatus.Pending;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        PaymentGateway = paymentGateway;
    }

    public void MarkPaid(string paymentReference, DateTime paidAt)
    {
        Status = InvoiceStatus.Paid;
        PaymentReference = paymentReference;
        PaidAt = paidAt;
    }

    public void MarkFailed(string reason)
    {
        Status = InvoiceStatus.Failed;
    }

    public void MarkVoid()
    {
        Status = InvoiceStatus.Void;
    }
}
