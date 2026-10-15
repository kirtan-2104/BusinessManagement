using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.RealEstate.Entities;

public class Property : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<PropertyUnit> _units = new();

    public Guid TenantId { get; set; }
    public string PropertyCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public PropertyType Type { get; private set; } = PropertyType.Commercial;
    public string Address { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public decimal TotalAreaSqFt { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<PropertyUnit> Units => _units.AsReadOnly();

    public int TotalUnits => _units.Count;
    public int OccupiedUnits => _units.Count(u => u.Status == UnitStatus.Occupied);
    public decimal OccupancyRatePercentage => TotalUnits > 0
        ? Math.Round(((decimal)OccupiedUnits / TotalUnits) * 100m, 2)
        : 0;

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected Property() : base(Guid.NewGuid()) { }

    public Property(
        Guid id,
        Guid tenantId,
        string propertyCode,
        string name,
        PropertyType type,
        string address,
        string city,
        string state,
        string postalCode,
        string country,
        decimal totalAreaSqFt,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        PropertyCode = propertyCode;
        Name = name;
        Type = type;
        Address = address;
        City = city;
        State = state;
        PostalCode = postalCode;
        Country = country;
        TotalAreaSqFt = totalAreaSqFt;
        Notes = notes;
    }

    public PropertyUnit AddUnit(
        string unitNumber,
        int floorNumber,
        UnitType unitType,
        decimal areaSqFt,
        decimal baseRentAmount,
        string? notes = null,
        Guid? unitId = null)
    {
        var unit = new PropertyUnit(
            unitId ?? Guid.NewGuid(),
            TenantId,
            Id,
            unitNumber,
            floorNumber,
            unitType,
            areaSqFt,
            baseRentAmount,
            notes
        );
        _units.Add(unit);
        return unit;
    }

    public void RemoveUnit(Guid unitId)
    {
        var unit = _units.FirstOrDefault(u => u.Id == unitId);
        if (unit != null && unit.Status != UnitStatus.Occupied)
        {
            _units.Remove(unit);
        }
    }

    public void UpdateDetails(
        string name,
        PropertyType type,
        string address,
        string city,
        string state,
        string postalCode,
        string country,
        decimal totalAreaSqFt,
        string? notes)
    {
        Name = name;
        Type = type;
        Address = address;
        City = city;
        State = state;
        PostalCode = postalCode;
        Country = country;
        TotalAreaSqFt = totalAreaSqFt;
        Notes = notes;
    }
}
