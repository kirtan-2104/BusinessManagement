using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Reporting.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Reporting.Services;

public class OwnerDashboardService : IOwnerDashboardService
{
    private readonly SalesDbContext _salesDb;
    private readonly PurchaseDbContext _purchaseDb;
    private readonly PaymentDbContext _paymentDb;
    private readonly InventoryDbContext _inventoryDb;
    private readonly MasterDataDbContext _masterDataDb;

    public OwnerDashboardService(
        SalesDbContext salesDb,
        PurchaseDbContext purchaseDb,
        PaymentDbContext paymentDb,
        InventoryDbContext inventoryDb,
        MasterDataDbContext masterDataDb)
    {
        _salesDb = salesDb;
        _purchaseDb = purchaseDb;
        _paymentDb = paymentDb;
        _inventoryDb = inventoryDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<OwnerDashboardDto> GetDashboardAsync(
        string period = "30d",
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var (fromDate, toDate) = ResolvePeriodDates(period, now);

        // 1. Sales query
        var salesQuery = _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.Status != SalesInvoiceStatus.Cancelled);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            salesQuery = salesQuery.Where(i => i.BranchId == branchId.Value);
        }

        var periodSalesQuery = salesQuery.Where(i => i.InvoiceDate >= fromDate && i.InvoiceDate <= toDate);

        var totalRevenue = await periodSalesQuery
            .SumAsync(i => (decimal?)i.TotalAmount, cancellationToken) ?? 0m;

        // Receivables (overall current state)
        var totalReceivables = await salesQuery
            .Where(i => i.OutstandingBalance > 0)
            .SumAsync(i => (decimal?)i.OutstandingBalance, cancellationToken) ?? 0m;

        var overdueReceivables = await salesQuery
            .Where(i => i.OutstandingBalance > 0 && i.DueDate < now)
            .SumAsync(i => (decimal?)i.OutstandingBalance, cancellationToken) ?? 0m;

        // 2. Purchases query
        var purchaseQuery = _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => !b.IsDeleted && b.Status != PurchaseBillStatus.Cancelled);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            purchaseQuery = purchaseQuery.Where(b => b.BranchId == branchId.Value);
        }

        var periodPurchasesQuery = purchaseQuery.Where(b => b.BillDate >= fromDate && b.BillDate <= toDate);

        var totalPurchases = await periodPurchasesQuery
            .SumAsync(b => (decimal?)b.TotalAmount, cancellationToken) ?? 0m;

        // Payables (overall current state)
        var totalPayables = await purchaseQuery
            .Where(b => b.BalanceDue > 0)
            .SumAsync(b => (decimal?)b.BalanceDue, cancellationToken) ?? 0m;

        var overduePayables = await purchaseQuery
            .Where(b => b.BalanceDue > 0 && b.DueDate < now)
            .SumAsync(b => (decimal?)b.BalanceDue, cancellationToken) ?? 0m;

        // 3. Expenses query
        var expenseQuery = _paymentDb.ExpenseEntries
            .AsNoTracking()
            .Where(e => !e.IsDeleted && e.Status != ExpenseStatus.Cancelled);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            expenseQuery = expenseQuery.Where(e => e.BranchId == branchId.Value);
        }

        var totalExpenses = await expenseQuery
            .Where(e => e.ExpenseDate >= fromDate && e.ExpenseDate <= toDate)
            .SumAsync(e => (decimal?)e.TotalAmount, cancellationToken) ?? 0m;

        // 4. Cash Flow (Customer Receipts - Supplier Payments - Expenses in period)
        var receiptsQuery = _paymentDb.CustomerReceipts
            .AsNoTracking()
            .Where(r => !r.IsDeleted && !r.IsReversed && r.ReceiptDate >= fromDate && r.ReceiptDate <= toDate);

        var totalReceipts = await receiptsQuery
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;

        var supplierPaymentsQuery = _paymentDb.SupplierPayments
            .AsNoTracking()
            .Where(p => !p.IsDeleted && !p.IsReversed && p.PaymentDate >= fromDate && p.PaymentDate <= toDate);

        var totalSupplierPayments = await supplierPaymentsQuery
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var netCashFlow = totalReceipts - totalSupplierPayments - totalExpenses;

        // 5. Inventory Valuation & Product Quantities
        var stockMovements = await _inventoryDb.StockMovements
            .AsNoTracking()
            .GroupBy(m => m.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                TotalQty = g.Sum(x => x.Quantity),
                AvgCost = g.Where(x => x.Quantity > 0 && x.UnitCost > 0)
                           .Select(x => (decimal?)x.UnitCost)
                           .Average() ?? 0m
            })
            .ToListAsync(cancellationToken);

        var products = await _masterDataDb.Products
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.IsActive)
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.Name,
                p.BaseUnitCode,
                p.PurchasePrice
            })
            .ToListAsync(cancellationToken);

        var productMap = products.ToDictionary(p => p.Id);

        decimal stockValuation = 0m;
        var lowStockAlerts = new List<LowStockAlertDto>();

        foreach (var stock in stockMovements)
        {
            if (!productMap.TryGetValue(stock.ProductId, out var prod))
                continue;

            var unitCost = stock.AvgCost > 0 ? stock.AvgCost : prod.PurchasePrice;
            var itemValuation = Math.Max(0m, stock.TotalQty * unitCost);
            stockValuation += itemValuation;

            const decimal defaultReorderLevel = 25m;
            if (stock.TotalQty <= defaultReorderLevel)
            {
                lowStockAlerts.Add(new LowStockAlertDto
                {
                    ProductId = prod.Id,
                    ProductCode = prod.Code,
                    ProductName = prod.Name,
                    UnitCode = prod.BaseUnitCode,
                    CurrentStock = stock.TotalQty,
                    ReorderLevel = defaultReorderLevel,
                    Shortage = Math.Max(0m, defaultReorderLevel - stock.TotalQty)
                });
            }
        }

        // Also check products that have 0 movements (0 stock)
        foreach (var prod in products)
        {
            if (stockMovements.All(s => s.ProductId != prod.Id))
            {
                const decimal defaultReorderLevel = 25m;
                lowStockAlerts.Add(new LowStockAlertDto
                {
                    ProductId = prod.Id,
                    ProductCode = prod.Code,
                    ProductName = prod.Name,
                    UnitCode = prod.BaseUnitCode,
                    CurrentStock = 0m,
                    ReorderLevel = defaultReorderLevel,
                    Shortage = defaultReorderLevel
                });
            }
        }

        // 6. Gross Profit Calculation
        var grossProfit = totalRevenue - totalPurchases;
        var grossMarginPercent = totalRevenue > 0
            ? Math.Round((grossProfit / totalRevenue) * 100m, 2)
            : 0m;

        // 7. Monthly Trends (Last 6 calendar months)
        var monthlyTrends = new List<MonthlyTrendDto>();
        for (int i = 5; i >= 0; i--)
        {
            var targetMonthDate = now.AddMonths(-i);
            var mStart = new DateTime(targetMonthDate.Year, targetMonthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var mEnd = mStart.AddMonths(1).AddTicks(-1);

            var mSales = await salesQuery
                .Where(x => x.InvoiceDate >= mStart && x.InvoiceDate <= mEnd)
                .SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0m;

            var mPurchases = await purchaseQuery
                .Where(x => x.BillDate >= mStart && x.BillDate <= mEnd)
                .SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0m;

            var mExpenses = await expenseQuery
                .Where(x => x.ExpenseDate >= mStart && x.ExpenseDate <= mEnd)
                .SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0m;

            monthlyTrends.Add(new MonthlyTrendDto
            {
                Month = mStart.ToString("MMM yyyy"),
                Year = mStart.Year,
                MonthNumber = mStart.Month,
                SalesRevenue = mSales,
                PurchaseSpend = mPurchases,
                OperatingExpenses = mExpenses,
                NetProfit = mSales - mPurchases - mExpenses
            });
        }

        // 8. Top 5 Products by Revenue
        var invoiceIds = await periodSalesQuery
            .Select(i => i.Id)
            .ToListAsync(cancellationToken);

        var topProductsRaw = await _salesDb.SalesInvoiceItems
            .AsNoTracking()
            .Where(item => invoiceIds.Contains(item.SalesInvoiceId))
            .GroupBy(item => item.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                TotalQty = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .Take(5)
            .ToListAsync(cancellationToken);

        var topProducts = topProductsRaw.Select(tp =>
        {
            productMap.TryGetValue(tp.ProductId, out var prod);
            return new TopProductDto
            {
                ProductId = tp.ProductId,
                ProductCode = prod?.Code ?? "PROD",
                ProductName = prod?.Name ?? "Product",
                QuantitySold = tp.TotalQty,
                UnitCode = prod?.BaseUnitCode ?? "UNIT",
                Revenue = tp.TotalRevenue
            };
        }).ToList();

        // 9. Top 5 Customers by Billed Revenue
        var topCustomersRaw = await periodSalesQuery
            .GroupBy(i => i.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                InvoicesCount = g.Count(),
                TotalBilled = g.Sum(x => x.TotalAmount),
                Outstanding = g.Sum(x => x.OutstandingBalance)
            })
            .OrderByDescending(x => x.TotalBilled)
            .Take(5)
            .ToListAsync(cancellationToken);

        var customerIds = topCustomersRaw.Select(c => c.CustomerId).ToList();
        var customerParties = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => customerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var topCustomers = topCustomersRaw.Select(c =>
        {
            customerParties.TryGetValue(c.CustomerId, out var party);
            return new TopCustomerDto
            {
                CustomerId = c.CustomerId,
                CustomerCode = party?.Code ?? "CUST",
                CustomerName = party?.Name ?? "Valued Customer",
                InvoicesCount = c.InvoicesCount,
                TotalBilled = c.TotalBilled,
                OutstandingBalance = c.Outstanding
            };
        }).ToList();

        return new OwnerDashboardDto
        {
            Kpis = new KpiSummaryDto
            {
                TotalRevenue = totalRevenue,
                TotalPurchases = totalPurchases,
                GrossProfit = grossProfit,
                GrossProfitMarginPercent = grossMarginPercent,
                StockValuation = stockValuation,
                TotalReceivables = totalReceivables,
                OverdueReceivables = overdueReceivables,
                TotalPayables = totalPayables,
                OverduePayables = overduePayables,
                TotalExpenses = totalExpenses,
                NetCashFlow = netCashFlow
            },
            MonthlyTrends = monthlyTrends,
            TopProducts = topProducts,
            TopCustomers = topCustomers,
            LowStockAlerts = lowStockAlerts.OrderBy(a => a.CurrentStock).Take(10).ToList(),
            GeneratedAt = now,
            Period = period
        };
    }

    private static (DateTime fromDate, DateTime toDate) ResolvePeriodDates(string period, DateTime now)
    {
        return period.ToLowerInvariant() switch
        {
            "7d" => (now.AddDays(-7), now),
            "30d" => (now.AddDays(-30), now),
            "month" => (new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc), now),
            "quarter" => (new DateTime(now.Year, ((now.Month - 1) / 3) * 3 + 1, 1, 0, 0, 0, DateTimeKind.Utc), now),
            "year" => (new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc), now),
            "all" => (DateTime.MinValue, now),
            _ => (now.AddDays(-30), now)
        };
    }
}
