using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Trade.Entities;

public class LetterOfCredit : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public LetterOfCredit() : base(Guid.NewGuid()) { }
    public LetterOfCredit(Guid id) : base(id == Guid.Empty ? Guid.NewGuid() : id) { }

    public Guid TenantId { get; set; }
    public string LCNumber { get; set; } = string.Empty;
    public TradeDirection Direction { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public string IssuingBank { get; set; } = string.Empty;
    public string AdvisingBank { get; set; } = string.Empty;
    public Guid ApplicantPartyId { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public Guid BeneficiaryPartyId { get; set; }
    public string BeneficiaryName { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public decimal Amount { get; set; }
    public decimal UtilizedAmount { get; set; }
    public LetterOfCreditStatus Status { get; set; }
    public int TenorDays { get; set; }
    public bool IsRevolving { get; set; }
    public string? TermsAndConditions { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public decimal RemainingAmount => Math.Round(Amount - UtilizedAmount, 2, MidpointRounding.AwayFromZero);

    public void Issue()
    {
        if (Status != LetterOfCreditStatus.Draft && Status != LetterOfCreditStatus.Applied)
            throw new InvalidOperationException($"Cannot issue LC from status {Status}");

        Status = LetterOfCreditStatus.Issued;
    }

    public void Utilize(decimal drawingAmount)
    {
        if (drawingAmount <= 0)
            throw new ArgumentException("Drawing amount must be positive", nameof(drawingAmount));

        if (Status != LetterOfCreditStatus.Issued && Status != LetterOfCreditStatus.Negotiated)
            throw new InvalidOperationException($"Cannot utilize LC in status {Status}");

        var newUtilized = Math.Round(UtilizedAmount + drawingAmount, 2, MidpointRounding.AwayFromZero);
        if (newUtilized > Amount)
            throw new InvalidOperationException($"Drawing amount {drawingAmount} exceeds remaining LC balance {RemainingAmount}");

        UtilizedAmount = newUtilized;
        Status = LetterOfCreditStatus.Negotiated;
    }

    public void Settle()
    {
        if (Status != LetterOfCreditStatus.Issued && Status != LetterOfCreditStatus.Negotiated)
            throw new InvalidOperationException($"Cannot settle LC in status {Status}");

        Status = LetterOfCreditStatus.Settled;
    }

    public void Expire()
    {
        if (Status == LetterOfCreditStatus.Settled || Status == LetterOfCreditStatus.Cancelled)
            throw new InvalidOperationException($"Cannot expire LC in status {Status}");

        Status = LetterOfCreditStatus.Expired;
    }

    public void Cancel(string reason)
    {
        if (Status == LetterOfCreditStatus.Settled)
            throw new InvalidOperationException("Cannot cancel an already settled LC");

        Status = LetterOfCreditStatus.Cancelled;
        TermsAndConditions = (TermsAndConditions ?? "") + $" [Cancelled: {reason}]";
    }
}
