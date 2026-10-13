using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payment.Services;

public class PayablesService : IPayablesService
{
    private readonly PaymentDbContext _paymentDb;
    private readonly PurchaseDbContext _purchaseDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly ITenantContext _tenantContext;

    public PayablesService(
        PaymentDbContext paymentDb,
        PurchaseDbContext purchaseDb,
        MasterDataDbContext masterDataDb,
        ITenantContext tenantContext)
    {
        _paymentDb = paymentDb;
        _purchaseDb = purchaseDb;
        _masterDataDb = masterDataDb;
        _tenantContext = tenantContext;
    }

    public async Task<PayablesSummaryDto> GetPayablesSummaryAsync(CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var asOf = DateTime.UtcNow;

        // Open bills
        var openBills = await _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && (b.Status == PurchaseBillStatus.Posted || b.Status == PurchaseBillStatus.PartiallyPaid))
            .ToListAsync(ct);

        // Unallocated payments (advances that reduce liability)
        var unallocatedPayments = await _paymentDb.SupplierPayments
            .Include(p => p.Allocations)
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && !p.IsReversed)
            .ToListAsync(ct);

        var totalBillPayables = openBills.Sum(b => b.BalanceDue);
        var totalUnallocated = unallocatedPayments.Sum(p => p.UnallocatedAmount);
        var netPayables = Math.Max(0m, totalBillPayables - totalUnallocated);

        // Overdue calculation
        var overdueBills = openBills.Where(b => b.DueDate < asOf).ToList();
        var totalOverdue = overdueBills.Sum(b => b.BalanceDue);

        var overdueSupplierIds = overdueBills.Select(b => b.SupplierId).Distinct().Count();
        var allSupplierIdsWithBalance = openBills.Select(b => b.SupplierId).Distinct().Count();

        return new PayablesSummaryDto(
            TotalPayables: Math.Round(netPayables, 2),
            TotalOverdue: Math.Round(totalOverdue, 2),
            OverdueSuppliersCount: overdueSupplierIds,
            TotalSuppliersWithBalance: allSupplierIdsWithBalance
        );
    }

    public async Task<IReadOnlyList<SupplierAgingDto>> GetSupplierAgingAsync(DateTime? asOfDate = null, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var referenceDate = asOfDate ?? DateTime.UtcNow;

        var openBills = await _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && (b.Status == PurchaseBillStatus.Posted || b.Status == PurchaseBillStatus.PartiallyPaid))
            .ToListAsync(ct);

        var supplierIds = openBills.Select(b => b.SupplierId).Distinct().ToList();

        var suppliers = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, ct);

        // Group open bills by supplier
        var grouped = openBills.GroupBy(b => b.SupplierId).ToList();
        var result = new List<SupplierAgingDto>();

        foreach (var group in grouped)
        {
            var supplierId = group.Key;
            suppliers.TryGetValue(supplierId, out var supplier);

            decimal currentDue = 0m;
            decimal overdue1To30 = 0m;
            decimal overdue31To60 = 0m;
            decimal overdue61To90 = 0m;
            decimal overdueOver90 = 0m;

            DateTime? earliestDueDate = null;

            foreach (var bill in group)
            {
                var dueDate = bill.DueDate;
                if (earliestDueDate == null || dueDate < earliestDueDate)
                {
                    earliestDueDate = dueDate;
                }

                var daysOverdue = (int)(referenceDate.Date - dueDate.Date).TotalDays;

                if (daysOverdue <= 0)
                {
                    currentDue += bill.BalanceDue;
                }
                else if (daysOverdue <= 30)
                {
                    overdue1To30 += bill.BalanceDue;
                }
                else if (daysOverdue <= 60)
                {
                    overdue31To60 += bill.BalanceDue;
                }
                else if (daysOverdue <= 90)
                {
                    overdue61To90 += bill.BalanceDue;
                }
                else
                {
                    overdueOver90 += bill.BalanceDue;
                }
            }

            var totalOutstanding = currentDue + overdue1To30 + overdue31To60 + overdue61To90 + overdueOver90;

            result.Add(new SupplierAgingDto(
                SupplierId: supplierId,
                SupplierName: supplier?.Name ?? "Unknown Supplier",
                SupplierCode: supplier?.Code,
                TotalOutstanding: Math.Round(totalOutstanding, 2),
                CurrentDue: Math.Round(currentDue, 2),
                Overdue1To30: Math.Round(overdue1To30, 2),
                Overdue31To60: Math.Round(overdue31To60, 2),
                Overdue61To90: Math.Round(overdue61To90, 2),
                OverdueOver90: Math.Round(overdueOver90, 2),
                OpenBillsCount: group.Count(),
                EarliestDueDate: earliestDueDate
            ));
        }

        return result.OrderByDescending(r => r.TotalOutstanding).ToList();
    }

    public async Task<SupplierStatementDto> GetSupplierStatementAsync(
        Guid supplierId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var supplier = await _masterDataDb.Parties
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == supplierId, ct)
            ?? throw new KeyNotFoundException($"Supplier {supplierId} not found.");

        // 1. Calculate Opening Balance before fromDate
        // Prior posted purchase bills (+)
        var priorBillsTotal = await _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.SupplierId == supplierId && b.BillDate < fromDate && b.Status != PurchaseBillStatus.Cancelled)
            .SumAsync(b => (decimal?)b.TotalAmount, ct) ?? 0m;

        // Prior supplier payments (-)
        var priorPaymentsTotal = await _paymentDb.SupplierPayments
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.SupplierId == supplierId && p.PaymentDate < fromDate && !p.IsReversed)
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

        var openingBalance = Math.Round(priorBillsTotal - priorPaymentsTotal, 2);

        // 2. Fetch transactions between fromDate and toDate
        var periodBills = await _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.SupplierId == supplierId && b.BillDate >= fromDate && b.BillDate <= toDate && b.Status != PurchaseBillStatus.Cancelled)
            .Select(b => new
            {
                Date = b.BillDate,
                DocumentType = "Purchase Bill",
                DocumentNumber = b.BillNumber,
                ReferenceNumber = (string?)b.SupplierInvoiceNumber,
                DebitAmount = 0m,
                CreditAmount = b.TotalAmount,
                Notes = (string?)b.Notes
            })
            .ToListAsync(ct);

        var periodPayments = await _paymentDb.SupplierPayments
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.SupplierId == supplierId && p.PaymentDate >= fromDate && p.PaymentDate <= toDate && !p.IsReversed)
            .Select(p => new
            {
                Date = p.PaymentDate,
                DocumentType = "Supplier Payment",
                DocumentNumber = p.PaymentNumber,
                ReferenceNumber = p.ReferenceNumber,
                DebitAmount = p.Amount,
                CreditAmount = 0m,
                Notes = p.Notes
            })
            .ToListAsync(ct);

        // Union and sort chronologically
        var rawTransactions = periodBills
            .Concat(periodPayments)
            .OrderBy(t => t.Date)
            .ToList();

        decimal runningBalance = openingBalance;
        decimal totalDebits = 0m;
        decimal totalCredits = 0m;

        var transactions = new List<StatementTransactionDto>();

        foreach (var t in rawTransactions)
        {
            // Credit increases payable liability, Debit decreases it
            runningBalance = Math.Round(runningBalance + t.CreditAmount - t.DebitAmount, 2);
            totalDebits += t.DebitAmount;
            totalCredits += t.CreditAmount;

            transactions.Add(new StatementTransactionDto(
                Date: t.Date,
                DocumentType: t.DocumentType,
                DocumentNumber: t.DocumentNumber,
                ReferenceNumber: t.ReferenceNumber,
                DebitAmount: Math.Round(t.DebitAmount, 2),
                CreditAmount: Math.Round(t.CreditAmount, 2),
                RunningBalance: runningBalance,
                Notes: t.Notes
            ));
        }

        var closingBalance = Math.Round(openingBalance + totalCredits - totalDebits, 2);

        return new SupplierStatementDto(
            SupplierId: supplier.Id,
            SupplierName: supplier.Name,
            SupplierCode: supplier.Code,
            FromDate: fromDate,
            ToDate: toDate,
            OpeningBalance: openingBalance,
            TotalDebits: Math.Round(totalDebits, 2),
            TotalCredits: Math.Round(totalCredits, 2),
            ClosingBalance: closingBalance,
            Transactions: transactions
        );
    }
}
