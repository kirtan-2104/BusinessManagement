using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class HarvestLot : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string LotNumber { get; private set; } = string.Empty;

    public Guid CropSeasonId { get; private set; }
    public string CropSeasonName { get; private set; } = string.Empty;

    public Guid CommodityId { get; private set; }
    public string CommodityName { get; private set; } = string.Empty;

    public Guid FarmerPartyId { get; private set; }
    public string FarmerName { get; private set; } = string.Empty;
    public DateTime HarvestDate { get; private set; }

    public Guid? WeighbridgeTicketId { get; private set; }
    public string? WeighbridgeTicketNumber { get; private set; }

    public decimal NetWeightKg { get; private set; }
    public decimal MoisturePercentage { get; private set; }
    public QualityGrade QualityGrade { get; private set; } = QualityGrade.FAQ;

    public decimal AgreedPricePerKg { get; private set; }
    public decimal TotalProcurementAmount { get; private set; }

    public LotStatus Status { get; private set; } = LotStatus.Received;

    public Guid? StorageBinId { get; private set; }
    public string? StorageBinCode { get; private set; }

    public string? QualityInspectorRemarks { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected HarvestLot() : base(Guid.NewGuid()) { }

    public HarvestLot(
        Guid id,
        Guid tenantId,
        string lotNumber,
        Guid cropSeasonId,
        string cropSeasonName,
        Guid commodityId,
        string commodityName,
        Guid farmerPartyId,
        string farmerName,
        DateTime harvestDate,
        decimal netWeightKg,
        decimal agreedPricePerKg,
        decimal moisturePercentage = 0,
        QualityGrade qualityGrade = QualityGrade.FAQ,
        Guid? weighbridgeTicketId = null,
        string? weighbridgeTicketNumber = null,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        LotNumber = lotNumber;
        CropSeasonId = cropSeasonId;
        CropSeasonName = cropSeasonName;
        CommodityId = commodityId;
        CommodityName = commodityName;
        FarmerPartyId = farmerPartyId;
        FarmerName = farmerName;
        HarvestDate = harvestDate;
        NetWeightKg = netWeightKg;
        AgreedPricePerKg = agreedPricePerKg;
        TotalProcurementAmount = Math.Round(netWeightKg * agreedPricePerKg, 2, MidpointRounding.AwayFromZero);
        MoisturePercentage = moisturePercentage;
        QualityGrade = qualityGrade;
        WeighbridgeTicketId = weighbridgeTicketId;
        WeighbridgeTicketNumber = weighbridgeTicketNumber;
        Notes = notes;
        Status = LotStatus.Received;
    }

    public void InspectQuality(decimal moisturePercentage, QualityGrade grade, string? inspectorRemarks)
    {
        MoisturePercentage = moisturePercentage;
        QualityGrade = grade;
        QualityInspectorRemarks = inspectorRemarks;
        Status = LotStatus.QualityInspected;
    }

    public void AllocateStorage(Guid storageBinId, string storageBinCode)
    {
        StorageBinId = storageBinId;
        StorageBinCode = storageBinCode;
        Status = LotStatus.InStorage;
    }

    public void MarkProcessed()
    {
        Status = LotStatus.Processed;
    }

    public void MarkDispatched()
    {
        Status = LotStatus.Dispatched;
    }
}
