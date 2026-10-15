using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Services.Entities;

public class ServiceContract : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string ContractNumber { get; private set; } = string.Empty;
    public Guid ClientId { get; private set; }
    public string ClientName { get; private set; } = string.Empty;
    public Guid? ProjectId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public decimal RetainerAmount { get; private set; }
    public BillingCycle BillingCycle { get; private set; } = BillingCycle.Monthly;
    public bool IsActive { get; private set; } = true;
    public string? TermsAndConditions { get; private set; }

    // Navigation
    public virtual Project? Project { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    private ServiceContract() { }

    public ServiceContract(
        Guid id,
        Guid tenantId,
        string contractNumber,
        Guid clientId,
        string clientName,
        string title,
        DateTime startDate,
        DateTime endDate,
        decimal retainerAmount,
        BillingCycle billingCycle = BillingCycle.Monthly,
        Guid? projectId = null,
        string? termsAndConditions = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ContractNumber = string.IsNullOrWhiteSpace(contractNumber) ? throw new ArgumentException("Contract number required.", nameof(contractNumber)) : contractNumber.Trim().ToUpperInvariant();
        ClientId = clientId;
        ClientName = string.IsNullOrWhiteSpace(clientName) ? throw new ArgumentException("Client name required.", nameof(clientName)) : clientName.Trim();
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Title required.", nameof(title)) : title.Trim();
        StartDate = startDate;
        EndDate = endDate >= startDate ? endDate : throw new ArgumentException("End date cannot precede start date.", nameof(endDate));
        RetainerAmount = retainerAmount < 0 ? throw new ArgumentOutOfRangeException(nameof(retainerAmount), "Retainer cannot be negative.") : retainerAmount;
        BillingCycle = billingCycle;
        ProjectId = projectId;
        TermsAndConditions = termsAndConditions?.Trim();
        IsActive = true;
    }

    public void Terminate()
    {
        IsActive = false;
    }

    public void Renew(DateTime newEndDate, decimal? newRetainerAmount = null)
    {
        if (newEndDate <= EndDate)
            throw new ArgumentException("Renewal end date must be after current end date.", nameof(newEndDate));

        EndDate = newEndDate;
        if (newRetainerAmount.HasValue && newRetainerAmount.Value >= 0)
        {
            RetainerAmount = newRetainerAmount.Value;
        }
        IsActive = true;
    }
}
