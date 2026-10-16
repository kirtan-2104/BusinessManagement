using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Trade.Entities;

public class ShippingContainer : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public ShippingContainer() : base(Guid.NewGuid()) { }
    public ShippingContainer(Guid id) : base(id == Guid.Empty ? Guid.NewGuid() : id) { }

    public Guid TenantId { get; set; }
    public Guid ShippingConsignmentId { get; set; }
    public string ContainerNumber { get; set; } = string.Empty;
    public ContainerType Type { get; set; }
    public string SealNumber { get; set; } = string.Empty;
    public decimal PayloadWeightKg { get; set; }
    public decimal TareWeightKg { get; set; }
    public ContainerStatus Status { get; set; }
    public string CurrentLocation { get; set; } = string.Empty;
    public DateTime LastStatusUpdateUtc { get; set; } = DateTime.UtcNow;
    public string? StatusNotes { get; set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public void UpdateStatus(ContainerStatus status, string location, string? notes = null)
    {
        Status = status;
        CurrentLocation = location;
        LastStatusUpdateUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            StatusNotes = notes;
        }
    }
}
