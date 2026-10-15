using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.RealEstate.Entities;

public class MaintenanceRequest : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public Guid PropertyId { get; private set; }
    public string PropertyName { get; private set; } = string.Empty;
    public Guid UnitId { get; private set; }
    public string UnitNumber { get; private set; } = string.Empty;
    public Guid? TenantPartyId { get; private set; }
    public string? TenantName { get; private set; }

    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public MaintenancePriority Priority { get; private set; } = MaintenancePriority.Medium;
    public MaintenanceStatus Status { get; private set; } = MaintenanceStatus.Reported;

    public DateTime ReportedDate { get; private set; } = DateTime.UtcNow;
    public DateTime? CompletedDate { get; private set; }
    public decimal EstimatedCost { get; private set; }
    public decimal ActualCost { get; private set; }
    public bool IsBilledToTenant { get; private set; }
    public string? ResolutionNotes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected MaintenanceRequest() : base(Guid.NewGuid()) { }

    public MaintenanceRequest(
        Guid id,
        Guid tenantId,
        string ticketNumber,
        Guid propertyId,
        string propertyName,
        Guid unitId,
        string unitNumber,
        string title,
        string description,
        MaintenancePriority priority = MaintenancePriority.Medium,
        Guid? tenantPartyId = null,
        string? tenantName = null,
        decimal estimatedCost = 0,
        bool isBilledToTenant = false) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        TicketNumber = ticketNumber;
        PropertyId = propertyId;
        PropertyName = propertyName;
        UnitId = unitId;
        UnitNumber = unitNumber;
        Title = title;
        Description = description;
        Priority = priority;
        TenantPartyId = tenantPartyId;
        TenantName = tenantName;
        EstimatedCost = estimatedCost;
        IsBilledToTenant = isBilledToTenant;
        Status = MaintenanceStatus.Reported;
        ReportedDate = DateTime.UtcNow;
    }

    public void StartWork()
    {
        if (Status == MaintenanceStatus.Reported)
        {
            Status = MaintenanceStatus.InProgress;
        }
    }

    public void Complete(decimal actualCost, string? resolutionNotes = null)
    {
        Status = MaintenanceStatus.Completed;
        ActualCost = actualCost;
        ResolutionNotes = resolutionNotes;
        CompletedDate = DateTime.UtcNow;
    }

    public void Cancel(string? reason = null)
    {
        Status = MaintenanceStatus.Cancelled;
        ResolutionNotes = reason;
        CompletedDate = DateTime.UtcNow;
    }
}
