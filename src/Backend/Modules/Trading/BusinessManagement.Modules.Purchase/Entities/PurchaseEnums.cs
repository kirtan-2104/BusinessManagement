namespace BusinessManagement.Modules.Purchase.Entities;

public enum PurchaseOrderStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    PartiallyReceived = 4,
    Received = 5,
    Cancelled = 6
}

public enum GoodsReceiptStatus
{
    Draft = 1,
    Inspected = 2,
    Posted = 3,
    Cancelled = 4
}

public enum PurchaseBillStatus
{
    Draft = 1,
    Posted = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Cancelled = 5
}
