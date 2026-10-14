using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.Platform.Ai.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Ai.Tools;

public class FinancialOverviewTool : IAiTool
{
    private readonly FinanceDbContext _financeDb;

    public string Name => "query_financial_overview";
    public string Description => "Queries financial ledger balances, revenue vs expenses, net operating income, and cash/bank positions.";
    public string? RequiredPermission => "ACCOUNT_VIEW";

    public Dictionary<string, string> ParameterDescriptions => new()
    {
        ["accountType"] = "Optional filter by account classification (Asset, Liability, Equity, Revenue, Expense)."
    };

    public FinancialOverviewTool(FinanceDbContext financeDb)
    {
        _financeDb = financeDb;
    }

    public async Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default)
    {
        var accounts = await _financeDb.Accounts.AsNoTracking().ToListAsync(cancellationToken);

        // Group posted journal entry lines by AccountId
        var lineTotals = await _financeDb.JournalEntryLines
            .AsNoTracking()
            .Where(l => l.JournalEntry.Status != JournalEntryStatus.Draft)
            .GroupBy(l => l.AccountId)
            .Select(g => new
            {
                AccountId = g.Key,
                TotalDebit = g.Sum(l => l.Debit),
                TotalCredit = g.Sum(l => l.Credit)
            })
            .ToDictionaryAsync(l => l.AccountId, cancellationToken);

        decimal revenueTotal = 0;
        decimal expenseTotal = 0;
        decimal assetsTotal = 0;
        decimal liabilitiesTotal = 0;
        decimal cashBankTotal = 0;

        var accountSummaries = new List<AccountBalanceSummary>();

        foreach (var acc in accounts)
        {
            decimal debit = 0;
            decimal credit = 0;
            if (lineTotals.TryGetValue(acc.Id, out var val))
            {
                debit = val.TotalDebit;
                credit = val.TotalCredit;
            }

            decimal netBalance = acc.Classification switch
            {
                AccountClassification.Asset => debit - credit,
                AccountClassification.Expense => debit - credit,
                AccountClassification.Liability => credit - debit,
                AccountClassification.Equity => credit - debit,
                AccountClassification.Revenue => credit - debit,
                _ => debit - credit
            };

            switch (acc.Classification)
            {
                case AccountClassification.Revenue:
                    revenueTotal += netBalance;
                    break;
                case AccountClassification.Expense:
                    expenseTotal += netBalance;
                    break;
                case AccountClassification.Asset:
                    assetsTotal += netBalance;
                    if (acc.Category == AccountCategory.BankAndCash ||
                        acc.Name.ToLower().Contains("cash") || acc.Name.ToLower().Contains("bank"))
                    {
                        cashBankTotal += netBalance;
                    }
                    break;
                case AccountClassification.Liability:
                    liabilitiesTotal += netBalance;
                    break;
            }

            accountSummaries.Add(new AccountBalanceSummary(
                acc.Code,
                acc.Name,
                acc.Classification.ToString(),
                acc.Category.ToString(),
                netBalance
            ));
        }

        var netOperatingIncome = revenueTotal - expenseTotal;

        var topAccounts = accountSummaries
            .OrderByDescending(a => Math.Abs(a.Balance))
            .Take(6)
            .ToList();

        var summary = $"Financial Summary: Total Revenue is {revenueTotal:C0}, Operating Expenses {expenseTotal:C0}, resulting in Net Income of {netOperatingIncome:C0}. Liquid Cash & Bank balances: {cashBankTotal:C0}.";

        var dataCard = new AiDataCardDto(
            "MetricsGrid",
            "General Ledger & Financial Position",
            "Current fiscal balances",
            new
            {
                TotalRevenue = revenueTotal,
                TotalExpenses = expenseTotal,
                NetOperatingIncome = netOperatingIncome,
                TotalAssets = assetsTotal,
                TotalLiabilities = liabilitiesTotal,
                LiquidCashBank = cashBankTotal,
                TopAccounts = topAccounts
            }
        );

        return new AiToolResult(true, summary, topAccounts, dataCard);
    }

    public record AccountBalanceSummary(
        string Code,
        string Name,
        string Classification,
        string Category,
        decimal Balance
    );
}
