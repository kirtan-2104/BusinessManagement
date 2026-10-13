using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;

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

        var normalizedPartyState = NormalizeStateCode(partyStateCode);
        var normalizedBranchState = NormalizeStateCode(branchStateCode);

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

    public TaxCalculationDetail CalculateDetailedTax(TaxCalculationRequest request)
    {
        var taxableAmount = Math.Max(0m, request.TaxableAmount);
        var ratePercent = Math.Max(0m, request.TaxRatePercent ?? 0m);

        if (taxableAmount == 0m || ratePercent == 0m || request.Regime == TaxRegime.None)
        {
            return new TaxCalculationDetail(
                TaxableAmount: taxableAmount,
                Regime: request.Regime,
                TotalRatePercent: 0m,
                CgstRate: 0m,
                CgstAmount: 0m,
                SgstRate: 0m,
                SgstAmount: 0m,
                IgstRate: 0m,
                IgstAmount: 0m,
                VatRate: 0m,
                VatAmount: 0m,
                CessRate: 0m,
                CessAmount: 0m,
                TotalTaxAmount: 0m,
                TotalLineAmount: taxableAmount,
                IsInterstate: false,
                IsReverseCharge: request.IsReverseCharge,
                TaxPayableByRecipient: request.IsReverseCharge,
                HsnCode: request.HsnCode,
                ExemptionReasonCode: ratePercent == 0m ? "NIL_RATED" : null
            );
        }

        if (request.Regime == TaxRegime.VAT_Standard)
        {
            var vatAmount = Math.Round(taxableAmount * (ratePercent / 100m), 2);
            return new TaxCalculationDetail(
                TaxableAmount: taxableAmount,
                Regime: TaxRegime.VAT_Standard,
                TotalRatePercent: ratePercent,
                CgstRate: 0m,
                CgstAmount: 0m,
                SgstRate: 0m,
                SgstAmount: 0m,
                IgstRate: 0m,
                IgstAmount: 0m,
                VatRate: ratePercent,
                VatAmount: vatAmount,
                CessRate: 0m,
                CessAmount: 0m,
                TotalTaxAmount: vatAmount,
                TotalLineAmount: taxableAmount + vatAmount,
                IsInterstate: false,
                IsReverseCharge: request.IsReverseCharge,
                TaxPayableByRecipient: request.IsReverseCharge,
                HsnCode: request.HsnCode
            );
        }

        // Default or GST India
        var partyState = NormalizeStateCode(request.PartyStateCode);
        var branchState = NormalizeStateCode(request.BranchStateCode);

        bool isIntrastate = !string.IsNullOrEmpty(partyState)
            && !string.IsNullOrEmpty(branchState)
            && string.Equals(partyState, branchState, StringComparison.OrdinalIgnoreCase);

        if (isIntrastate)
        {
            decimal halfRate = Math.Round(ratePercent / 2m, 2);
            decimal cgst = Math.Round(taxableAmount * (halfRate / 100m), 2);
            decimal sgst = Math.Round(taxableAmount * (halfRate / 100m), 2);
            decimal totalTax = cgst + sgst;

            return new TaxCalculationDetail(
                TaxableAmount: taxableAmount,
                Regime: TaxRegime.GST_India,
                TotalRatePercent: ratePercent,
                CgstRate: halfRate,
                CgstAmount: cgst,
                SgstRate: halfRate,
                SgstAmount: sgst,
                IgstRate: 0m,
                IgstAmount: 0m,
                VatRate: 0m,
                VatAmount: 0m,
                CessRate: 0m,
                CessAmount: 0m,
                TotalTaxAmount: totalTax,
                TotalLineAmount: taxableAmount + totalTax,
                IsInterstate: false,
                IsReverseCharge: request.IsReverseCharge,
                TaxPayableByRecipient: request.IsReverseCharge,
                HsnCode: request.HsnCode
            );
        }
        else
        {
            decimal igst = Math.Round(taxableAmount * (ratePercent / 100m), 2);

            return new TaxCalculationDetail(
                TaxableAmount: taxableAmount,
                Regime: TaxRegime.GST_India,
                TotalRatePercent: ratePercent,
                CgstRate: 0m,
                CgstAmount: 0m,
                SgstRate: 0m,
                SgstAmount: 0m,
                IgstRate: ratePercent,
                IgstAmount: igst,
                VatRate: 0m,
                VatAmount: 0m,
                CessRate: 0m,
                CessAmount: 0m,
                TotalTaxAmount: igst,
                TotalLineAmount: taxableAmount + igst,
                IsInterstate: true,
                IsReverseCharge: request.IsReverseCharge,
                TaxPayableByRecipient: request.IsReverseCharge,
                HsnCode: request.HsnCode
            );
        }
    }

    public string? ExtractStateCodeFromGstin(string? gstin)
    {
        if (string.IsNullOrWhiteSpace(gstin)) return null;

        var trimmed = gstin.Trim();
        if (trimmed.Length >= 2 && char.IsDigit(trimmed[0]) && char.IsDigit(trimmed[1]))
        {
            return trimmed[..2];
        }

        return trimmed.Length <= 3 ? trimmed : null;
    }

    private string? NormalizeStateCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var trimmed = code.Trim();

        // If it's a 15-character GSTIN, extract the first 2 digits
        if (trimmed.Length == 15 && char.IsDigit(trimmed[0]) && char.IsDigit(trimmed[1]))
        {
            return trimmed[..2];
        }

        return trimmed.ToUpperInvariant();
    }
}
