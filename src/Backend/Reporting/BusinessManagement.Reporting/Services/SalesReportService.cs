using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Reporting.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Reporting.Services;

public class SalesReportService : ISalesReportService
{
    private readonly SalesDbContext _salesDb;
    private readonly MasterDataDbContext _masterDataDb;

    public SalesReportService(SalesDbContext salesDb, MasterDataDbContext masterDataDb)
    {
        _salesDb = salesDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<SalesReportDto> GetSalesReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? customerId = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.Status != SalesInvoiceStatus.Cancelled);

        if (fromDate.HasValue)
        {
            query = query.Where(i => i.InvoiceDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(i => i.InvoiceDate <= toDate.Value);
        }

        if (customerId.HasValue && customerId.Value != Guid.Empty)
        {
            query = query.Where(i => i.CustomerId == customerId.Value);
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(i => i.BranchId == branchId.Value);
        }

        var invoices = await query.ToListAsync(cancellationToken);
        var invoiceIds = invoices.Select(i => i.Id).ToList();

        var invoiceItems = await _salesDb.SalesInvoiceItems
            .AsNoTracking()
            .Where(item => invoiceIds.Contains(item.SalesInvoiceId))
            .ToListAsync(cancellationToken);

        // Product cost lookup for profit margin
        var productIds = invoiceItems.Select(item => item.ProductId).Distinct().ToList();
        var products = await _masterDataDb.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        decimal totalCost = 0m;
        foreach (var item in invoiceItems)
        {
            if (products.TryGetValue(item.ProductId, out var prod))
            {
                totalCost += item.Quantity * prod.PurchasePrice;
            }
        }

        decimal grossSales = invoices.Sum(i => i.SubTotal);
        decimal netTaxableSales = invoices.Sum(i => i.SubTotal);
        decimal totalTax = invoices.Sum(i => i.TotalTaxAmount);
        decimal totalInvoiced = invoices.Sum(i => i.TotalAmount);
        int invoiceCount = invoices.Count;
        decimal averageOrderValue = invoiceCount > 0 ? Math.Round(totalInvoiced / invoiceCount, 2) : 0m;
        decimal estimatedGrossProfit = netTaxableSales - totalCost;
        decimal estimatedMarginPercent = netTaxableSales > 0
            ? Math.Round((estimatedGrossProfit / netTaxableSales) * 100m, 2)
            : 0m;

        // Customer breakdown
        var customerIds = invoices.Select(i => i.CustomerId).Distinct().ToList();
        var customerParties = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => customerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var customerBreakdown = invoices
            .GroupBy(i => i.CustomerId)
            .Select(g =>
            {
                customerParties.TryGetValue(g.Key, out var party);
                return new CustomerSalesSummaryDto
                {
                    CustomerId = g.Key,
                    CustomerName = party?.Name ?? "Customer",
                    CustomerGstNumber = party?.GstNumber,
                    InvoicesCount = g.Count(),
                    SubTotal = g.Sum(x => x.SubTotal),
                    TaxAmount = g.Sum(x => x.TotalTaxAmount),
                    TotalBilled = g.Sum(x => x.TotalAmount),
                    PaidAmount = g.Sum(x => x.PaidAmount),
                    OutstandingBalance = g.Sum(x => x.OutstandingBalance)
                };
            })
            .OrderByDescending(c => c.TotalBilled)
            .ToList();

        // Product breakdown
        var productBreakdown = invoiceItems
            .GroupBy(item => item.ProductId)
            .Select(g =>
            {
                products.TryGetValue(g.Key, out var prod);
                return new ProductSalesSummaryDto
                {
                    ProductId = g.Key,
                    ProductCode = prod?.Code ?? "PROD",
                    ProductName = prod?.Name ?? "Product",
                    QuantitySold = g.Sum(x => x.Quantity),
                    UnitCode = prod?.BaseUnitCode ?? "UNIT",
                    TotalTaxableAmount = g.Sum(x => x.TaxableAmount),
                    TotalTax = g.Sum(x => x.CgstAmount + x.SgstAmount + x.IgstAmount),
                    TotalSalesAmount = g.Sum(x => x.LineTotal)
                };
            })
            .OrderByDescending(p => p.TotalSalesAmount)
            .ToList();

        return new SalesReportDto
        {
            GrossSales = grossSales,
            TotalDiscounts = 0m,
            NetTaxableSales = netTaxableSales,
            TotalTax = totalTax,
            TotalInvoiced = totalInvoiced,
            InvoiceCount = invoiceCount,
            AverageOrderValue = averageOrderValue,
            EstimatedCost = Math.Round(totalCost, 2),
            EstimatedGrossProfit = Math.Round(estimatedGrossProfit, 2),
            EstimatedMarginPercent = estimatedMarginPercent,
            Customers = customerBreakdown,
            Products = productBreakdown
        };
    }
}
