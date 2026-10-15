namespace BusinessManagement.Modules.Agriculture.Entities;

public enum SeasonType
{
    Kharif = 1,
    Rabi = 2,
    Zaid = 3,
    Spring = 4,
    Summer = 5,
    Autumn = 6
}

public enum CommodityCategory
{
    Grains = 1,
    Pulses = 2,
    Oilseeds = 3,
    Spices = 4,
    FruitsAndVegetables = 5,
    CashCrops = 6
}

public enum QualityGrade
{
    GradeA = 1,
    GradeB = 2,
    GradeC = 3,
    FAQ = 4, // Fair Average Quality
    Rejected = 5
}

public enum LotStatus
{
    Received = 1,
    QualityInspected = 2,
    InStorage = 3,
    Processed = 4,
    Dispatched = 5
}

public enum StorageType
{
    DryWarehouse = 1,
    ColdStorage = 2,
    GrainSilo = 3,
    ControlledAtmosphere = 4
}

public enum StorageCondition
{
    Optimal = 1,
    Warning = 2,
    Critical = 3
}
