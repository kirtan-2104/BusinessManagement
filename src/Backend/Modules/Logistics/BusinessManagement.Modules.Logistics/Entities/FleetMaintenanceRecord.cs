using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class FleetMaintenanceRecord : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid VehicleId { get; private set; }
    public string VehicleNumber { get; private set; } = string.Empty;

    public DateTime MaintenanceDate { get; private set; }
    public string ServiceType { get; private set; } = string.Empty;
    public decimal Cost { get; private set; }
    public decimal OdometerKm { get; private set; }

    public string ServiceProviderName { get; private set; } = string.Empty;
    public string? InvoiceNumber { get; private set; }
    public string? Description { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected FleetMaintenanceRecord() : base(Guid.NewGuid()) { }

    public FleetMaintenanceRecord(
        Guid id,
        Guid tenantId,
        Guid vehicleId,
        string vehicleNumber,
        DateTime maintenanceDate,
        string serviceType,
        decimal cost,
        decimal odometerKm,
        string serviceProviderName,
        string? invoiceNumber = null,
        string? description = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        VehicleId = vehicleId;
        VehicleNumber = vehicleNumber;
        MaintenanceDate = maintenanceDate;
        ServiceType = serviceType;
        Cost = cost;
        OdometerKm = odometerKm;
        ServiceProviderName = serviceProviderName;
        InvoiceNumber = invoiceNumber;
        Description = description;
    }
}
