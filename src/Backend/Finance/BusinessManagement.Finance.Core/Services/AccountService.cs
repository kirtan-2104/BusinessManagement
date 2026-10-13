using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Core.Services;

public class AccountService : IAccountService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AccountService(FinanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(
        AccountClassification? classification = null,
        bool activeOnly = false,
        CancellationToken ct = default)
    {
        await SeedStandardAccountsIfEmptyAsync(ct);

        var query = _db.Accounts
            .Include(a => a.ParentAccount)
            .AsNoTracking();

        if (classification.HasValue)
            query = query.Where(a => a.Classification == classification.Value);

        if (activeOnly)
            query = query.Where(a => a.IsActive);

        var accounts = await query
            .OrderBy(a => a.Code)
            .ToListAsync(ct);

        return accounts.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<AccountTreeNodeDto>> GetAccountTreeAsync(CancellationToken ct = default)
    {
        await SeedStandardAccountsIfEmptyAsync(ct);

        var allAccounts = await _db.Accounts
            .AsNoTracking()
            .OrderBy(a => a.Code)
            .ToListAsync(ct);

        var lookup = allAccounts.ToLookup(a => a.ParentAccountId);

        List<AccountTreeNodeDto> BuildSubTree(Guid? parentId)
        {
            return lookup[parentId]
                .Select(a => new AccountTreeNodeDto(
                    a.Id,
                    a.Code,
                    a.Name,
                    a.Description,
                    a.Classification,
                    a.Category,
                    a.Currency,
                    a.IsActive,
                    a.IsSystemAccount,
                    BuildSubTree(a.Id)))
                .ToList();
        }

        return BuildSubTree(null);
    }

    public async Task<AccountDto?> GetAccountByIdAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _db.Accounts
            .Include(a => a.ParentAccount)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        return account == null ? null : MapToDto(account);
    }

    public async Task<AccountDto?> GetAccountByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var account = await _db.Accounts
            .Include(a => a.ParentAccount)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Code == normalizedCode, ct);

        return account == null ? null : MapToDto(account);
    }

    public async Task<AccountDto> CreateAccountAsync(CreateAccountDto dto, CancellationToken ct = default)
    {
        var normalizedCode = dto.Code.Trim().ToUpperInvariant();
        var exists = await _db.Accounts.AnyAsync(a => a.Code == normalizedCode, ct);
        if (exists)
            throw new InvalidOperationException($"An account with code '{normalizedCode}' already exists.");

        if (dto.ParentAccountId.HasValue)
        {
            var parentExists = await _db.Accounts.AnyAsync(a => a.Id == dto.ParentAccountId.Value, ct);
            if (!parentExists)
                throw new InvalidOperationException("The specified parent account does not exist.");
        }

        var account = new Account(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            dto.Code,
            dto.Name,
            dto.Classification,
            dto.Category,
            dto.Description,
            dto.ParentAccountId,
            dto.Currency,
            isSystemAccount: false);

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync(ct);

        return (await GetAccountByIdAsync(account.Id, ct))!;
    }

    public async Task<AccountDto> UpdateAccountAsync(Guid id, UpdateAccountDto dto, CancellationToken ct = default)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (account == null)
            throw new KeyNotFoundException($"Account '{id}' was not found.");

        if (dto.ParentAccountId.HasValue && dto.ParentAccountId.Value != account.ParentAccountId)
        {
            var parentExists = await _db.Accounts.AnyAsync(a => a.Id == dto.ParentAccountId.Value, ct);
            if (!parentExists)
                throw new InvalidOperationException("The specified parent account does not exist.");
        }

        account.Update(dto.Name, dto.Description, dto.Category, dto.ParentAccountId);
        await _db.SaveChangesAsync(ct);

        return (await GetAccountByIdAsync(account.Id, ct))!;
    }

    public async Task<bool> DeactivateAccountAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (account == null) return false;

        account.Deactivate();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ActivateAccountAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (account == null) return false;

        account.Activate();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task SeedStandardAccountsIfEmptyAsync(CancellationToken ct = default)
    {
        var anyExist = await _db.Accounts.AnyAsync(ct);
        if (anyExist) return;

        var tenantId = _tenantContext.TenantId;

        var seeds = new List<Account>
        {
            // Assets (1000s)
            new(Guid.NewGuid(), tenantId, "1000", "Cash on Hand", AccountClassification.Asset, AccountCategory.BankAndCash, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "1050", "Petty Cash", AccountClassification.Asset, AccountCategory.BankAndCash, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "1100", "Bank Account", AccountClassification.Asset, AccountCategory.BankAndCash, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "1200", "Accounts Receivable", AccountClassification.Asset, AccountCategory.AccountsReceivable, isSystemAccount: true, isReconciliationAccount: true),
            new(Guid.NewGuid(), tenantId, "1300", "Merchandise Inventory", AccountClassification.Asset, AccountCategory.Inventory, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "1400", "Prepaid Expenses", AccountClassification.Asset, AccountCategory.CurrentAsset, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "1500", "Office Equipment & Fixtures", AccountClassification.Asset, AccountCategory.FixedAsset, isSystemAccount: false),

            // Liabilities (2000s)
            new(Guid.NewGuid(), tenantId, "2000", "Accounts Payable", AccountClassification.Liability, AccountCategory.AccountsPayable, isSystemAccount: true, isReconciliationAccount: true),
            new(Guid.NewGuid(), tenantId, "2100", "Tax / GST Payable", AccountClassification.Liability, AccountCategory.CurrentLiability, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "2200", "Accrued Expenses & Salaries", AccountClassification.Liability, AccountCategory.CurrentLiability, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "2500", "Long-Term Bank Loans", AccountClassification.Liability, AccountCategory.LongTermLiability, isSystemAccount: false),

            // Equity (3000s)
            new(Guid.NewGuid(), tenantId, "3000", "Owner's Equity / Capital", AccountClassification.Equity, AccountCategory.EquityCapital, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "3100", "Retained Earnings", AccountClassification.Equity, AccountCategory.RetainedEarnings, isSystemAccount: true),

            // Revenue (4000s)
            new(Guid.NewGuid(), tenantId, "4000", "Sales Revenue", AccountClassification.Revenue, AccountCategory.OperatingRevenue, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "4100", "Sales Discounts Allowed", AccountClassification.Revenue, AccountCategory.OperatingRevenue, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "4900", "Other Operating Income", AccountClassification.Revenue, AccountCategory.OtherIncome, isSystemAccount: false),

            // Cost of Goods Sold & Expenses (5000s & 6000s)
            new(Guid.NewGuid(), tenantId, "5000", "Cost of Goods Sold", AccountClassification.Expense, AccountCategory.CostOfGoodsSold, isSystemAccount: true),
            new(Guid.NewGuid(), tenantId, "5100", "Freight Inward", AccountClassification.Expense, AccountCategory.CostOfGoodsSold, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6000", "Rent Expense", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6100", "Utilities & Electricity", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6200", "Salaries & Wages", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6300", "Office Supplies & Software", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6400", "Maintenance & Repairs", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6500", "Professional & Legal Fees", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false),
            new(Guid.NewGuid(), tenantId, "6900", "Bank Charges & Interest", AccountClassification.Expense, AccountCategory.OperatingExpense, isSystemAccount: false)
        };

        _db.Accounts.AddRange(seeds);
        await _db.SaveChangesAsync(ct);
    }

    private static AccountDto MapToDto(Account a) => new(
        a.Id,
        a.Code,
        a.Name,
        a.Description,
        a.Classification,
        a.Category,
        a.ParentAccountId,
        a.ParentAccount?.Code,
        a.ParentAccount?.Name,
        a.Currency,
        a.IsActive,
        a.IsSystemAccount,
        a.IsReconciliationAccount,
        a.CreatedAt);
}
