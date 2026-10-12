namespace BusinessManagement.Modules.Inventory.Entities;

public enum MovementType
{
    PurchaseReceipt = 1,
    SalesIssue = 2,
    TransferIn = 3,
    TransferOut = 4,
    Adjustment = 5,
    OpeningBalance = 6,
    Return = 7
}
