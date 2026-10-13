using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Entities;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/expenses")]
public class ExpensesController : ApiController
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    #region Categories

    [HttpGet("categories")]
    [HasPermission("EXPENSE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ExpenseCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ExpenseCategoryDto>>>> GetCategories(
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var categories = await _expenseService.GetCategoriesAsync(includeInactive, ct);
        return OkResponse(categories);
    }

    [HttpPost("categories")]
    [HasPermission("EXPENSE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseCategoryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseCategoryDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<ExpenseCategoryDto>>> CreateCategory(
        [FromBody] CreateExpenseCategoryDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var category = await _expenseService.CreateCategoryAsync(dto, ct);
            return CreatedResponse($"/api/v1/expenses/categories/{category.Id}", category);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<ExpenseCategoryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<ExpenseCategoryDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPut("categories/{id:guid}")]
    [HasPermission("EXPENSE_EDIT")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseCategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseCategoryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseCategoryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ExpenseCategoryDto>>> UpdateCategory(
        Guid id,
        [FromBody] UpdateExpenseCategoryDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var category = await _expenseService.UpdateCategoryAsync(id, dto, ct);
            return OkResponse(category);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<ExpenseCategoryDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<ExpenseCategoryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    #endregion

    #region Expense Vouchers

    [HttpGet]
    [HasPermission("EXPENSE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ExpenseEntryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ExpenseEntryDto>>>> GetExpenses(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? categoryId,
        [FromQuery] ExpenseStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var filter = new ExpenseFilterDto(branchId, categoryId, status, fromDate, toDate);
        var result = await _expenseService.GetExpensesAsync(filter, page, pageSize, ct);
        return PagedResponse(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("EXPENSE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ExpenseEntryDto>>> GetExpense(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var expense = await _expenseService.GetExpenseByIdAsync(id, ct);
            return OkResponse(expense);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<ExpenseEntryDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("EXPENSE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<ExpenseEntryDto>>> CreateExpense(
        [FromBody] CreateExpenseDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var expense = await _expenseService.CreateExpenseAsync(dto, ct);
            return CreatedResponse($"/api/v1/expenses/{expense.Id}", expense);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<ExpenseEntryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<ExpenseEntryDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/approve")]
    [HasPermission("EXPENSE_APPROVE")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ExpenseEntryDto>>> ApproveExpense(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var expense = await _expenseService.ApproveExpenseAsync(id, ct);
            return OkResponse(expense);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<ExpenseEntryDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<ExpenseEntryDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("EXPENSE_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<ExpenseEntryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ExpenseEntryDto>>> CancelExpense(
        Guid id,
        [FromBody] CancelExpenseDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var expense = await _expenseService.CancelExpenseAsync(id, dto.Reason, ct);
            return OkResponse(expense);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<ExpenseEntryDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<ExpenseEntryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<ExpenseEntryDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("analytics/summary")]
    [HasPermission("EXPENSE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<ExpenseAnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ExpenseAnalyticsDto>>> GetAnalytics(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct = default)
    {
        var from = fromDate ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var to = toDate ?? DateTime.UtcNow;
        var analytics = await _expenseService.GetExpenseAnalyticsAsync(from, to, ct);
        return OkResponse(analytics);
    }

    #endregion
}
