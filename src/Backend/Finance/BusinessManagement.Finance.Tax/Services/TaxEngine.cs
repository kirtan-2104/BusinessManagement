using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;

namespace BusinessManagement.Finance.Tax.Services;

public class TaxEngine : ITaxEngine
{
    private readonly ITaxCalculator _taxCalculator;
    private readonly ITenantTaxConfigurationService _taxConfigService;
    private readonly IHsnSacService _hsnSacService;

    public TaxEngine(
        ITaxCalculator taxCalculator,
        ITenantTaxConfigurationService taxConfigService,
        IHsnSacService hsnSacService)
    {
        _taxCalculator = taxCalculator;
        _taxConfigService = taxConfigService;
        _hsnSacService = hsnSacService;
    }

    public async Task<TaxCalculationDetail> CalculateLineTaxAsync(
        TaxLineCalculationCommand command,
        string? originStateCode,
        string? destinationStateCode,
        DateTime transactionDate,
        CancellationToken ct = default)
    {
        var config = await _taxConfigService.GetConfigurationAsync(ct);

        var discount = Math.Clamp(command.DiscountPercent, 0m, 100m);
        var taxableAmount = Math.Round(command.Quantity * command.UnitPrice * (1m - discount / 100m), 2);

        decimal ratePercent = command.OverrideTaxPercent ?? 18.00m;
        bool isRcm = command.IsReverseCharge;

        if (!string.IsNullOrWhiteSpace(command.HsnCode))
        {
            var hsn = await _hsnSacService.GetCodeByCodeAsync(command.HsnCode, ct);
            if (hsn != null)
            {
                if (!command.OverrideTaxPercent.HasValue && hsn.DefaultRatePercent.HasValue)
                {
                    ratePercent = hsn.DefaultRatePercent.Value;
                }

                if (!isRcm && hsn.IsReverseChargeDefault)
                {
                    isRcm = true;
                }
            }
        }

        var request = new TaxCalculationRequest(
            TaxableAmount: taxableAmount,
            TaxRatePercent: ratePercent,
            HsnCode: command.HsnCode,
            Regime: config.TaxRegime,
            PartyStateCode: destinationStateCode,
            BranchStateCode: originStateCode,
            PartyCountryCode: "IN",
            BranchCountryCode: "IN",
            IsReverseCharge: isRcm,
            TransactionDate: transactionDate
        );

        return _taxCalculator.CalculateDetailedTax(request);
    }

    public async Task<DocumentTaxSummary> CalculateDocumentTaxSummaryAsync(
        IEnumerable<TaxLineCalculationCommand> lines,
        string? originStateCode,
        string? destinationStateCode,
        DateTime transactionDate,
        CancellationToken ct = default)
    {
        var details = new List<TaxCalculationDetail>();
        foreach (var line in lines)
        {
            var detail = await CalculateLineTaxAsync(line, originStateCode, destinationStateCode, transactionDate, ct);
            details.Add(detail);
        }

        decimal subTotal = details.Sum(d => d.TaxableAmount);
        decimal totalCgst = details.Sum(d => d.CgstAmount);
        decimal totalSgst = details.Sum(d => d.SgstAmount);
        decimal totalIgst = details.Sum(d => d.IgstAmount);
        decimal totalVat = details.Sum(d => d.VatAmount);
        decimal totalCess = details.Sum(d => d.CessAmount);
        decimal totalTax = details.Sum(d => d.TotalTaxAmount);
        decimal grandTotal = subTotal + totalTax;
        bool isInterstate = details.Any(d => d.IsInterstate);
        bool hasRcm = details.Any(d => d.IsReverseCharge);

        // Group by HSN
        var hsnGroups = details
            .GroupBy(d => string.IsNullOrWhiteSpace(d.HsnCode) ? "OTHER" : d.HsnCode.Trim().ToUpperInvariant())
            .ToList();

        var hsnBreakdown = new List<HsnTaxSummaryItem>();
        foreach (var group in hsnGroups)
        {
            var hsnCode = group.Key;
            string description = "General / Miscellaneous";
            var type = HsnSacType.HSN;

            if (hsnCode != "OTHER")
            {
                var hsnEntity = await _hsnSacService.GetCodeByCodeAsync(hsnCode, ct);
                if (hsnEntity != null)
                {
                    description = hsnEntity.Description;
                    type = hsnEntity.Type;
                }
            }

            hsnBreakdown.Add(new HsnTaxSummaryItem(
                HsnCode: hsnCode,
                Type: type,
                Description: description,
                TaxableAmount: group.Sum(x => x.TaxableAmount),
                CgstAmount: group.Sum(x => x.CgstAmount),
                SgstAmount: group.Sum(x => x.SgstAmount),
                IgstAmount: group.Sum(x => x.IgstAmount),
                CessAmount: group.Sum(x => x.CessAmount),
                TotalTaxAmount: group.Sum(x => x.TotalTaxAmount)
            ));
        }

        return new DocumentTaxSummary(
            SubTotalTaxable: subTotal,
            TotalCgst: totalCgst,
            TotalSgst: totalSgst,
            TotalIgst: totalIgst,
            TotalVat: totalVat,
            TotalCess: totalCess,
            TotalTax: totalTax,
            GrandTotal: grandTotal,
            IsInterstate: isInterstate,
            HasRcm: hasRcm,
            HsnBreakdown: hsnBreakdown
        );
    }

    public Task<TaxCalculationDetail> SimulateTaxAsync(SimulateTaxRequest request, CancellationToken ct = default)
    {
        var calcReq = new TaxCalculationRequest(
            TaxableAmount: request.TaxableAmount,
            TaxRatePercent: request.TaxRatePercent,
            HsnCode: request.HsnCode,
            Regime: request.Regime,
            PartyStateCode: request.DestinationStateCode,
            BranchStateCode: request.OriginStateCode,
            IsReverseCharge: request.IsReverseCharge
        );

        var result = _taxCalculator.CalculateDetailedTax(calcReq);
        return Task.FromResult(result);
    }
}
