using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Reporting.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Reporting.Services;

public class PurchaseReportService : IPurchaseReportService
{
    private readonly PurchaseDbContext _purchaseDb;
    private readonly MasterDataDbContext _masterDataDb;

    public PurchaseReportService(PurchaseDbContext purchaseDb, MasterDataDbContext masterDataDb)
    {
        _purchaseDb = purchaseDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<PurchaseReportDto> GetPurchaseReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? supplierId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => !b.IsDeleted && b.Status != PurchaseBillStatus.Cancelled);

        if (fromDate.HasValue)
        {
            query = query.Where(b => b.BillDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(b => b.BillDate <= toDate.Value);
        }

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
        {
            query = query.Where(b => b.SupplierId == supplierId.Value);
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(b => b.BranchId == branchId.Value);
        }

        var bills = await query.ToListAsync(cancellationToken);

        decimal grossPurchases = bills.Sum(b => b.SubTotal);
        decimal netTaxablePurchases = bills.Sum(b => b.SubTotal);
        decimal totalTax = bills.Sum(b => b.TotalTaxAmount);
        decimal totalBilled = bills.Sum(b => b.TotalAmount);
        int billCount = bills.Count;
        decimal averageBillValue = billCount > 0 ? Math.Round(totalBilled / billCount, 2) : 0m;

        var supplierIds = bills.Select(b => b.SupplierId).Distinct().ToList();
        var supplierParties = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => supplierIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var supplierBreakdown = bills
            .GroupBy(b => b.SupplierId)
            .Select(g =>
            {
                supplierParties.TryGetValue(g.Key, out var party);
                return new SupplierPurchaseSummaryDto
                {
                    SupplierId = g.Key,
                    SupplierName = party?.Name ?? "Supplier",
                    SupplierGstNumber = party?.GstNumber,
                    BillCount = g.Count(),
                    SubTotal = g.Sum(x => x.SubTotal),
                    TaxAmount = g.Sum(x => x.TotalTaxAmount),
                    TotalBilled = g.Sum(x => x.TotalAmount),
                    PaidAmount = g.Sum(x => x.PaidAmount),
                    BalanceDue = g.Sum(x => x.BalanceDue)
                };
            })
            .OrderByDescending(s => s.TotalBilled)
            .ToList();

        return new PurchaseReportDto
        {
            GrossPurchases = grossPurchases,
            TotalDiscounts = 0m,
            NetTaxablePurchases = netTaxablePurchases,
            TotalTax = totalTax,
            TotalBilled = totalBilled,
            BillCount = billCount,
            AverageBillValue = averageBillValue,
            Suppliers = supplierBreakdown
        };
    }
}
