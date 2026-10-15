using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class ShipmentConsignment : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string ConsignmentNumber { get; private set; } = string.Empty;
    public Guid? TripId { get; private set; }

    public Guid ConsignorPartyId { get; private set; }
    public string ConsignorName { get; private set; } = string.Empty;
    public string OriginAddress { get; private set; } = string.Empty;

    public Guid ConsigneePartyId { get; private set; }
    public string ConsigneeName { get; private set; } = string.Empty;
    public string DestinationAddress { get; private set; } = string.Empty;

    public string CargoDescription { get; private set; } = string.Empty;
    public decimal WeightKg { get; private set; }
    public decimal VolumeCbm { get; private set; }
    public decimal DeclaredValue { get; private set; }

    public Guid? SalesOrderId { get; private set; }
    public Guid? DeliveryNoteId { get; private set; }

    public bool IsDelivered { get; private set; }
    public DateTime? DeliveredAt { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected ShipmentConsignment() : base(Guid.NewGuid()) { }

    public ShipmentConsignment(
        Guid id,
        Guid tenantId,
        string consignmentNumber,
        Guid consignorPartyId,
        string consignorName,
        string originAddress,
        Guid consigneePartyId,
        string consigneeName,
        string destinationAddress,
        string cargoDescription,
        decimal weightKg,
        decimal volumeCbm,
        decimal declaredValue,
        Guid? salesOrderId = null,
        Guid? deliveryNoteId = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ConsignmentNumber = consignmentNumber;
        ConsignorPartyId = consignorPartyId;
        ConsignorName = consignorName;
        OriginAddress = originAddress;
        ConsigneePartyId = consigneePartyId;
        ConsigneeName = consigneeName;
        DestinationAddress = destinationAddress;
        CargoDescription = cargoDescription;
        WeightKg = weightKg;
        VolumeCbm = volumeCbm;
        DeclaredValue = declaredValue;
        SalesOrderId = salesOrderId;
        DeliveryNoteId = deliveryNoteId;
        IsDelivered = false;
    }

    public void AssignToTrip(Guid tripId)
    {
        TripId = tripId;
    }

    public void MarkDelivered(DateTime deliveredAt)
    {
        IsDelivered = true;
        DeliveredAt = deliveredAt;
    }
}
