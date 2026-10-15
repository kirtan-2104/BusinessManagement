using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.RealEstate.Entities;

public class UtilityMeterReading : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid PropertyId { get; private set; }
    public string PropertyName { get; private set; } = string.Empty;
    public Guid UnitId { get; private set; }
    public string UnitNumber { get; private set; } = string.Empty;
    public UtilityType UtilityType { get; private set; } = UtilityType.Electricity;

    public DateTime ReadingDate { get; private set; }
    public decimal PreviousReading { get; private set; }
    public decimal CurrentReading { get; private set; }
    public decimal ConsumptionUnits { get; private set; }
    public decimal RatePerUnit { get; private set; }
    public decimal TotalUtilityCost { get; private set; }

    public bool IsInvoiced { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected UtilityMeterReading() : base(Guid.NewGuid()) { }

    public UtilityMeterReading(
        Guid id,
        Guid tenantId,
        Guid propertyId,
        string propertyName,
        Guid unitId,
        string unitNumber,
        UtilityType utilityType,
        DateTime readingDate,
        decimal previousReading,
        decimal currentReading,
        decimal ratePerUnit) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        PropertyId = propertyId;
        PropertyName = propertyName;
        UnitId = unitId;
        UnitNumber = unitNumber;
        UtilityType = utilityType;
        ReadingDate = readingDate;
        PreviousReading = previousReading;
        CurrentReading = currentReading;
        RatePerUnit = ratePerUnit;

        Recalculate();
    }

    public void Recalculate()
    {
        ConsumptionUnits = Math.Max(0, CurrentReading - PreviousReading);
        TotalUtilityCost = Math.Round(ConsumptionUnits * RatePerUnit, 2, MidpointRounding.AwayFromZero);
    }

    public void UpdateReading(decimal previousReading, decimal currentReading, decimal ratePerUnit)
    {
        PreviousReading = previousReading;
        CurrentReading = currentReading;
        RatePerUnit = ratePerUnit;
        Recalculate();
    }

    public void MarkInvoiced(Guid salesInvoiceId)
    {
        IsInvoiced = true;
        SalesInvoiceId = salesInvoiceId;
    }
}
