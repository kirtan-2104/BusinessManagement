using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Trade.Entities;

public class CustomsDeclaration : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public CustomsDeclaration() : base(Guid.NewGuid()) { }
    public CustomsDeclaration(Guid id) : base(id == Guid.Empty ? Guid.NewGuid() : id) { }

    public Guid TenantId { get; set; }
    public string DeclarationNumber { get; set; } = string.Empty;
    public CustomsDeclarationType DeclarationType { get; set; }
    public DateTime FilingDate { get; set; }
    public string PortOfClearance { get; set; } = string.Empty;
    public string HSCode { get; set; } = string.Empty;
    public string GoodsDescription { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public decimal AssessableValueForeignCurrency { get; set; }
    public decimal ExchangeRate { get; set; } = 1.0m;
    public decimal AssessableValueLocalCurrency { get; set; }
    public decimal BasicCustomsDutyRate { get; set; } // % e.g. 7.5%
    public decimal BasicCustomsDutyAmount { get; set; }
    public decimal SocialWelfareSurchargeRate { get; set; } = 10.0m; // 10% of BCD
    public decimal SocialWelfareSurchargeAmount { get; set; }
    public decimal IGSTRate { get; set; } = 18.0m; // 18% on (Assessable + BCD + SWS)
    public decimal IGSTAmount { get; set; }
    public decimal AntiDumpingDutyAmount { get; set; }
    public decimal TotalDutyPayable { get; set; }
    public string? DutyPaymentReference { get; set; }
    public DateTime? DutyPaidDate { get; set; }
    public DateTime? ClearedDate { get; set; }
    public CustomsClearanceStatus Status { get; set; }
    public string? InspectorRemarks { get; set; }
    public Guid? ConsignmentId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public void CalculateDuty()
    {
        AssessableValueLocalCurrency = Math.Round(AssessableValueForeignCurrency * ExchangeRate, 2, MidpointRounding.AwayFromZero);
        
        BasicCustomsDutyAmount = Math.Round(AssessableValueLocalCurrency * (BasicCustomsDutyRate / 100m), 2, MidpointRounding.AwayFromZero);
        
        SocialWelfareSurchargeAmount = Math.Round(BasicCustomsDutyAmount * (SocialWelfareSurchargeRate / 100m), 2, MidpointRounding.AwayFromZero);
        
        var igstTaxableBase = AssessableValueLocalCurrency + BasicCustomsDutyAmount + SocialWelfareSurchargeAmount;
        IGSTAmount = Math.Round(igstTaxableBase * (IGSTRate / 100m), 2, MidpointRounding.AwayFromZero);
        
        TotalDutyPayable = Math.Round(BasicCustomsDutyAmount + SocialWelfareSurchargeAmount + IGSTAmount + AntiDumpingDutyAmount, 2, MidpointRounding.AwayFromZero);
    }

    public void PayDuty(string paymentReference, DateTime paidDate)
    {
        if (Status != CustomsClearanceStatus.PendingFiling && Status != CustomsClearanceStatus.UnderAssessment)
            throw new InvalidOperationException($"Cannot pay duty in status {Status}");

        DutyPaymentReference = paymentReference;
        DutyPaidDate = paidDate;
        Status = CustomsClearanceStatus.DutyPaid;
    }

    public void GrantClearance(string remarks, DateTime clearedDate)
    {
        if (Status != CustomsClearanceStatus.DutyPaid)
            throw new InvalidOperationException($"Cannot grant clearance before duty is paid. Current status: {Status}");

        InspectorRemarks = remarks;
        ClearedDate = clearedDate;
        Status = DeclarationType == CustomsDeclarationType.BillOfEntry 
            ? CustomsClearanceStatus.ClearedForHomeConsumption 
            : CustomsClearanceStatus.ExportClearanceGranted;
    }
}
