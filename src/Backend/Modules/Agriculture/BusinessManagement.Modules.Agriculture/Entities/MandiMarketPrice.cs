using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class MandiMarketPrice : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string MandiMarketName { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;

    public Guid CommodityId { get; private set; }
    public string CommodityName { get; private set; } = string.Empty;
    public QualityGrade QualityGrade { get; private set; } = QualityGrade.FAQ;

    public DateTime PriceDate { get; private set; }
    public decimal MinPricePerQuintal { get; private set; }
    public decimal MaxPricePerQuintal { get; private set; }
    public decimal ModalPricePerQuintal { get; private set; }
    public decimal ArrivalsQuantityMT { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected MandiMarketPrice() : base(Guid.NewGuid()) { }

    public MandiMarketPrice(
        Guid id,
        Guid tenantId,
        string mandiMarketName,
        string state,
        Guid commodityId,
        string commodityName,
        QualityGrade qualityGrade,
        DateTime priceDate,
        decimal minPricePerQuintal,
        decimal maxPricePerQuintal,
        decimal modalPricePerQuintal,
        decimal arrivalsQuantityMT) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        MandiMarketName = mandiMarketName;
        State = state;
        CommodityId = commodityId;
        CommodityName = commodityName;
        QualityGrade = qualityGrade;
        PriceDate = priceDate;
        MinPricePerQuintal = minPricePerQuintal;
        MaxPricePerQuintal = maxPricePerQuintal;
        ModalPricePerQuintal = modalPricePerQuintal;
        ArrivalsQuantityMT = arrivalsQuantityMT;
    }
}
