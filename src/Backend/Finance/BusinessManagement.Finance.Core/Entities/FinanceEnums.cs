namespace BusinessManagement.Finance.Core.Entities;

public enum AccountClassification
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}

public enum AccountCategory
{
    BankAndCash = 1,
    AccountsReceivable = 2,
    Inventory = 3,
    CurrentAsset = 4,
    FixedAsset = 5,
    AccountsPayable = 6,
    CurrentLiability = 7,
    LongTermLiability = 8,
    EquityCapital = 9,
    RetainedEarnings = 10,
    OperatingRevenue = 11,
    OtherIncome = 12,
    CostOfGoodsSold = 13,
    OperatingExpense = 14,
    TaxExpense = 15
}

public enum FiscalPeriodStatus
{
    Open = 1,
    Closed = 2,
    Locked = 3
}

public enum JournalEntryStatus
{
    Draft = 0,
    Posted = 1,
    Reversed = 2
}

public enum JournalSourceType
{
    Manual = 0,
    SalesInvoice = 1,
    PurchaseBill = 2,
    CustomerReceipt = 3,
    SupplierPayment = 4,
    Expense = 5,
    InventoryAdjustment = 6,
    OpeningBalance = 7
}
