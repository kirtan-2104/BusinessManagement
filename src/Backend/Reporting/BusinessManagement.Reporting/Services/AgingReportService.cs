using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Reporting.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Reporting.Services;

public class AgingReportService : IAgingReportService
{
    private readonly SalesDbContext _salesDb;
    private readonly PurchaseDbContext _purchaseDb;
    private readonly MasterDataDbContext _masterDataDb;

    public AgingReportService(
        SalesDbContext salesDb,
        PurchaseDbContext purchaseDb,
        MasterDataDbContext masterDataDb)
    {
        _salesDb = salesDb;
        _purchaseDb = purchaseDb;
        _masterDataDb = masterDataDb;
    }

    public async Task<ConsolidatedAgingReportDto> GetAgingReportAsync(
        string type = "All",
        DateTime? asOfDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var asOf = asOfDate ?? DateTime.UtcNow;
        var result = new ConsolidatedAgingReportDto
        {
            AsOfDate = asOf
        };

        var includeReceivables = string.Equals(type, "All", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(type, "Receivables", StringComparison.OrdinalIgnoreCase);

        var includePayables = string.Equals(type, "All", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(type, "Payables", StringComparison.OrdinalIgnoreCase);

        if (includeReceivables)
        {
            result.Receivables = await BuildReceivablesAgingAsync(asOf, branchId, cancellationToken);
        }

        if (includePayables)
        {
            result.Payables = await BuildPayablesAgingAsync(asOf, branchId, cancellationToken);
        }

        return result;
    }

    private async Task<AgingSummaryDto> BuildReceivablesAgingAsync(
        DateTime asOf,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        var query = _salesDb.SalesInvoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.Status != SalesInvoiceStatus.Cancelled && i.OutstandingBalance > 0);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(i => i.BranchId == branchId.Value);
        }

        var openInvoices = await query.ToListAsync(cancellationToken);

        var customerIds = openInvoices.Select(i => i.CustomerId).Distinct().ToList();
        var customerParties = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => customerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var partyAgingMap = new Dictionary<Guid, PartyAgingDto>();

        foreach (var inv in openInvoices)
        {
            if (!partyAgingMap.TryGetValue(inv.CustomerId, out var partyAging))
            {
                customerParties.TryGetValue(inv.CustomerId, out var party);
                partyAging = new PartyAgingDto
                {
                    PartyId = inv.CustomerId,
                    PartyCode = party?.Code ?? "CUST",
                    PartyName = party?.Name ?? "Customer",
                    Phone = party?.Phone
                };
                partyAgingMap[inv.CustomerId] = partyAging;
            }

            int daysPastDue = AgingCalculator.CalculateDaysPastDue(inv.DueDate, asOf);
            string bucket = AgingCalculator.GetAgingBucket(daysPastDue);

            partyAging.TotalOutstanding += inv.OutstandingBalance;
            switch (bucket)
            {
                case AgingCalculator.BucketCurrent:
                    partyAging.Current += inv.OutstandingBalance;
                    break;
                case AgingCalculator.BucketDays1To30:
                    partyAging.Days1To30 += inv.OutstandingBalance;
                    break;
                case AgingCalculator.BucketDays31To60:
                    partyAging.Days31To60 += inv.OutstandingBalance;
                    break;
                case AgingCalculator.BucketDays61To90:
                    partyAging.Days61To90 += inv.OutstandingBalance;
                    break;
                default:
                    partyAging.Days90Plus += inv.OutstandingBalance;
                    break;
            }

            partyAging.Invoices.Add(new AgingInvoiceDto
            {
                DocumentId = inv.Id,
                DocumentNumber = inv.InvoiceNumber,
                DocumentDate = inv.InvoiceDate,
                DueDate = inv.DueDate,
                TotalAmount = inv.TotalAmount,
                PaidAmount = inv.PaidAmount,
                OutstandingAmount = inv.OutstandingBalance,
                DaysPastDue = daysPastDue,
                AgingBucket = bucket
            });
        }

        var partyList = partyAgingMap.Values.OrderByDescending(p => p.TotalOutstanding).ToList();

        return new AgingSummaryDto
        {
            TotalOutstanding = partyList.Sum(p => p.TotalOutstanding),
            Current = partyList.Sum(p => p.Current),
            Days1To30 = partyList.Sum(p => p.Days1To30),
            Days31To60 = partyList.Sum(p => p.Days31To60),
            Days61To90 = partyList.Sum(p => p.Days61To90),
            Days90Plus = partyList.Sum(p => p.Days90Plus),
            Breakdown = partyList
        };
    }

    private async Task<AgingSummaryDto> BuildPayablesAgingAsync(
        DateTime asOf,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        var query = _purchaseDb.PurchaseBills
            .AsNoTracking()
            .Where(b => !b.IsDeleted && b.Status != PurchaseBillStatus.Cancelled && b.BalanceDue > 0);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(b => b.BranchId == branchId.Value);
        }

        var openBills = await query.ToListAsync(cancellationToken);

        var supplierIds = openBills.Select(b => b.SupplierId).Distinct().ToList();
        var supplierParties = await _masterDataDb.Parties
            .AsNoTracking()
            .Where(p => supplierIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var partyAgingMap = new Dictionary<Guid, PartyAgingDto>();

        foreach (var bill in openBills)
        {
            if (!partyAgingMap.TryGetValue(bill.SupplierId, out var partyAging))
            {
                supplierParties.TryGetValue(bill.SupplierId, out var party);
                partyAging = new PartyAgingDto
                {
                    PartyId = bill.SupplierId,
                    PartyCode = party?.Code ?? "SUPP",
                    PartyName = party?.Name ?? "Supplier",
                    Phone = party?.Phone
                };
                partyAgingMap[bill.SupplierId] = partyAging;
            }

            int daysPastDue = AgingCalculator.CalculateDaysPastDue(bill.DueDate, asOf);
            string bucket = AgingCalculator.GetAgingBucket(daysPastDue);

            partyAging.TotalOutstanding += bill.BalanceDue;
            switch (bucket)
            {
                case AgingCalculator.BucketCurrent:
                    partyAging.Current += bill.BalanceDue;
                    break;
                case AgingCalculator.BucketDays1To30:
                    partyAging.Days1To30 += bill.BalanceDue;
                    break;
                case AgingCalculator.BucketDays31To60:
                    partyAging.Days31To60 += bill.BalanceDue;
                    break;
                case AgingCalculator.BucketDays61To90:
                    partyAging.Days61To90 += bill.BalanceDue;
                    break;
                default:
                    partyAging.Days90Plus += bill.BalanceDue;
                    break;
            }

            partyAging.Invoices.Add(new AgingInvoiceDto
            {
                DocumentId = bill.Id,
                DocumentNumber = bill.BillNumber,
                DocumentDate = bill.BillDate,
                DueDate = bill.DueDate,
                TotalAmount = bill.TotalAmount,
                PaidAmount = bill.PaidAmount,
                OutstandingAmount = bill.BalanceDue,
                DaysPastDue = daysPastDue,
                AgingBucket = bucket
            });
        }

        var partyList = partyAgingMap.Values.OrderByDescending(p => p.TotalOutstanding).ToList();

        return new AgingSummaryDto
        {
            TotalOutstanding = partyList.Sum(p => p.TotalOutstanding),
            Current = partyList.Sum(p => p.Current),
            Days1To30 = partyList.Sum(p => p.Days1To30),
            Days31To60 = partyList.Sum(p => p.Days31To60),
            Days61To90 = partyList.Sum(p => p.Days61To90),
            Days90Plus = partyList.Sum(p => p.Days90Plus),
            Breakdown = partyList
        };
    }
}
