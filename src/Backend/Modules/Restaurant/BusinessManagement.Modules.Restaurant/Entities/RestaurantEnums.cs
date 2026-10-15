namespace BusinessManagement.Modules.Restaurant.Entities;

public enum DiningSectionType
{
    Indoor = 1,
    Outdoor = 2,
    Rooftop = 3,
    Bar = 4,
    PrivateDining = 5,
    DeliveryCounter = 6
}

public enum TableStatus
{
    Available = 1,
    Reserved = 2,
    Occupied = 3,
    BillRequested = 4,
    CleaningRequired = 5
}

public enum OrderType
{
    DineIn = 1,
    Takeaway = 2,
    Delivery = 3
}

public enum RestaurantOrderStatus
{
    Open = 1,
    KitchenSent = 2,
    ReadyForBilling = 3,
    Billed = 4,
    Paid = 5,
    Cancelled = 6
}

public enum KotStatus
{
    Placed = 1,
    InPreparation = 2,
    Ready = 3,
    Served = 4,
    Cancelled = 5
}

public enum PreparationStation
{
    HotKitchen = 1,
    ColdPantry = 2,
    Bar = 3,
    Bakery = 4,
    DessertStation = 5
}

public enum SplitType
{
    SplitEqually = 1,
    SplitByItems = 2
}
