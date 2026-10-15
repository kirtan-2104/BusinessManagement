namespace BusinessManagement.Modules.Logistics.Entities;

public enum VehicleType
{
    Truck = 1,
    Trailer = 2,
    Van = 3,
    ContainerCarrier = 4,
    Tanker = 5,
    Flatbed = 6
}

public enum VehicleStatus
{
    Available = 1,
    Dispatched = 2,
    InMaintenance = 3,
    Decommissioned = 4
}

public enum DriverStatus
{
    Available = 1,
    OnTrip = 2,
    OnLeave = 3,
    Suspended = 4
}

public enum LicenseType
{
    HeavyCommercial = 1,
    MediumCommercial = 2,
    LightCommercial = 3
}

public enum TripStatus
{
    Planned = 1,
    Dispatched = 2,
    InTransit = 3,
    Arrived = 4,
    Delivered = 5,
    Completed = 6,
    Cancelled = 7
}

public enum StopType
{
    Pickup = 1,
    Delivery = 2,
    Waypoint = 3
}

public enum StopStatus
{
    Pending = 1,
    Reached = 2,
    Completed = 3,
    Skipped = 4
}

public enum FuelType
{
    Diesel = 1,
    Electric = 2,
    CNG = 3,
    Petrol = 4
}
