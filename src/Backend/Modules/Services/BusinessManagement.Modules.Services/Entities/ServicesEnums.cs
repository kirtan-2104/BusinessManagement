namespace BusinessManagement.Modules.Services.Entities;

public enum ProjectType
{
    TimeAndMaterials = 1,
    FixedPrice = 2,
    Retainer = 3
}

public enum ProjectStatus
{
    Planning = 1,
    Active = 2,
    OnHold = 3,
    Completed = 4,
    Cancelled = 5
}

public enum MilestoneStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
    Billed = 4
}

public enum TimesheetStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Billed = 5
}

public enum BillingCycle
{
    Monthly = 1,
    Quarterly = 2,
    Annual = 3
}

public enum ExpenseClaimStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Billed = 5
}
