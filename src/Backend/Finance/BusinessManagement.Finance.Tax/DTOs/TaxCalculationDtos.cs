using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.DTOs;

public record TaxCalculationDetail(
    decimal TaxableAmount,
    TaxRegime Regime,
    decimal TotalRatePercent,
    decimal CgstRate,
    decimal CgstAmount,
    decimal SgstRate,
    decimal SgstAmount,
    decimal IgstRate,
    decimal IgstAmount,
    decimal VatRate,
    decimal VatAmount,
    decimal CessRate,
    decimal CessAmount,
    decimal TotalTaxAmount,
    decimal TotalLineAmount,
    bool IsInterstate,
    bool IsReverseCharge,
    bool TaxPayableByRecipient,
    string? HsnCode = null,
    string? ExemptionReasonCode = null
);

public record HsnTaxSummaryItem(
    string HsnCode,
    HsnSacType Type,
    string Description,
    decimal TaxableAmount,
    decimal CgstAmount,
    decimal SgstAmount,
    decimal IgstAmount,
    decimal CessAmount,
    decimal TotalTaxAmount
);

public record DocumentTaxSummary(
    decimal SubTotalTaxable,
    decimal TotalCgst,
    decimal TotalSgst,
    decimal TotalIgst,
    decimal TotalVat,
    decimal TotalCess,
    decimal TotalTax,
    decimal GrandTotal,
    bool IsInterstate,
    bool HasRcm,
    IReadOnlyList<HsnTaxSummaryItem> HsnBreakdown
);

public record TaxCalculationRequest(
    decimal TaxableAmount,
    decimal? TaxRatePercent = null,
    string? HsnCode = null,
    TaxRegime Regime = TaxRegime.GST_India,
    string? PartyStateCode = null,
    string? BranchStateCode = null,
    string? PartyCountryCode = "IN",
    string? BranchCountryCode = "IN",
    bool IsReverseCharge = false,
    DateTime? TransactionDate = null
);

public record TaxLineCalculationCommand(
    Guid? ProductId,
    string? HsnCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal? OverrideTaxPercent = null,
    bool IsReverseCharge = false
);

public record SimulateTaxRequest(
    decimal TaxableAmount,
    decimal TaxRatePercent,
    string? OriginStateCode,
    string? DestinationStateCode,
    string? HsnCode = null,
    TaxRegime Regime = TaxRegime.GST_India,
    bool IsReverseCharge = false
);
