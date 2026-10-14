using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Platform.Ai.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Ai.Tools;

public class SalesPerformanceTool : IAiTool
{
    private readonly SalesDbContext _salesDb;
    private readonly MasterDataDbContext _masterDataDb;

    public string Name => "query_sales_performance";
    public string Description => "Queries sales revenue, sales invoice statuses, customer receivables, and top customer accounts.";
    public string? RequiredPermission => "SALES_VIEW";

    public Dictionary<string, string> ParameterDescriptions => new()
    {
        ["days"] = "Number of past days to analyze (e.g. 30, 90, 365, default 30).",
        ["unpaidOnly"] = "Optional boolean to filter for outstanding unpaid sales invoices."
    };

    public SalesPerformanceTool(SalesDbContext salesDb, MasterDataDbContext masterDataDb)
    {
        _salesDb = salesDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default)
    {
        int days = arguments.TryGetValue("days", out var dVal) && int.TryParse(dVal?.ToString(), out var parsedDays)
            ? Math.Clamp(parsedDays, 1, 3650)
            : 30;

        bool unpaidOnly = arguments.TryGetValue("unpaidOnly", out var uVal) &&
            (uVal is bool b ? b : bool.TryParse(uVal?.ToString(), out var parsed) && parsed);

        var cutoffDate = DateTime.UtcNow.AddDays(-days);

        var query = _salesDb.SalesInvoices.AsNoTracking().Where(i => i.InvoiceDate >= cutoffDate);
        if (unpaidOnly)
        {
            query = query.Where(i => i.OutstandingBalance > 0);
        }

        var invoices = await query.ToListAsync(cancellationToken);

        var totalInvoiced = invoices.Sum(i => i.TotalAmount);
        var totalOutstanding = invoices.Sum(i => i.OutstandingBalance);
        var invoiceCount = invoices.Count;

        // Group by Customer
        var topCustomersGroup = invoices
            .GroupBy(i => i.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                InvoiceCount = g.Count(),
                TotalBilled = g.Sum(x => x.TotalAmount),
                TotalOutstanding = g.Sum(x => x.OutstandingBalance)
            })
            .OrderByDescending(c => c.TotalBilled)
            .Take(5)
            .ToList();

        var customerIds = topCustomersGroup.Select(c => c.CustomerId).ToList();
        var customers = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => customerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var topCustomers = topCustomersGroup.Select(c => new
        {
            CustomerName = customers.TryGetValue(c.CustomerId, out var name) ? name : "Unknown Customer",
            c.InvoiceCount,
            c.TotalBilled,
            c.TotalOutstanding
        }).ToList();

        var summary = $"Analyzed past {days} days: {invoiceCount} invoice(s) totaling {totalInvoiced:C0}. Outstanding receivables amount to {totalOutstanding:C0}.";

        var dataCard = new AiDataCardDto(
            "MetricsGrid",
            "Sales Performance Summary",
            $"Past {days} days activity",
            new
            {
                TotalInvoiced = totalInvoiced,
                TotalReceivables = totalOutstanding,
                InvoiceCount = invoiceCount,
                TopCustomers = topCustomers
            }
        );

        return new AiToolResult(true, summary, topCustomers, dataCard);
    }
}
