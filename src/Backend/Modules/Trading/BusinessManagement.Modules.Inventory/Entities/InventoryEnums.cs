namespace BusinessManagement.Modules.Inventory.Entities;

public enum TransferStatus
{
    Completed = 1,
    Cancelled = 2
}

public enum AdjustmentStatus
{
    Completed = 1,
    Cancelled = 2
}

public enum AdjustmentReason
{
    PhysicalCountDiscrepancy = 1,
    Damage = 2,
    Shrinkage = 3,
    QualityDegradation = 4,
    FoundStock = 5,
    Expired = 6,
    Other = 7
}
