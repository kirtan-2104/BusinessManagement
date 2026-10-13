using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payment.Services;

public class ExpenseService : IExpenseService
{
    private readonly PaymentDbContext _db;
    private readonly TenancyDbContext _tenancyDb;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public ExpenseService(
        PaymentDbContext db,
        TenancyDbContext tenancyDb,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _tenancyDb = tenancyDb;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<ExpenseCategoryDto>> GetCategoriesAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        await EnsureDefaultCategoriesAsync(ct);

        var query = _db.ExpenseCategories.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (!includeInactive)
            query = query.Where(c => c.IsActive);

        var categories = await query.OrderBy(c => c.Name).ToListAsync(ct);

        return categories.Select(c => new ExpenseCategoryDto(
            Id: c.Id,
            Name: c.Name,
            Code: c.Code,
            Description: c.Description,
            IsActive: c.IsActive,
            CreatedAt: c.CreatedAt
        )).ToList();
    }

    public async Task<ExpenseCategoryDto> CreateCategoryAsync(CreateExpenseCategoryDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var codeUpper = dto.Code.Trim().ToUpperInvariant();
        var exists = await _db.ExpenseCategories.AnyAsync(c => c.TenantId == tenantId && c.Code == codeUpper, ct);
        if (exists)
            throw new InvalidOperationException($"Expense category with code {codeUpper} already exists.");

        var category = new ExpenseCategory(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            name: dto.Name,
            code: codeUpper,
            description: dto.Description
        );

        _db.ExpenseCategories.Add(category);
        await _db.SaveChangesAsync(ct);

        return new ExpenseCategoryDto(
            Id: category.Id,
            Name: category.Name,
            Code: category.Code,
            Description: category.Description,
            IsActive: category.IsActive,
            CreatedAt: category.CreatedAt
        );
    }

    public async Task<ExpenseCategoryDto> UpdateCategoryAsync(Guid id, UpdateExpenseCategoryDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var category = await _db.ExpenseCategories.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == id, ct)
            ?? throw new KeyNotFoundException($"Expense category {id} not found.");

        category.Update(dto.Name, dto.Description, dto.IsActive);
        await _db.SaveChangesAsync(ct);

        return new ExpenseCategoryDto(
            Id: category.Id,
            Name: category.Name,
            Code: category.Code,
            Description: category.Description,
            IsActive: category.IsActive,
            CreatedAt: category.CreatedAt
        );
    }

    public async Task<ExpenseEntryDto> CreateExpenseAsync(CreateExpenseDto dto, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var branchExists = await _tenancyDb.Branches.AnyAsync(b => b.Id == dto.BranchId, ct);
        if (!branchExists)
            throw new ArgumentException($"Branch with ID {dto.BranchId} does not exist.", nameof(dto.BranchId));

        var category = await _db.ExpenseCategories.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == dto.ExpenseCategoryId, ct);
        if (category == null)
            throw new ArgumentException($"Expense category with ID {dto.ExpenseCategoryId} does not exist.", nameof(dto.ExpenseCategoryId));
        if (!category.IsActive)
            throw new InvalidOperationException($"Expense category '{category.Name}' is inactive.");

        var expenseNumber = await GenerateExpenseNumberAsync(ct);

        var expense = new ExpenseEntry(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            branchId: dto.BranchId,
            expenseCategoryId: dto.ExpenseCategoryId,
            expenseNumber: expenseNumber,
            expenseDate: dto.ExpenseDate,
            amount: dto.Amount,
            taxAmount: dto.TaxAmount,
            paymentMethod: dto.PaymentMethod,
            currency: dto.Currency,
            paidTo: dto.PaidTo,
            referenceNumber: dto.ReferenceNumber,
            description: dto.Description,
            receiptAttachmentUrl: dto.ReceiptAttachmentUrl
        );

        _db.ExpenseEntries.Add(expense);
        await _db.SaveChangesAsync(ct);

        return await GetExpenseByIdAsync(expense.Id, ct);
    }

    public async Task<ExpenseEntryDto> GetExpenseByIdAsync(Guid id, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var expense = await _db.ExpenseEntries
            .Include(e => e.ExpenseCategory)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == id, ct)
            ?? throw new KeyNotFoundException($"Expense entry {id} not found.");

        var branch = await _tenancyDb.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == expense.BranchId, ct);

        return MapToDto(expense, branch?.Name);
    }

    public async Task<PagedResult<ExpenseEntryDto>> GetExpensesAsync(
        ExpenseFilterDto filter,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var query = _db.ExpenseEntries
            .Include(e => e.ExpenseCategory)
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId);

        if (filter.BranchId.HasValue && filter.BranchId.Value != Guid.Empty)
            query = query.Where(e => e.BranchId == filter.BranchId.Value);

        if (filter.ExpenseCategoryId.HasValue && filter.ExpenseCategoryId.Value != Guid.Empty)
            query = query.Where(e => e.ExpenseCategoryId == filter.ExpenseCategoryId.Value);

        if (filter.Status.HasValue)
            query = query.Where(e => e.Status == filter.Status.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(e => e.ExpenseDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(e => e.ExpenseDate <= filter.ToDate.Value);

        var total = await query.CountAsync(ct);
        var entries = await query
            .OrderByDescending(e => e.ExpenseDate)
            .ThenByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var branchIds = entries.Select(e => e.BranchId).Distinct().ToList();
        var branches = await _tenancyDb.Branches.AsNoTracking()
            .Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, ct);

        var dtos = entries.Select(e =>
        {
            branches.TryGetValue(e.BranchId, out var b);
            return MapToDto(e, b?.Name);
        }).ToList();

        return new PagedResult<ExpenseEntryDto>(dtos, total, page, pageSize);
    }

    public async Task<ExpenseEntryDto> ApproveExpenseAsync(Guid id, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var expense = await _db.ExpenseEntries.FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == id, ct)
            ?? throw new KeyNotFoundException($"Expense entry {id} not found.");

        var approvedBy = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        expense.Approve(approvedBy);
        await _db.SaveChangesAsync(ct);

        return await GetExpenseByIdAsync(expense.Id, ct);
    }

    public async Task<ExpenseEntryDto> CancelExpenseAsync(Guid id, string reason, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var expense = await _db.ExpenseEntries.FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == id, ct)
            ?? throw new KeyNotFoundException($"Expense entry {id} not found.");

        var cancelledBy = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        expense.Cancel(reason, cancelledBy);
        await _db.SaveChangesAsync(ct);

        return await GetExpenseByIdAsync(expense.Id, ct);
    }

    public async Task<ExpenseAnalyticsDto> GetExpenseAnalyticsAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException("Tenant context is required.");

        var entries = await _db.ExpenseEntries
            .Include(e => e.ExpenseCategory)
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.ExpenseDate >= fromDate && e.ExpenseDate <= toDate && e.Status != ExpenseStatus.Cancelled)
            .ToListAsync(ct);

        var totalExpense = entries.Sum(e => e.TotalAmount);
        var totalTax = entries.Sum(e => e.TaxAmount);
        var voucherCount = entries.Count;

        var grouped = entries.GroupBy(e => e.ExpenseCategoryId).ToList();
        var breakdown = new List<ExpenseCategoryBreakdownDto>();

        foreach (var group in grouped)
        {
            var first = group.First();
            var categoryTotal = group.Sum(e => e.TotalAmount);
            var percentage = totalExpense > 0m ? Math.Round((categoryTotal / totalExpense) * 100m, 2) : 0m;

            breakdown.Add(new ExpenseCategoryBreakdownDto(
                ExpenseCategoryId: group.Key,
                ExpenseCategoryName: first.ExpenseCategory?.Name ?? "Uncategorized",
                ExpenseCategoryCode: first.ExpenseCategory?.Code ?? "UNKNOWN",
                TotalAmount: Math.Round(categoryTotal, 2),
                VoucherCount: group.Count(),
                Percentage: percentage
            ));
        }

        return new ExpenseAnalyticsDto(
            TotalExpense: Math.Round(totalExpense, 2),
            TotalTax: Math.Round(totalTax, 2),
            VoucherCount: voucherCount,
            FromDate: fromDate,
            ToDate: toDate,
            Categories: breakdown.OrderByDescending(b => b.TotalAmount).ToList()
        );
    }

    private async Task EnsureDefaultCategoriesAsync(CancellationToken ct)
    {
        var tenantId = _tenantContext.TenantId;
        var any = await _db.ExpenseCategories.AnyAsync(c => c.TenantId == tenantId, ct);
        if (!any)
        {
            var defaults = new (string Name, string Code, string Description)[]
            {
                ("Rent", "EXP-RENT", "Premises and warehouse rental charges"),
                ("Freight & Transport", "EXP-FRT", "Logistics, carriage, and haulage charges"),
                ("Electricity & Utilities", "EXP-UTIL", "Power, water, and broadband expenses"),
                ("Office Supplies", "EXP-OFF", "Stationery and printing supplies"),
                ("Salaries & Wages", "EXP-SAL", "Staff remuneration and temporary labour"),
                ("Tea & Refreshments", "EXP-REF", "Pantry and refreshments expenses"),
                ("Repairs & Maintenance", "EXP-MAINT", "Equipment and facility upkeep"),
                ("Professional Fees", "EXP-PROF", "Legal, accounting, and advisory fees")
            };

            foreach (var item in defaults)
            {
                _db.ExpenseCategories.Add(new ExpenseCategory(
                    id: Guid.NewGuid(),
                    tenantId: tenantId,
                    name: item.Name,
                    code: item.Code,
                    description: item.Description
                ));
            }

            await _db.SaveChangesAsync(ct);
        }
    }

    private async Task<string> GenerateExpenseNumberAsync(CancellationToken ct)
    {
        var prefix = $"EXP-{DateTime.UtcNow:yyyyMM}-";
        var last = await _db.ExpenseEntries
            .IgnoreQueryFilters()
            .Where(e => e.TenantId == _tenantContext.TenantId && e.ExpenseNumber.StartsWith(prefix))
            .OrderByDescending(e => e.ExpenseNumber)
            .Select(e => e.ExpenseNumber)
            .FirstOrDefaultAsync(ct);

        int seq = 1;
        if (!string.IsNullOrEmpty(last) && last.Length >= prefix.Length + 4)
        {
            var seqStr = last.Substring(prefix.Length);
            if (int.TryParse(seqStr, out var parsed))
                seq = parsed + 1;
        }

        return $"{prefix}{seq:D4}";
    }

    private static ExpenseEntryDto MapToDto(ExpenseEntry e, string? branchName)
    {
        return new ExpenseEntryDto(
            Id: e.Id,
            BranchId: e.BranchId,
            BranchName: branchName,
            ExpenseCategoryId: e.ExpenseCategoryId,
            ExpenseCategoryName: e.ExpenseCategory?.Name ?? string.Empty,
            ExpenseCategoryCode: e.ExpenseCategory?.Code ?? string.Empty,
            ExpenseNumber: e.ExpenseNumber,
            ExpenseDate: e.ExpenseDate,
            Amount: e.Amount,
            TaxAmount: e.TaxAmount,
            TotalAmount: e.TotalAmount,
            Currency: e.Currency,
            PaymentMethod: e.PaymentMethod,
            PaymentMethodName: e.PaymentMethod.ToString(),
            PaidTo: e.PaidTo,
            ReferenceNumber: e.ReferenceNumber,
            Description: e.Description,
            ReceiptAttachmentUrl: e.ReceiptAttachmentUrl,
            Status: e.Status,
            StatusName: e.Status.ToString(),
            ApprovedBy: e.ApprovedBy,
            ApprovedAt: e.ApprovedAt,
            CancellationReason: e.CancellationReason,
            CancelledBy: e.CancelledBy,
            CancelledAt: e.CancelledAt,
            CreatedAt: e.CreatedAt,
            CreatedBy: e.CreatedBy
        );
    }
}
