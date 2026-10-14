namespace BusinessManagement.Platform.Subscriptions.Enums;

public enum PlanTier
{
    Starter = 1,
    Professional = 2,
    Enterprise = 3
}

public enum SubscriptionStatus
{
    Trial = 1,
    Active = 2,
    PastDue = 3,
    Cancelled = 4,
    Suspended = 5,
    Expired = 6
}

public enum BillingCycle
{
    Monthly = 1,
    Annual = 2
}

public enum InvoiceStatus
{
    Pending = 1,
    Paid = 2,
    Failed = 3,
    Void = 4
}
