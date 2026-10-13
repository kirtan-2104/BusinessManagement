using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Core.Services;

public class GeneralLedgerService : IGeneralLedgerService
{
    private readonly FinanceDbContext _db;
    private readonly IAccountService _accountService;

    public GeneralLedgerService(FinanceDbContext db, IAccountService accountService)
    {
        _db = db;
        _accountService = accountService;
    }

    public async Task<AccountLedgerStatementDto> GetAccountLedgerStatementAsync(
        Guid accountId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken ct = default)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account == null)
            throw new KeyNotFoundException($"Account '{accountId}' was not found.");

        var from = (fromDate ?? DateTime.UtcNow.AddDays(-30)).Date;
        var to = (toDate ?? DateTime.UtcNow).Date;

        var isDebitNormal = account.Classification is AccountClassification.Asset or AccountClassification.Expense;

        // Calculate opening balance before `from` date
        var priorLines = await _db.JournalEntryLines
            .Where(l => l.AccountId == accountId &&
                        l.JournalEntry.Status != JournalEntryStatus.Draft &&
                        l.JournalEntry.Date < from)
            .Select(l => new { l.Debit, l.Credit })
            .ToListAsync(ct);

        var priorDebit = priorLines.Sum(l => l.Debit);
        var priorCredit = priorLines.Sum(l => l.Credit);

        decimal openingBalance = isDebitNormal
            ? priorDebit - priorCredit
            : priorCredit - priorDebit;

        // Query transactions within date window
        var periodLines = await _db.JournalEntryLines
            .Include(l => l.JournalEntry)
            .Where(l => l.AccountId == accountId &&
                        l.JournalEntry.Status != JournalEntryStatus.Draft &&
                        l.JournalEntry.Date >= from &&
                        l.JournalEntry.Date <= to)
            .OrderBy(l => l.JournalEntry.Date)
            .ThenBy(l => l.JournalEntry.CreatedAt)
            .ToListAsync(ct);

        var transactions = new List<LedgerTransactionLineDto>();
        decimal runningBalance = openingBalance;
        decimal totalDebits = 0;
        decimal totalCredits = 0;

        foreach (var line in periodLines)
        {
            totalDebits += line.Debit;
            totalCredits += line.Credit;

            if (isDebitNormal)
            {
                runningBalance += (line.Debit - line.Credit);
            }
            else
            {
                runningBalance += (line.Credit - line.Debit);
            }

            transactions.Add(new LedgerTransactionLineDto(
                line.JournalEntry.Date,
                line.JournalEntry.EntryNumber,
                line.JournalEntryId,
                line.JournalEntry.SourceType,
                line.JournalEntry.SourceDocumentNumber,
                line.Description ?? line.JournalEntry.Narration,
                line.Debit,
                line.Credit,
                runningBalance));
        }

        return new AccountLedgerStatementDto(
            account.Id,
            account.Code,
            account.Name,
            account.Classification,
            account.Category,
            account.Currency,
            from,
            to,
            openingBalance,
            totalDebits,
            totalCredits,
            runningBalance,
            transactions);
    }

    public async Task<TrialBalanceReportDto> GetTrialBalanceAsync(
        DateTime? asOfDate = null,
        CancellationToken ct = default)
    {
        await _accountService.SeedStandardAccountsIfEmptyAsync(ct);

        var asOf = (asOfDate ?? DateTime.UtcNow).Date;

        var accounts = await _db.Accounts
            .AsNoTracking()
            .OrderBy(a => a.Code)
            .ToListAsync(ct);

        var lines = await _db.JournalEntryLines
            .Where(l => l.JournalEntry.Status != JournalEntryStatus.Draft &&
                        l.JournalEntry.Date <= asOf)
            .GroupBy(l => l.AccountId)
            .Select(g => new
            {
                AccountId = g.Key,
                TotalDebit = g.Sum(l => l.Debit),
                TotalCredit = g.Sum(l => l.Credit)
            })
            .ToListAsync(ct);

        var lineLookup = lines.ToDictionary(l => l.AccountId);

        var items = new List<TrialBalanceItemDto>();
        decimal totalDebit = 0;
        decimal totalCredit = 0;

        foreach (var acc in accounts)
        {
            decimal debit = 0;
            decimal credit = 0;

            if (lineLookup.TryGetValue(acc.Id, out var val))
            {
                debit = val.TotalDebit;
                credit = val.TotalCredit;
            }

            decimal netDebit = 0;
            decimal netCredit = 0;

            if (debit > credit)
            {
                netDebit = debit - credit;
            }
            else if (credit > debit)
            {
                netCredit = credit - debit;
            }

            totalDebit += netDebit;
            totalCredit += netCredit;

            items.Add(new TrialBalanceItemDto(
                acc.Id,
                acc.Code,
                acc.Name,
                acc.Classification,
                acc.Category,
                debit,
                credit,
                netDebit,
                netCredit));
        }

        var difference = Math.Abs(totalDebit - totalCredit);
        var isBalanced = difference < 0.01m;

        return new TrialBalanceReportDto(
            asOf,
            totalDebit,
            totalCredit,
            isBalanced,
            difference,
            items);
    }
}
