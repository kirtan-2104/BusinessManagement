using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.DTOs;

public record HsnSacCodeDto(
    Guid Id,
    string Code,
    HsnSacType Type,
    string Description,
    string? Chapter,
    string? Heading,
    Guid? DefaultTaxRateId,
    decimal? DefaultRatePercent,
    bool IsReverseChargeDefault,
    bool IsActive,
    bool IsSystem
);

public record CreateHsnSacRequest(
    string Code,
    HsnSacType Type,
    string Description,
    string? Chapter = null,
    string? Heading = null,
    Guid? DefaultTaxRateId = null,
    decimal? DefaultRatePercent = null,
    bool IsReverseChargeDefault = false
);

public record UpdateHsnSacRequest(
    string Description,
    string? Chapter,
    string? Heading,
    Guid? DefaultTaxRateId,
    decimal? DefaultRatePercent,
    bool IsReverseChargeDefault,
    bool IsActive
);

public record TaxExemptionReasonDto(
    Guid Id,
    string Code,
    string Name,
    string? LegalReference,
    bool IsActive
);
