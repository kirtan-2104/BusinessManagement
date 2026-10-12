namespace BusinessManagement.Finance.Tax;

public class GstTaxCalculator : ITaxCalculator
{
    public TaxCalculationResult CalculateTax(
        decimal taxableAmount,
        decimal gstRatePercent,
        string? partyStateCode,
        string? branchStateCode)
    {
        if (taxableAmount <= 0m || gstRatePercent <= 0m)
        {
            return new TaxCalculationResult(
                TaxableAmount: taxableAmount,
                CgstRate: 0m,
                CgstAmount: 0m,
                SgstRate: 0m,
                SgstAmount: 0m,
                IgstRate: 0m,
                IgstAmount: 0m,
                TotalTaxAmount: 0m,
                IsInterstate: false
            );
        }

        var normalizedPartyState = partyStateCode?.Trim().ToUpperInvariant();
        var normalizedBranchState = branchStateCode?.Trim().ToUpperInvariant();

        // Intrastate: Both party and branch state codes exist and match
        bool isIntrastate = !string.IsNullOrEmpty(normalizedPartyState)
            && !string.IsNullOrEmpty(normalizedBranchState)
            && string.Equals(normalizedPartyState, normalizedBranchState, StringComparison.OrdinalIgnoreCase);

        if (isIntrastate)
        {
            decimal halfRate = Math.Round(gstRatePercent / 2m, 2);
            decimal cgst = Math.Round(taxableAmount * (halfRate / 100m), 2);
            decimal sgst = Math.Round(taxableAmount * (halfRate / 100m), 2);

            return new TaxCalculationResult(
                TaxableAmount: taxableAmount,
                CgstRate: halfRate,
                CgstAmount: cgst,
                SgstRate: halfRate,
                SgstAmount: sgst,
                IgstRate: 0m,
                IgstAmount: 0m,
                TotalTaxAmount: cgst + sgst,
                IsInterstate: false
            );
        }
        else
        {
            // Interstate: IGST
            decimal igst = Math.Round(taxableAmount * (gstRatePercent / 100m), 2);

            return new TaxCalculationResult(
                TaxableAmount: taxableAmount,
                CgstRate: 0m,
                CgstAmount: 0m,
                SgstRate: 0m,
                SgstAmount: 0m,
                IgstRate: gstRatePercent,
                IgstAmount: igst,
                TotalTaxAmount: igst,
                IsInterstate: true
            );
        }
    }
}
