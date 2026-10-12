using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Tenancy.Entities;

/// <summary>
/// Exchange rate entry between two currencies with effective date.
/// Enables multi-currency transactions, conversions, and foreign currency invoices from day 1.
/// </summary>
public class ExchangeRate : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string FromCurrency { get; private set; } = string.Empty;
    public string ToCurrency { get; private set; } = string.Empty;
    public decimal Rate { get; private set; }
    public DateOnly EffectiveDate { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected ExchangeRate() { }

    public ExchangeRate(
        Guid id,
        Guid tenantId,
        string fromCurrency,
        string toCurrency,
        decimal rate,
        DateOnly effectiveDate) : base(id)
    {
        if (string.IsNullOrWhiteSpace(fromCurrency) || fromCurrency.Length != 3)
            throw new ArgumentException("FromCurrency must be a 3-letter ISO code.", nameof(fromCurrency));
        if (string.IsNullOrWhiteSpace(toCurrency) || toCurrency.Length != 3)
            throw new ArgumentException("ToCurrency must be a 3-letter ISO code.", nameof(toCurrency));
        if (rate <= 0)
            throw new ArgumentOutOfRangeException(nameof(rate), "Exchange rate must be greater than zero.");

        TenantId = tenantId;
        FromCurrency = fromCurrency.Trim().ToUpperInvariant();
        ToCurrency = toCurrency.Trim().ToUpperInvariant();
        Rate = rate;
        EffectiveDate = effectiveDate;
    }

    public void UpdateRate(decimal newRate)
    {
        if (newRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(newRate), "Exchange rate must be greater than zero.");
        Rate = newRate;
    }
}
