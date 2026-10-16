using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Trade.Entities;

public class ShippingConsignment : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public ShippingConsignment() : base(Guid.NewGuid()) { }
    public ShippingConsignment(Guid id) : base(id == Guid.Empty ? Guid.NewGuid() : id) { }

    public Guid TenantId { get; set; }
    public string ConsignmentNumber { get; set; } = string.Empty;
    public TradeDirection Direction { get; set; }
    public string BillOfLadingOrAWB { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public string VesselOrFlightNumber { get; set; } = string.Empty;
    public string PortOfLoading { get; set; } = string.Empty;
    public string PortOfDischarge { get; set; } = string.Empty;
    public DateTime EstimatedDepartureDate { get; set; }
    public DateTime? ActualDepartureDate { get; set; }
    public DateTime EstimatedArrivalDate { get; set; }
    public DateTime? ActualArrivalDate { get; set; }
    public Incoterm Incoterm { get; set; }
    public decimal GrossWeightKg { get; set; }
    public decimal VolumeCbm { get; set; }
    public Guid? LetterOfCreditId { get; set; }
    public Guid? CustomsDeclarationId { get; set; }
    public ConsignmentStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public List<ShippingContainer> Containers { get; set; } = new();

    public void MarkDeparted(DateTime departureDate)
    {
        ActualDepartureDate = departureDate;
        Status = ConsignmentStatus.InTransit;
    }

    public void MarkArrivedAtPort(DateTime arrivalDate)
    {
        ActualArrivalDate = arrivalDate;
        Status = ConsignmentStatus.ArrivedPort;
    }

    public void MarkCustomsCleared()
    {
        Status = ConsignmentStatus.CustomsCleared;
    }

    public void MarkDelivered()
    {
        Status = ConsignmentStatus.Delivered;
    }
}
