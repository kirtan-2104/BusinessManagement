using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payment.Services;

public class ReceivablesService : IReceivablesService
{
    private readonly PaymentDbContext _paymentDb;
    private readonly SalesDbContext _salesDb;
    private readonly MasterDataDbContext _masterDataDb;
    private readonly ITenantContext _tenantContext;

    public ReceivablesService(
        PaymentDbContext paymentDb,
        SalesDbContext salesDb,
        MasterDataDbContext masterDataDb,
        ITenantContext tenantContext)
    {
        _paymentDb = paymentDb;
        _salesDb = salesDb;
        _masterDataDb = masterDataDb;
        _tenantContext = tenantContext;
    }

    public async Task<ReceivablesSummaryDto> GetReceivablesSummaryAsync(CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var asOf = DateTime.UtcNow;

        // Open invoices
        var openInvoices = await _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId && (i.Status == SalesInvoiceStatus.Posted || i.Status == SalesInvoiceStatus.PartiallyPaid))
            .ToListAsync(ct);

        // Unallocated receipts (advances that reduce customer debt)
        var unallocatedReceipts = await _paymentDb.CustomerReceipts
            .Include(r => r.Allocations)
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && !r.IsReversed)
            .ToListAsync(ct);

        var totalInvoiceReceivables = openInvoices.Sum(i => i.OutstandingBalance);
        var totalUnallocated = unallocatedReceipts.Sum(r => r.UnallocatedAmount);
        var netReceivables = Math.Max(0m, totalInvoiceReceivables - totalUnallocated);

        // Overdue calculation
        var overdueInvoices = openInvoices.Where(i => i.DueDate < asOf).ToList();
        var totalOverdue = overdueInvoices.Sum(i => i.OutstandingBalance);

        var overdueCustomerIds = overdueInvoices.Select(i => i.CustomerId).Distinct().Count();
        var allCustomerIdsWithBalance = openInvoices.Select(i => i.CustomerId).Distinct().Count();

        return new ReceivablesSummaryDto(
            TotalReceivables: Math.Round(netReceivables, 2),
            TotalOverdue: Math.Round(totalOverdue, 2),
            OverdueCustomersCount: overdueCustomerIds,
            TotalCustomersWithBalance: allCustomerIdsWithBalance
        );
    }

    public async Task<IReadOnlyList<CustomerAgingDto>> GetCustomerAgingAsync(DateTime? asOfDate = null, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var referenceDate = asOfDate ?? DateTime.UtcNow;

        var openInvoices = await _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId && (i.Status == SalesInvoiceStatus.Posted || i.Status == SalesInvoiceStatus.PartiallyPaid))
            .ToListAsync(ct);

        var customerIds = openInvoices.Select(i => i.CustomerId).Distinct().ToList();

        var customers = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(c => customerIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);

        // Group open invoices by customer
        var grouped = openInvoices.GroupBy(i => i.CustomerId).ToList();
        var result = new List<CustomerAgingDto>();

        foreach (var group in grouped)
        {
            var customerId = group.Key;
            customers.TryGetValue(customerId, out var customer);

            decimal currentDue = 0m;
            decimal overdue1To30 = 0m;
            decimal overdue31To60 = 0m;
            decimal overdue61To90 = 0m;
            decimal overdueOver90 = 0m;

            DateTime? earliestDueDate = null;

            foreach (var inv in group)
            {
                var dueDate = inv.DueDate;
                if (earliestDueDate == null || dueDate < earliestDueDate)
                {
                    earliestDueDate = dueDate;
                }

                var daysOverdue = (int)(referenceDate.Date - dueDate.Date).TotalDays;

                if (daysOverdue <= 0)
                {
                    currentDue += inv.OutstandingBalance;
                }
                else if (daysOverdue <= 30)
                {
                    overdue1To30 += inv.OutstandingBalance;
                }
                else if (daysOverdue <= 60)
                {
                    overdue31To60 += inv.OutstandingBalance;
                }
                else if (daysOverdue <= 90)
                {
                    overdue61To90 += inv.OutstandingBalance;
                }
                else
                {
                    overdueOver90 += inv.OutstandingBalance;
                }
            }

            var totalOutstanding = currentDue + overdue1To30 + overdue31To60 + overdue61To90 + overdueOver90;

            result.Add(new CustomerAgingDto(
                CustomerId: customerId,
                CustomerName: customer?.Name ?? "Unknown Customer",
                CustomerCode: customer?.Code,
                TotalOutstanding: Math.Round(totalOutstanding, 2),
                CurrentDue: Math.Round(currentDue, 2),
                Overdue1To30: Math.Round(overdue1To30, 2),
                Overdue31To60: Math.Round(overdue31To60, 2),
                Overdue61To90: Math.Round(overdue61To90, 2),
                OverdueOver90: Math.Round(overdueOver90, 2),
                OpenInvoicesCount: group.Count(),
                EarliestDueDate: earliestDueDate
            ));
        }

        return result.OrderByDescending(r => r.TotalOutstanding).ToList();
    }

    public async Task<CustomerStatementDto> GetCustomerStatementAsync(
        Guid customerId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var customer = await _masterDataDb.Parties
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId, ct)
            ?? throw new KeyNotFoundException($"Customer {customerId} not found.");

        // 1. Calculate Opening Balance before fromDate
        // Prior posted sales invoices (+)
        var priorInvoicesTotal = await _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.CustomerId == customerId && i.InvoiceDate < fromDate && i.Status != SalesInvoiceStatus.Cancelled)
            .SumAsync(i => (decimal?)i.TotalAmount, ct) ?? 0m;

        // Prior customer receipts (-)
        var priorReceiptsTotal = await _paymentDb.CustomerReceipts
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.ReceiptDate < fromDate && !r.IsReversed)
            .SumAsync(r => (decimal?)r.Amount, ct) ?? 0m;

        // Prior sales returns (-)
        var priorReturnsTotal = await _salesDb.SalesReturns
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.ReturnDate < fromDate && r.Status == SalesReturnStatus.Completed)
            .SumAsync(r => (decimal?)r.TotalCreditAmount, ct) ?? 0m;

        var openingBalance = Math.Round(priorInvoicesTotal - priorReceiptsTotal - priorReturnsTotal, 2);

        // 2. Fetch transactions between fromDate and toDate
        var periodInvoices = await _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.CustomerId == customerId && i.InvoiceDate >= fromDate && i.InvoiceDate <= toDate && i.Status != SalesInvoiceStatus.Cancelled)
            .Select(i => new
            {
                Date = i.InvoiceDate,
                DocumentType = "Sales Invoice",
                DocumentNumber = i.InvoiceNumber,
                ReferenceNumber = (string?)null,
                DebitAmount = i.TotalAmount,
                CreditAmount = 0m,
                Notes = i.Notes
            })
            .ToListAsync(ct);

        var periodReceipts = await _paymentDb.CustomerReceipts
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.ReceiptDate >= fromDate && r.ReceiptDate <= toDate && !r.IsReversed)
            .Select(r => new
            {
                Date = r.ReceiptDate,
                DocumentType = "Customer Receipt",
                DocumentNumber = r.ReceiptNumber,
                ReferenceNumber = r.ReferenceNumber,
                DebitAmount = 0m,
                CreditAmount = r.Amount,
                Notes = r.Notes
            })
            .ToListAsync(ct);

        var periodReturns = await _salesDb.SalesReturns
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.ReturnDate >= fromDate && r.ReturnDate <= toDate && r.Status == SalesReturnStatus.Completed)
            .Select(r => new
            {
                Date = r.ReturnDate,
                DocumentType = "Sales Return",
                DocumentNumber = r.ReturnNumber,
                ReferenceNumber = (string?)null,
                DebitAmount = 0m,
                CreditAmount = r.TotalCreditAmount,
                Notes = (string?)r.Reason
            })
            .ToListAsync(ct);

        // Union and sort chronologically
        var rawTransactions = periodInvoices
            .Concat(periodReceipts)
            .Concat(periodReturns)
            .OrderBy(t => t.Date)
            .ToList();

        decimal runningBalance = openingBalance;
        decimal totalDebits = 0m;
        decimal totalCredits = 0m;

        var transactions = new List<StatementTransactionDto>();

        foreach (var t in rawTransactions)
        {
            runningBalance = Math.Round(runningBalance + t.DebitAmount - t.CreditAmount, 2);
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

        var closingBalance = Math.Round(openingBalance + totalDebits - totalCredits, 2);

        return new CustomerStatementDto(
            CustomerId: customer.Id,
            CustomerName: customer.Name,
            CustomerCode: customer.Code,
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
