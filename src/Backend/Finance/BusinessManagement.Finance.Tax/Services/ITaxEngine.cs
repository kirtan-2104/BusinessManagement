using BusinessManagement.Finance.Tax.DTOs;

namespace BusinessManagement.Finance.Tax.Services;

public interface ITaxEngine
{
    Task<TaxCalculationDetail> CalculateLineTaxAsync(
        TaxLineCalculationCommand command,
        string? originStateCode,
        string? destinationStateCode,
        DateTime transactionDate,
        CancellationToken ct = default);

    Task<DocumentTaxSummary> CalculateDocumentTaxSummaryAsync(
        IEnumerable<TaxLineCalculationCommand> lines,
        string? originStateCode,
        string? destinationStateCode,
        DateTime transactionDate,
        CancellationToken ct = default);

    Task<TaxCalculationDetail> SimulateTaxAsync(
        SimulateTaxRequest request,
        CancellationToken ct = default);
}
