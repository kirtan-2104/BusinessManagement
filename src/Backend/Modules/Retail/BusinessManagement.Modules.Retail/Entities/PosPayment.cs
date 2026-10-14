using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class PosPayment : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid TransactionId { get; private set; }
    public PosPaymentMethod PaymentMethod { get; private set; }
    public decimal Amount { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public DateTime PaymentDate { get; private set; }

    // Navigation
    public PosTransaction? Transaction { get; private set; }

    protected PosPayment() { }

    public PosPayment(
        Guid id,
        Guid tenantId,
        Guid transactionId,
        PosPaymentMethod paymentMethod,
        decimal amount,
        string? referenceNumber = null) : base(id)
    {
        if (transactionId == Guid.Empty)
            throw new ArgumentException("TransactionId cannot be empty.", nameof(transactionId));
        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.", nameof(amount));

        TenantId = tenantId;
        TransactionId = transactionId;
        PaymentMethod = paymentMethod;
        Amount = amount;
        ReferenceNumber = referenceNumber?.Trim();
        PaymentDate = DateTime.UtcNow;
    }
}
