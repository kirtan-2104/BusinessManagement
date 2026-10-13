using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.DTOs;

public record TenantTaxConfigurationDto(
    Guid Id,
    Guid TenantId,
    TaxRegime TaxRegime,
    string TaxRegistrationNumber,
    string RegisteredCountryCode,
    string RegisteredStateCode,
    string LegalName,
    string? TradeName,
    string? PanNumber,
    bool IsCompositionScheme,
    bool IsTaxInclusivePricing,
    bool EnableRcm,
    bool CaVerificationAcknowledged,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record UpdateTaxConfigurationRequest(
    TaxRegime TaxRegime,
    string TaxRegistrationNumber,
    string RegisteredCountryCode,
    string RegisteredStateCode,
    string LegalName,
    string? TradeName,
    string? PanNumber,
    bool IsCompositionScheme,
    bool IsTaxInclusivePricing,
    bool EnableRcm,
    bool AcknowledgeCaVerification
);
