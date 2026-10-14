using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Ai.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Ai.Tools;

public class TaxComplianceTool : IAiTool
{
    private readonly TaxDbContext _taxDb;
    private readonly SalesDbContext _salesDb;
    private readonly PurchaseDbContext _purchaseDb;

    public string Name => "query_tax_compliance";
    public string Description => "Queries GST/VAT tax rates, calculated output tax liability, input tax credits (ITC), and net payable tax.";
    public string? RequiredPermission => "TAX_VIEW";

    public Dictionary<string, string> ParameterDescriptions => new()
    {
        ["days"] = "Number of past days to assess for tax liability (default 30)."
    };

    public TaxComplianceTool(TaxDbContext taxDb, SalesDbContext salesDb, PurchaseDbContext purchaseDb)
    {
        _taxDb = taxDb;
        _salesDb = salesDb;
        _purchaseDb = purchaseDb;
    }

    public async Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default)
    {
        int days = arguments.TryGetValue("days", out var dVal) && int.TryParse(dVal?.ToString(), out var parsedDays)
            ? Math.Clamp(parsedDays, 1, 3650)
            : 30;

        var cutoffDate = DateTime.UtcNow.AddDays(-days);

        // Sales Output Tax
        var salesInvoices = await _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => i.InvoiceDate >= cutoffDate)
            .ToListAsync(cancellationToken);

        var outputTax = salesInvoices.Sum(i => i.TotalTaxAmount);

        // Purchase Input Tax (ITC)
        var purchaseBills = await _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => b.BillDate >= cutoffDate)
            .ToListAsync(cancellationToken);

        var inputTaxCredit = purchaseBills.Sum(b => b.TotalTaxAmount);

        var netGstLiability = Math.Max(outputTax - inputTaxCredit, 0);

        // Active tax rates in system
        var activeRates = await _taxDb.TaxRates
            .AsNoTracking()
            .Where(r => r.IsActive)
            .Select(r => new { r.Code, r.Name, Rate = r.RatePercent, Regime = r.Regime.ToString() })
            .ToListAsync(cancellationToken);

        var summary = $"Tax Compliance ({days} days): Total Output GST collected is {outputTax:C0}, eligible Input Tax Credit (ITC) is {inputTaxCredit:C0}. Net estimated GST payable to tax authority: {netGstLiability:C0}.";

        var dataCard = new AiDataCardDto(
            "MetricsGrid",
            "GST & Tax Compliance",
            $"Past {days} days calculation",
            new
            {
                OutputTaxCollected = outputTax,
                InputTaxCreditClaimable = inputTaxCredit,
                NetTaxPayable = netGstLiability,
                SalesInvoiceCount = salesInvoices.Count,
                PurchaseBillCount = purchaseBills.Count,
                ConfiguredTaxRates = activeRates
            }
        );

        return new AiToolResult(true, summary, activeRates, dataCard);
    }
}
