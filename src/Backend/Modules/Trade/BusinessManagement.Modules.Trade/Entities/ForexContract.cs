using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Trade.Entities;

public class ForexContract : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public ForexContract() : base(Guid.NewGuid()) { }
    public ForexContract(Guid id) : base(id == Guid.Empty ? Guid.NewGuid() : id) { }

    public Guid TenantId { get; set; }
    public string ContractReference { get; set; } = string.Empty;
    public HedgingType Type { get; set; }
    public string BaseCurrency { get; set; } = "USD";
    public string QuoteCurrency { get; set; } = "INR";
    public decimal NotionalAmount { get; set; }
    public decimal ContractExchangeRate { get; set; }
    public DateTime ValueDate { get; set; }
    public decimal CurrentMarketSpotRate { get; set; }
    public decimal UnrealizedGainLoss { get; set; }
    public decimal RealizedGainLoss { get; set; }
    public bool IsSettled { get; set; }
    public DateTime? SettledDate { get; set; }
    public Guid? LetterOfCreditId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public void RevalueMarkToMarket(decimal spotRate)
    {
        if (IsSettled)
            throw new InvalidOperationException("Cannot revalue an already settled forex contract");

        CurrentMarketSpotRate = spotRate;
        UnrealizedGainLoss = Math.Round((spotRate - ContractExchangeRate) * NotionalAmount, 2, MidpointRounding.AwayFromZero);
    }

    public void Settle(decimal finalSettlementRate, DateTime settledDate)
    {
        if (IsSettled)
            throw new InvalidOperationException("Contract is already settled");

        CurrentMarketSpotRate = finalSettlementRate;
        RealizedGainLoss = Math.Round((finalSettlementRate - ContractExchangeRate) * NotionalAmount, 2, MidpointRounding.AwayFromZero);
        UnrealizedGainLoss = 0m;
        IsSettled = true;
        SettledDate = settledDate;
    }
}
