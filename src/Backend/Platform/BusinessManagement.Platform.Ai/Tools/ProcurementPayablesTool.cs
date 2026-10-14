using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Platform.Ai.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Ai.Tools;

public class ProcurementPayablesTool : IAiTool
{
    private readonly PurchaseDbContext _purchaseDb;
    private readonly MasterDataDbContext _masterDataDb;

    public string Name => "query_procurement_payables";
    public string Description => "Queries procurement orders, vendor bills, payables liability, and supplier purchasing volumes.";
    public string? RequiredPermission => "PURCHASE_VIEW";

    public Dictionary<string, string> ParameterDescriptions => new()
    {
        ["days"] = "Number of past days to examine (e.g. 30, 90, default 30).",
        ["unpaidOnly"] = "Optional boolean to focus exclusively on unpaid supplier liabilities."
    };

    public ProcurementPayablesTool(PurchaseDbContext purchaseDb, MasterDataDbContext masterDataDb)
    {
        _purchaseDb = purchaseDb;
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

        var billsQuery = _purchaseDb.PurchaseBills.AsNoTracking().Where(b => b.BillDate >= cutoffDate);
        if (unpaidOnly)
        {
            billsQuery = billsQuery.Where(b => b.BalanceDue > 0);
        }

        var bills = await billsQuery.ToListAsync(cancellationToken);
        var openOrdersCount = await _purchaseDb.PurchaseOrders
            .AsNoTracking()
            .CountAsync(o => o.OrderDate >= cutoffDate, cancellationToken);

        var totalBilled = bills.Sum(b => b.TotalAmount);
        var totalPayable = bills.Sum(b => b.BalanceDue);

        // Group by Supplier
        var topSuppliersGroup = bills
            .GroupBy(b => b.SupplierId)
            .Select(g => new
            {
                SupplierId = g.Key,
                BillCount = g.Count(),
                TotalPurchased = g.Sum(x => x.TotalAmount),
                TotalDue = g.Sum(x => x.BalanceDue)
            })
            .OrderByDescending(s => s.TotalPurchased)
            .Take(5)
            .ToList();

        var supplierIds = topSuppliersGroup.Select(s => s.SupplierId).ToList();
        var suppliers = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => supplierIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var topSuppliers = topSuppliersGroup.Select(s => new
        {
            SupplierName = suppliers.TryGetValue(s.SupplierId, out var name) ? name : "Unknown Supplier",
            s.BillCount,
            s.TotalPurchased,
            s.TotalDue
        }).ToList();

        var summary = $"Procurement analysis ({days} days): {bills.Count} purchase bill(s) totaling {totalBilled:C0}. Pending payables owed to vendors: {totalPayable:C0}. Open purchase orders: {openOrdersCount}.";

        var dataCard = new AiDataCardDto(
            "MetricsGrid",
            "Procurement & Payables",
            $"Past {days} days activity",
            new
            {
                TotalPurchased = totalBilled,
                OutstandingPayables = totalPayable,
                TotalBills = bills.Count,
                OpenPurchaseOrders = openOrdersCount,
                TopSuppliers = topSuppliers
            }
        );

        return new AiToolResult(true, summary, topSuppliers, dataCard);
    }
}
