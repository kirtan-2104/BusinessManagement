namespace BusinessManagement.Modules.Sales.Entities;

public enum SalesOrderStatus
{
    Draft = 1,
    Confirmed = 2,
    PartiallyDelivered = 3,
    Delivered = 4,
    PartiallyInvoiced = 5,
    Invoiced = 6,
    Cancelled = 7
}

public enum DeliveryStatus
{
    Draft = 1,
    Dispatched = 2,
    Cancelled = 3
}

public enum SalesInvoiceStatus
{
    Draft = 1,
    Posted = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Cancelled = 5
}

public enum SalesReturnStatus
{
    Draft = 1,
    Completed = 2,
    Cancelled = 3
}
