namespace BusinessManagement.Modules.RealEstate.Entities;

public enum PropertyType
{
    Commercial = 1,
    Residential = 2,
    Industrial = 3,
    MixedUse = 4,
    Land = 5
}

public enum UnitType
{
    Office = 1,
    RetailShop = 2,
    Apartment = 3,
    Warehouse = 4,
    ParkingBay = 5
}

public enum UnitStatus
{
    Available = 1,
    Occupied = 2,
    Reserved = 3,
    UnderMaintenance = 4
}

public enum LeaseStatus
{
    Draft = 1,
    Active = 2,
    Terminated = 3,
    Expired = 4
}

public enum RentFrequency
{
    Monthly = 1,
    Quarterly = 2,
    Annually = 3
}

public enum MaintenancePriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Emergency = 4
}

public enum MaintenanceStatus
{
    Reported = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum UtilityType
{
    Electricity = 1,
    Water = 2,
    Gas = 3,
    Internet = 4
}
