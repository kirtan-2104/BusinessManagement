namespace BusinessManagement.Modules.Retail.Entities;

public enum ShiftStatus
{
    Open = 1,
    Closed = 2
}

public enum PosTransactionStatus
{
    Completed = 1,
    Voided = 2,
    Refunded = 3
}

public enum PosPaymentMethod
{
    Cash = 1,
    Card = 2,
    UPI = 3,
    LoyaltyPoints = 4,
    StoreCredit = 5
}

public enum PromotionType
{
    PercentageDiscount = 1,
    FlatDiscount = 2
}
