using BusinessManagement.Finance.Tax.DTOs;

namespace BusinessManagement.Finance.Tax;

public record TaxCalculationResult(
    decimal TaxableAmount,
    decimal CgstRate,
    decimal CgstAmount,
    decimal SgstRate,
    decimal SgstAmount,
    decimal IgstRate,
    decimal IgstAmount,
    decimal TotalTaxAmount,
    bool IsInterstate
);

public interface ITaxCalculator
{
    TaxCalculationResult CalculateTax(
        decimal taxableAmount,
        decimal gstRatePercent,
        string? partyStateCode,
        string? branchStateCode);

    TaxCalculationDetail CalculateDetailedTax(
        TaxCalculationRequest request);

    string? ExtractStateCodeFromGstin(string? gstin);
}
