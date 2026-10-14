namespace BusinessManagement.Modules.Manufacturing.Entities;

public enum ProductionOrderStatus
{
    Draft = 1,
    Planned = 2,
    Released = 3,
    InProduction = 4,
    Completed = 5,
    Cancelled = 6
}

public enum BomStatus
{
    Draft = 1,
    Active = 2,
    Obsolete = 3
}

public enum IssueStatus
{
    Draft = 1,
    Issued = 2
}
