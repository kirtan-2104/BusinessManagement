using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Entities;

public enum PartyType
{
    Customer = 1,
    Supplier = 2,
    Both = 3
}

/// <summary>
/// Party entity representing Customers and Suppliers.
/// Stores tax identifiers (GSTIN, PAN), state codes for tax jurisdiction, and credit terms.
/// </summary>
public class Party : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public PartyType PartyType { get; private set; }
    public string? GstNumber { get; private set; }
    public string? PanNumber { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? ContactPerson { get; private set; }

    // Address & tax jurisdiction
    public string? BillingAddress { get; private set; }
    public string? ShippingAddress { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? StateCode { get; private set; } // 2-digit GST state code
    public string? PostalCode { get; private set; }
    public string Country { get; private set; } = "IND";

    // Credit management
    public decimal CreditLimit { get; private set; }
    public string CreditLimitCurrency { get; private set; } = "INR";
    public int CreditDays { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    protected Party() { }

    public Party(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        PartyType partyType,
        string? gstNumber = null,
        string? state = null,
        string? stateCode = null,
        decimal creditLimit = 0m,
        int creditDays = 0,
        string currencyCode = "INR") : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Party code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Party name cannot be empty.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        PartyType = partyType;
        GstNumber = gstNumber?.Trim().ToUpperInvariant();
        State = state?.Trim();
        StateCode = stateCode?.Trim();
        CreditLimit = creditLimit;
        CreditDays = creditDays;
        CreditLimitCurrency = currencyCode.Trim().ToUpperInvariant();
        IsActive = true;

        if (!string.IsNullOrWhiteSpace(GstNumber) && GstNumber.Length >= 12)
        {
            // PAN is characters 3 to 12 in a standard 15-character GSTIN
            PanNumber = GstNumber.Substring(2, 10);
        }
    }

    public void UpdateDetails(
        string name,
        PartyType partyType,
        string? billingAddress,
        string? shippingAddress,
        string? city,
        string? state,
        string? stateCode,
        string? postalCode,
        string country = "IND")
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Party name cannot be empty.", nameof(name));

        Name = name.Trim();
        PartyType = partyType;
        BillingAddress = billingAddress?.Trim();
        ShippingAddress = shippingAddress?.Trim();
        City = city?.Trim();
        State = state?.Trim();
        StateCode = stateCode?.Trim();
        PostalCode = postalCode?.Trim();
        Country = string.IsNullOrWhiteSpace(country) ? "IND" : country.Trim().ToUpperInvariant();
    }

    public void UpdateTaxIdentification(string? gstNumber, string? panNumber = null)
    {
        GstNumber = gstNumber?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(GstNumber) && GstNumber.Length >= 12)
        {
            PanNumber = GstNumber.Substring(2, 10);
            if (string.IsNullOrWhiteSpace(StateCode) && GstNumber.Length >= 2)
            {
                StateCode = GstNumber.Substring(0, 2);
            }
        }
        else if (!string.IsNullOrWhiteSpace(panNumber))
        {
            PanNumber = panNumber.Trim().ToUpperInvariant();
        }
    }

    public void UpdateContact(string? email, string? phone, string? contactPerson)
    {
        Email = email?.Trim().ToLowerInvariant();
        Phone = phone?.Trim();
        ContactPerson = contactPerson?.Trim();
    }

    public void UpdateCreditTerms(decimal creditLimit, int creditDays, string? currency = null)
    {
        CreditLimit = creditLimit;
        CreditDays = creditDays;
        if (!string.IsNullOrWhiteSpace(currency))
        {
            CreditLimitCurrency = currency.Trim().ToUpperInvariant();
        }
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
