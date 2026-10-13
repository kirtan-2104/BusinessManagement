using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.DTOs;

public record TaxRateDto(
    Guid Id,
    string Code,
    string Name,
    TaxRegime Regime,
    decimal RatePercent,
    decimal CgstRate,
    decimal SgstRate,
    decimal IgstRate,
    decimal VatRate,
    decimal CessRate,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    bool IsActive,
    bool IsSystem,
    string? Description
);

public record CreateTaxRateRequest(
    string Code,
    string Name,
    TaxRegime Regime,
    decimal RatePercent,
    decimal CgstRate,
    decimal SgstRate,
    decimal IgstRate,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo = null,
    decimal VatRate = 0m,
    decimal CessRate = 0m,
    string? Description = null
);

public record UpdateTaxRateRequest(
    string Name,
    decimal RatePercent,
    decimal CgstRate,
    decimal SgstRate,
    decimal IgstRate,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo,
    decimal VatRate,
    decimal CessRate,
    bool IsActive,
    string? Description
);
