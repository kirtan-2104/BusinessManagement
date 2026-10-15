using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.RealEstate.Entities;

public class RentScheduleItem : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid LeaseId { get; private set; }
    public DateTime DueDate { get; private set; }
    public DateTime PeriodStartDate { get; private set; }
    public DateTime PeriodEndDate { get; private set; }

    public decimal RentAmount { get; private set; }
    public decimal UtilityAmount { get; private set; }
    public decimal MaintenanceAmount { get; private set; }
    public decimal TotalAmount { get; private set; }

    public bool IsInvoiced { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }
    public decimal PaidAmount { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected RentScheduleItem() : base(Guid.NewGuid()) { }

    public RentScheduleItem(
        Guid id,
        Guid tenantId,
        Guid leaseId,
        DateTime dueDate,
        DateTime periodStartDate,
        DateTime periodEndDate,
        decimal rentAmount,
        decimal utilityAmount = 0,
        decimal maintenanceAmount = 0) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        LeaseId = leaseId;
        DueDate = dueDate;
        PeriodStartDate = periodStartDate;
        PeriodEndDate = periodEndDate;
        RentAmount = rentAmount;
        UtilityAmount = utilityAmount;
        MaintenanceAmount = maintenanceAmount;
        RecalculateTotal();
    }

    public void MarkInvoiced(Guid salesInvoiceId)
    {
        IsInvoiced = true;
        SalesInvoiceId = salesInvoiceId;
    }

    public void RecordPayment(decimal amount)
    {
        PaidAmount += amount;
    }

    public void UpdateAdditionalCharges(decimal utilityAmount, decimal maintenanceAmount)
    {
        UtilityAmount = utilityAmount;
        MaintenanceAmount = maintenanceAmount;
        RecalculateTotal();
    }

    public void RecalculateTotal()
    {
        TotalAmount = RentAmount + UtilityAmount + MaintenanceAmount;
    }
}
