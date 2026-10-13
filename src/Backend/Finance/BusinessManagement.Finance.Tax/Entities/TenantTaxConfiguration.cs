using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Tax.Entities;

public class TenantTaxConfiguration : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public TaxRegime TaxRegime { get; set; } = TaxRegime.GST_India;
    public string TaxRegistrationNumber { get; set; } = string.Empty; // e.g. GSTIN: 27AAPFU0939F1ZV
    public string RegisteredCountryCode { get; set; } = "IN";
    public string RegisteredStateCode { get; set; } = string.Empty; // e.g. "27" (Maharashtra)
    public string LegalName { get; set; } = string.Empty;
    public string? TradeName { get; set; }
    public string? PanNumber { get; set; } // Permanent Account Number (10 chars in India)
    public bool IsCompositionScheme { get; set; } = false;
    public bool IsTaxInclusivePricing { get; set; } = false;
    public bool EnableRcm { get; set; } = true;
    public bool CaVerificationAcknowledged { get; set; } = false;

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public TenantTaxConfiguration()
    {
        Id = Guid.NewGuid();
    }

    public TenantTaxConfiguration(
        Guid tenantId,
        TaxRegime taxRegime,
        string taxRegistrationNumber,
        string registeredCountryCode,
        string registeredStateCode,
        string legalName,
        string? tradeName = null,
        string? panNumber = null,
        bool isCompositionScheme = false,
        bool isTaxInclusivePricing = false,
        bool enableRcm = true,
        bool caVerificationAcknowledged = false,
        string createdBy = "SYSTEM")
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        TaxRegime = taxRegime;
        TaxRegistrationNumber = taxRegistrationNumber.Trim().ToUpperInvariant();
        RegisteredCountryCode = registeredCountryCode.Trim().ToUpperInvariant();
        RegisteredStateCode = registeredStateCode.Trim();
        LegalName = legalName.Trim();
        TradeName = tradeName?.Trim();
        PanNumber = panNumber?.Trim().ToUpperInvariant();
        IsCompositionScheme = isCompositionScheme;
        IsTaxInclusivePricing = isTaxInclusivePricing;
        EnableRcm = enableRcm;
        CaVerificationAcknowledged = caVerificationAcknowledged;
        CreatedAt = DateTime.UtcNow;
        CreatedBy = createdBy;
    }

    public void Update(
        TaxRegime taxRegime,
        string taxRegistrationNumber,
        string registeredCountryCode,
        string registeredStateCode,
        string legalName,
        string? tradeName,
        string? panNumber,
        bool isCompositionScheme,
        bool isTaxInclusivePricing,
        bool enableRcm,
        bool caVerificationAcknowledged,
        string updatedBy)
    {
        TaxRegime = taxRegime;
        TaxRegistrationNumber = taxRegistrationNumber.Trim().ToUpperInvariant();
        RegisteredCountryCode = registeredCountryCode.Trim().ToUpperInvariant();
        RegisteredStateCode = registeredStateCode.Trim();
        LegalName = legalName.Trim();
        TradeName = tradeName?.Trim();
        PanNumber = panNumber?.Trim().ToUpperInvariant();
        IsCompositionScheme = isCompositionScheme;
        IsTaxInclusivePricing = isTaxInclusivePricing;
        EnableRcm = enableRcm;
        CaVerificationAcknowledged = caVerificationAcknowledged;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }
}
