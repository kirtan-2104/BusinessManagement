using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Reporting.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Reporting.Services;

public class TaxReportService : ITaxReportService
{
    private readonly SalesDbContext _salesDb;
    private readonly PurchaseDbContext _purchaseDb;
    private readonly MasterDataDbContext _masterDataDb;

    public TaxReportService(
        SalesDbContext salesDb,
        PurchaseDbContext purchaseDb,
        MasterDataDbContext masterDataDb)
    {
        _salesDb = salesDb;
        _purchaseDb = purchaseDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<StatutoryTaxReportDto> GetStatutoryTaxReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var start = fromDate ?? new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = toDate ?? now;

        // 1. Outward Supply (Sales)
        var salesQuery = _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.Status != SalesInvoiceStatus.Cancelled &&
                        i.InvoiceDate >= start && i.InvoiceDate <= end);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            salesQuery = salesQuery.Where(i => i.BranchId == branchId.Value);
        }

        var salesInvoices = await salesQuery.ToListAsync(cancellationToken);
        var salesInvoiceIds = salesInvoices.Select(i => i.Id).ToList();

        decimal totalTaxableOutward = salesInvoices.Sum(i => i.SubTotal);
        decimal totalOutputCgst = salesInvoices.Sum(i => i.CgstAmount);
        decimal totalOutputSgst = salesInvoices.Sum(i => i.SgstAmount);
        decimal totalOutputIgst = salesInvoices.Sum(i => i.IgstAmount);
        decimal totalOutputTax = salesInvoices.Sum(i => i.TotalTaxAmount);

        var salesItems = await _salesDb.SalesInvoiceItems
            .AsNoTracking()
            .Where(item => salesInvoiceIds.Contains(item.SalesInvoiceId))
            .ToListAsync(cancellationToken);

        var outwardHsn = salesItems
            .GroupBy(item => string.IsNullOrWhiteSpace(item.HsnCode) ? "UNCLASSIFIED" : item.HsnCode.Trim())
            .Select(g => new HsnTaxReportItemDto
            {
                HsnCode = g.Key,
                Description = $"HSN/SAC {g.Key}",
                Quantity = g.Sum(x => x.Quantity),
                UnitCode = g.FirstOrDefault()?.UnitCode ?? "UNIT",
                TotalTaxableValue = g.Sum(x => x.TaxableAmount),
                CgstRate = g.FirstOrDefault()?.CgstRate ?? 0m,
                CgstAmount = g.Sum(x => x.CgstAmount),
                SgstRate = g.FirstOrDefault()?.SgstRate ?? 0m,
                SgstAmount = g.Sum(x => x.SgstAmount),
                IgstRate = g.FirstOrDefault()?.IgstRate ?? 0m,
                IgstAmount = g.Sum(x => x.IgstAmount),
                TotalTaxAmount = g.Sum(x => x.CgstAmount + x.SgstAmount + x.IgstAmount)
            })
            .OrderBy(h => h.HsnCode)
            .ToList();

        // 2. Inward Supply (Purchases / Input Tax Credit)
        var purchaseQuery = _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => !b.IsDeleted && b.Status != PurchaseBillStatus.Cancelled &&
                        b.BillDate >= start && b.BillDate <= end);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            purchaseQuery = purchaseQuery.Where(b => b.BranchId == branchId.Value);
        }

        var purchaseBills = await purchaseQuery.ToListAsync(cancellationToken);
        var purchaseBillIds = purchaseBills.Select(b => b.Id).ToList();

        decimal totalTaxableInward = purchaseBills.Sum(b => b.SubTotal);
        decimal totalInputCgst = purchaseBills.Sum(b => b.CgstAmount);
        decimal totalInputSgst = purchaseBills.Sum(b => b.SgstAmount);
        decimal totalInputIgst = purchaseBills.Sum(b => b.IgstAmount);
        decimal totalInputTax = purchaseBills.Sum(b => b.TotalTaxAmount);

        var purchaseItems = await _purchaseDb.PurchaseBillItems
            .AsNoTracking()
            .Where(item => purchaseBillIds.Contains(item.PurchaseBillId))
            .ToListAsync(cancellationToken);

        var productIds = purchaseItems.Select(i => i.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var inwardHsn = purchaseItems
            .GroupBy(item =>
            {
                if (products.TryGetValue(item.ProductId, out var prod) && !string.IsNullOrWhiteSpace(prod.HsnCode))
                {
                    return prod.HsnCode.Trim();
                }
                return "UNCLASSIFIED";
            })
            .Select(g => new HsnTaxReportItemDto
            {
                HsnCode = g.Key,
                Description = $"HSN/SAC {g.Key}",
                Quantity = g.Sum(x => x.Quantity),
                UnitCode = g.FirstOrDefault()?.UnitCode ?? "UNIT",
                TotalTaxableValue = g.Sum(x => x.LineTotalBeforeTax),
                CgstRate = 0m,
                CgstAmount = g.Sum(x => x.CgstAmount),
                SgstRate = 0m,
                SgstAmount = g.Sum(x => x.SgstAmount),
                IgstRate = 0m,
                IgstAmount = g.Sum(x => x.IgstAmount),
                TotalTaxAmount = g.Sum(x => x.TotalTaxAmount)
            })
            .OrderBy(h => h.HsnCode)
            .ToList();

        // 3. Net Tax Payable (Output Tax minus Input Tax Credit)
        decimal netCgstPayable = Math.Max(0m, totalOutputCgst - totalInputCgst);
        decimal netSgstPayable = Math.Max(0m, totalOutputSgst - totalInputSgst);
        decimal netIgstPayable = Math.Max(0m, totalOutputIgst - totalInputIgst);
        decimal netTotalTaxPayable = netCgstPayable + netSgstPayable + netIgstPayable;

        return new StatutoryTaxReportDto
        {
            FromDate = start,
            ToDate = end,
            TotalTaxableOutward = totalTaxableOutward,
            TotalOutputCgst = totalOutputCgst,
            TotalOutputSgst = totalOutputSgst,
            TotalOutputIgst = totalOutputIgst,
            TotalOutputTax = totalOutputTax,
            TotalTaxableInward = totalTaxableInward,
            TotalInputCgst = totalInputCgst,
            TotalInputSgst = totalInputSgst,
            TotalInputIgst = totalInputIgst,
            TotalInputTax = totalInputTax,
            NetCgstPayable = netCgstPayable,
            NetSgstPayable = netSgstPayable,
            NetIgstPayable = netIgstPayable,
            NetTotalTaxPayable = netTotalTaxPayable,
            OutwardHsnBreakdown = outwardHsn,
            InwardHsnBreakdown = inwardHsn
        };
    }
}
