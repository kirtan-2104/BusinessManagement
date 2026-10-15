using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class WeighbridgeTicket : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public string VehicleNumber { get; private set; } = string.Empty;
    public string DriverName { get; private set; } = string.Empty;

    public decimal GrossWeightKg { get; private set; }
    public decimal TareWeightKg { get; private set; }
    public decimal NetWeightKg => Math.Max(0, GrossWeightKg - TareWeightKg);

    public string WeighmasterName { get; private set; } = string.Empty;
    public DateTime TicketTime { get; private set; }
    public string? Remarks { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected WeighbridgeTicket() : base(Guid.NewGuid()) { }

    public WeighbridgeTicket(
        Guid id,
        Guid tenantId,
        string ticketNumber,
        string vehicleNumber,
        string driverName,
        decimal grossWeightKg,
        decimal tareWeightKg,
        string weighmasterName,
        DateTime ticketTime,
        string? remarks = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        TicketNumber = ticketNumber;
        VehicleNumber = vehicleNumber;
        DriverName = driverName;
        GrossWeightKg = grossWeightKg;
        TareWeightKg = tareWeightKg;
        WeighmasterName = weighmasterName;
        TicketTime = ticketTime;
        Remarks = remarks;
    }

    public void UpdateTareWeight(decimal tareWeightKg)
    {
        if (tareWeightKg > GrossWeightKg)
        {
            throw new InvalidOperationException("Tare weight cannot exceed gross weight.");
        }
        TareWeightKg = tareWeightKg;
    }
}
