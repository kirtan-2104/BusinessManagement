using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.RealEstate.Entities;

public class LeaseAgreement : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<RentScheduleItem> _scheduleItems = new();

    public Guid TenantId { get; set; }
    public string LeaseNumber { get; private set; } = string.Empty;
    public Guid PropertyId { get; private set; }
    public string PropertyName { get; private set; } = string.Empty;
    public Guid UnitId { get; private set; }
    public string UnitNumber { get; private set; } = string.Empty;
    public Guid TenantPartyId { get; private set; }
    public string TenantName { get; private set; } = string.Empty;

    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public decimal MonthlyRentAmount { get; private set; }
    public decimal SecurityDepositAmount { get; private set; }
    public bool DepositReceived { get; private set; }
    public decimal EscalationPercentage { get; private set; }
    public int BillingCycleDay { get; private set; }
    public LeaseStatus Status { get; private set; } = LeaseStatus.Draft;
    public string? Notes { get; private set; }
    public DateTime? TerminationDate { get; private set; }
    public string? TerminationReason { get; private set; }

    public IReadOnlyCollection<RentScheduleItem> ScheduleItems => _scheduleItems.AsReadOnly();

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected LeaseAgreement() : base(Guid.NewGuid()) { }

    public LeaseAgreement(
        Guid id,
        Guid tenantId,
        string leaseNumber,
        Guid propertyId,
        string propertyName,
        Guid unitId,
        string unitNumber,
        Guid tenantPartyId,
        string tenantName,
        DateTime startDate,
        DateTime endDate,
        decimal monthlyRentAmount,
        decimal securityDepositAmount = 0,
        bool depositReceived = false,
        decimal escalationPercentage = 0,
        int billingCycleDay = 1,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        LeaseNumber = leaseNumber;
        PropertyId = propertyId;
        PropertyName = propertyName;
        UnitId = unitId;
        UnitNumber = unitNumber;
        TenantPartyId = tenantPartyId;
        TenantName = tenantName;
        StartDate = startDate;
        EndDate = endDate;
        MonthlyRentAmount = monthlyRentAmount;
        SecurityDepositAmount = securityDepositAmount;
        DepositReceived = depositReceived;
        EscalationPercentage = escalationPercentage;
        BillingCycleDay = Math.Clamp(billingCycleDay, 1, 28);
        Notes = notes;
        Status = LeaseStatus.Draft;
    }

    public void Activate()
    {
        Status = LeaseStatus.Active;
    }

    public void Terminate(DateTime terminationDate, string? reason = null)
    {
        Status = LeaseStatus.Terminated;
        TerminationDate = terminationDate;
        TerminationReason = reason;
    }

    public void SetDepositReceived(bool received)
    {
        DepositReceived = received;
    }

    public List<RentScheduleItem> GenerateSchedule(int monthsAhead)
    {
        var newItems = new List<RentScheduleItem>();
        var start = _scheduleItems.Any()
            ? _scheduleItems.Max(s => s.PeriodEndDate).AddDays(1)
            : StartDate;

        for (int i = 0; i < monthsAhead; i++)
        {
            var periodStart = start.AddMonths(i);
            if (periodStart >= EndDate) break;

            var periodEnd = periodStart.AddMonths(1).AddDays(-1);
            if (periodEnd > EndDate) periodEnd = EndDate;

            var dueDate = new DateTime(periodStart.Year, periodStart.Month, BillingCycleDay);

            var item = new RentScheduleItem(
                Guid.NewGuid(),
                TenantId,
                Id,
                dueDate,
                periodStart,
                periodEnd,
                MonthlyRentAmount
            );

            _scheduleItems.Add(item);
            newItems.Add(item);
        }

        return newItems;
    }

    public void ApplyEscalation(decimal? newRentAmount = null)
    {
        if (newRentAmount.HasValue && newRentAmount.Value > 0)
        {
            MonthlyRentAmount = newRentAmount.Value;
        }
        else if (EscalationPercentage > 0)
        {
            MonthlyRentAmount += Math.Round(MonthlyRentAmount * (EscalationPercentage / 100m), 2);
        }
    }
}
