using BusinessManagement.Modules.RealEstate.Entities;

namespace BusinessManagement.Modules.RealEstate.DTOs;

public record CreatePropertyUnitRequest(
    string UnitNumber,
    int FloorNumber,
    UnitType UnitType,
    decimal AreaSqFt,
    decimal BaseRentAmount,
    string? Notes = null
);

public record UpdatePropertyUnitRequest(
    string UnitNumber,
    int FloorNumber,
    UnitType UnitType,
    decimal AreaSqFt,
    decimal BaseRentAmount,
    string? Notes = null
);

public record CreatePropertyRequest(
    string PropertyCode,
    string Name,
    PropertyType Type,
    string Address,
    string City,
    string State,
    string PostalCode,
    string Country,
    decimal TotalAreaSqFt,
    string? Notes = null,
    List<CreatePropertyUnitRequest>? Units = null
);

public record UpdatePropertyRequest(
    string Name,
    PropertyType Type,
    string Address,
    string City,
    string State,
    string PostalCode,
    string Country,
    decimal TotalAreaSqFt,
    string? Notes = null
);

public record PropertyUnitDto(
    Guid Id,
    Guid PropertyId,
    string UnitNumber,
    int FloorNumber,
    UnitType UnitType,
    decimal AreaSqFt,
    decimal BaseRentAmount,
    UnitStatus Status,
    Guid? CurrentTenantPartyId,
    string? CurrentTenantName,
    Guid? CurrentLeaseId,
    string? Notes
);

public record PropertyDto(
    Guid Id,
    string PropertyCode,
    string Name,
    PropertyType Type,
    string Address,
    string City,
    string State,
    string PostalCode,
    string Country,
    decimal TotalAreaSqFt,
    int TotalUnits,
    int OccupiedUnits,
    decimal OccupancyRatePercentage,
    string? Notes,
    List<PropertyUnitDto> Units
);
