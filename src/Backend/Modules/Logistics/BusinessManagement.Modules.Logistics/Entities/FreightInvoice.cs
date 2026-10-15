using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class FreightInvoice : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string InvoiceNumber { get; private set; } = string.Empty;

    public Guid TripId { get; private set; }
    public string TripNumber { get; private set; } = string.Empty;

    public Guid CustomerPartyId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;

    public DateTime InvoiceDate { get; private set; }
    public decimal BaseFreightRate { get; private set; }
    public decimal FuelSurcharge { get; private set; }
    public decimal TollCharges { get; private set; }
    public decimal LoadingUnloadingCharges { get; private set; }
    public decimal DetentionCharges { get; private set; }
    public decimal TotalFreightAmount { get; private set; }

    public bool IsInvoiced { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected FreightInvoice() : base(Guid.NewGuid()) { }

    public FreightInvoice(
        Guid id,
        Guid tenantId,
        string invoiceNumber,
        Guid tripId,
        string tripNumber,
        Guid customerPartyId,
        string customerName,
        DateTime invoiceDate,
        decimal baseFreightRate,
        decimal fuelSurcharge = 0,
        decimal tollCharges = 0,
        decimal loadingUnloadingCharges = 0,
        decimal detentionCharges = 0,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        InvoiceNumber = invoiceNumber;
        TripId = tripId;
        TripNumber = tripNumber;
        CustomerPartyId = customerPartyId;
        CustomerName = customerName;
        InvoiceDate = invoiceDate;
        BaseFreightRate = baseFreightRate;
        FuelSurcharge = fuelSurcharge;
        TollCharges = tollCharges;
        LoadingUnloadingCharges = loadingUnloadingCharges;
        DetentionCharges = detentionCharges;
        Notes = notes;

        RecalculateTotal();
    }

    public void RecalculateTotal()
    {
        TotalFreightAmount = BaseFreightRate + FuelSurcharge + TollCharges + LoadingUnloadingCharges + DetentionCharges;
    }

    public void MarkInvoiced(Guid salesInvoiceId)
    {
        IsInvoiced = true;
        SalesInvoiceId = salesInvoiceId;
    }

    public void UpdateCharges(
        decimal baseFreightRate,
        decimal fuelSurcharge,
        decimal tollCharges,
        decimal loadingUnloadingCharges,
        decimal detentionCharges)
    {
        BaseFreightRate = baseFreightRate;
        FuelSurcharge = fuelSurcharge;
        TollCharges = tollCharges;
        LoadingUnloadingCharges = loadingUnloadingCharges;
        DetentionCharges = detentionCharges;
        RecalculateTotal();
    }
}
