using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.RealEstate.Entities;

public class PropertyUnit : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid PropertyId { get; private set; }
    public string UnitNumber { get; private set; } = string.Empty;
    public int FloorNumber { get; private set; }
    public UnitType UnitType { get; private set; } = UnitType.Office;
    public decimal AreaSqFt { get; private set; }
    public decimal BaseRentAmount { get; private set; }
    public UnitStatus Status { get; private set; } = UnitStatus.Available;

    public Guid? CurrentTenantPartyId { get; private set; }
    public string? CurrentTenantName { get; private set; }
    public Guid? CurrentLeaseId { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected PropertyUnit() : base(Guid.NewGuid()) { }

    public PropertyUnit(
        Guid id,
        Guid tenantId,
        Guid propertyId,
        string unitNumber,
        int floorNumber,
        UnitType unitType,
        decimal areaSqFt,
        decimal baseRentAmount,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        PropertyId = propertyId;
        UnitNumber = unitNumber;
        FloorNumber = floorNumber;
        UnitType = unitType;
        AreaSqFt = areaSqFt;
        BaseRentAmount = baseRentAmount;
        Notes = notes;
        Status = UnitStatus.Available;
    }

    public void LeaseUnit(Guid tenantPartyId, string tenantName, Guid leaseId)
    {
        CurrentTenantPartyId = tenantPartyId;
        CurrentTenantName = tenantName;
        CurrentLeaseId = leaseId;
        Status = UnitStatus.Occupied;
    }

    public void VacateUnit()
    {
        CurrentTenantPartyId = null;
        CurrentTenantName = null;
        CurrentLeaseId = null;
        Status = UnitStatus.Available;
    }

    public void SetMaintenance()
    {
        Status = UnitStatus.UnderMaintenance;
    }

    public void MakeAvailable()
    {
        CurrentTenantPartyId = null;
        CurrentTenantName = null;
        CurrentLeaseId = null;
        Status = UnitStatus.Available;
    }

    public void Reserve()
    {
        Status = UnitStatus.Reserved;
    }

    public void UpdateDetails(
        string unitNumber,
        int floorNumber,
        UnitType unitType,
        decimal areaSqFt,
        decimal baseRentAmount,
        string? notes)
    {
        UnitNumber = unitNumber;
        FloorNumber = floorNumber;
        UnitType = unitType;
        AreaSqFt = areaSqFt;
        BaseRentAmount = baseRentAmount;
        Notes = notes;
    }
}
