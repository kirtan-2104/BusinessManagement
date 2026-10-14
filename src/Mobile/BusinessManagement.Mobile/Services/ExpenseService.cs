using System.Net.Http.Json;
using System.Text.Json;
using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public interface IExpenseService
{
    Task<List<BranchLookupItem>> GetBranchesAsync();
    Task<List<ExpenseCategoryLookupDto>> GetCategoriesAsync();
    Task<ApiResponse<ExpenseResultDto>> CreateExpenseAsync(CreateExpenseDto dto);
}

public class ExpenseService : IExpenseService
{
    private readonly HttpClient _httpClient;
    private readonly IAuthService _authService;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ExpenseService(HttpClient httpClient, IAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task<List<BranchLookupItem>> GetBranchesAsync()
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var res = await _httpClient.GetFromJsonAsync<ApiResponse<List<BranchLookupItem>>>($"{baseUrl}/api/v1/branches?activeOnly=true", JsonOptions);
            return res?.Data ?? new List<BranchLookupItem>();
        }
        catch
        {
            return new List<BranchLookupItem>();
        }
    }

    public async Task<List<ExpenseCategoryLookupDto>> GetCategoriesAsync()
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var res = await _httpClient.GetFromJsonAsync<ApiResponse<List<ExpenseCategoryLookupDto>>>($"{baseUrl}/api/v1/expenses/categories", JsonOptions);
            return res?.Data ?? new List<ExpenseCategoryLookupDto>();
        }
        catch
        {
            return new List<ExpenseCategoryLookupDto>();
        }
    }

    public async Task<ApiResponse<ExpenseResultDto>> CreateExpenseAsync(CreateExpenseDto dto)
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/api/v1/expenses", dto);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<ExpenseResultDto>>(JsonOptions);
            return result ?? new ApiResponse<ExpenseResultDto> { Success = false };
        }
        catch (Exception ex)
        {
            return new ApiResponse<ExpenseResultDto>
            {
                Success = false,
                Errors = new List<ApiError> { new() { Message = ex.Message } }
            };
        }
    }
}
