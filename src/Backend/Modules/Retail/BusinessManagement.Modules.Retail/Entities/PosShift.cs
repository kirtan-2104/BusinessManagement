using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class PosShift : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid RegisterId { get; private set; }
    public string CashierUserId { get; private set; } = string.Empty;
    public string CashierName { get; private set; } = string.Empty;

    public decimal OpeningCash { get; private set; }
    public decimal? ClosingCash { get; private set; }
    public decimal ExpectedClosingCash { get; private set; }
    public decimal CashDifference => ClosingCash.HasValue ? ClosingCash.Value - ExpectedClosingCash : 0m;

    public decimal TotalSalesAmount { get; private set; }
    public decimal TotalCashPayments { get; private set; }
    public decimal TotalCardPayments { get; private set; }
    public decimal TotalUpiPayments { get; private set; }
    public decimal TotalLoyaltyRedeemed { get; private set; }
    public decimal TotalStoreCreditPayments { get; private set; }
    public int TotalTransactionsCount { get; private set; }

    public DateTime OpenedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public ShiftStatus Status { get; private set; } = ShiftStatus.Open;
    public string? Notes { get; private set; }

    // Navigation
    public PosRegister? Register { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected PosShift() { }

    public PosShift(
        Guid id,
        Guid tenantId,
        Guid registerId,
        string cashierUserId,
        string cashierName,
        decimal openingCash,
        string? notes = null) : base(id)
    {
        if (registerId == Guid.Empty)
            throw new ArgumentException("RegisterId cannot be empty.", nameof(registerId));
        if (string.IsNullOrWhiteSpace(cashierUserId))
            throw new ArgumentException("CashierUserId cannot be empty.", nameof(cashierUserId));
        if (openingCash < 0)
            throw new ArgumentException("OpeningCash cannot be negative.", nameof(openingCash));

        TenantId = tenantId;
        RegisterId = registerId;
        CashierUserId = cashierUserId.Trim();
        CashierName = string.IsNullOrWhiteSpace(cashierName) ? "Cashier" : cashierName.Trim();
        OpeningCash = openingCash;
        ExpectedClosingCash = openingCash;
        OpenedAt = DateTime.UtcNow;
        Status = ShiftStatus.Open;
        Notes = notes?.Trim();
    }

    public void RecordPayment(PosPaymentMethod method, decimal amount)
    {
        if (Status != ShiftStatus.Open)
            throw new InvalidOperationException("Cannot record payments on a closed shift.");

        switch (method)
        {
            case PosPaymentMethod.Cash:
                TotalCashPayments += amount;
                ExpectedClosingCash += amount;
                break;
            case PosPaymentMethod.Card:
                TotalCardPayments += amount;
                break;
            case PosPaymentMethod.UPI:
                TotalUpiPayments += amount;
                break;
            case PosPaymentMethod.LoyaltyPoints:
                TotalLoyaltyRedeemed += amount;
                break;
            case PosPaymentMethod.StoreCredit:
                TotalStoreCreditPayments += amount;
                break;
        }

        TotalSalesAmount += amount;
    }

    public void IncrementTransactionCount()
    {
        TotalTransactionsCount++;
    }

    public void RecordCashAdjustment(decimal amount, string reason)
    {
        if (Status != ShiftStatus.Open)
            throw new InvalidOperationException("Cannot adjust cash on a closed shift.");

        ExpectedClosingCash += amount;
        Notes = string.IsNullOrWhiteSpace(Notes) 
            ? $"Cash Adjustment: {amount:+0.00;-0.00} ({reason})"
            : $"{Notes} | Cash Adjustment: {amount:+0.00;-0.00} ({reason})";
    }

    public void CloseShift(decimal physicalCashCount, string? notes = null)
    {
        if (Status != ShiftStatus.Open)
            throw new InvalidOperationException("Shift is already closed.");
        if (physicalCashCount < 0)
            throw new ArgumentException("Physical cash count cannot be negative.", nameof(physicalCashCount));

        ClosingCash = physicalCashCount;
        ClosedAt = DateTime.UtcNow;
        Status = ShiftStatus.Closed;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes) ? notes.Trim() : $"{Notes} | {notes.Trim()}";
        }
    }
}
