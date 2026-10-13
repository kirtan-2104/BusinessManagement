using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Payment.Services;

public interface IExpenseService
{
    Task<IReadOnlyList<ExpenseCategoryDto>> GetCategoriesAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<ExpenseCategoryDto> CreateCategoryAsync(CreateExpenseCategoryDto dto, CancellationToken ct = default);
    Task<ExpenseCategoryDto> UpdateCategoryAsync(Guid id, UpdateExpenseCategoryDto dto, CancellationToken ct = default);
    Task<ExpenseEntryDto> CreateExpenseAsync(CreateExpenseDto dto, CancellationToken ct = default);
    Task<ExpenseEntryDto> GetExpenseByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<ExpenseEntryDto>> GetExpensesAsync(ExpenseFilterDto filter, int page, int pageSize, CancellationToken ct = default);
    Task<ExpenseEntryDto> ApproveExpenseAsync(Guid id, CancellationToken ct = default);
    Task<ExpenseEntryDto> CancelExpenseAsync(Guid id, string reason, CancellationToken ct = default);
    Task<ExpenseAnalyticsDto> GetExpenseAnalyticsAsync(DateTime fromDate, DateTime toDate, CancellationToken ct = default);
}
