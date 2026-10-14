using System.Net.Http.Json;
using System.Text.Json;
using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public interface ISalesService
{
    Task<List<CustomerLookupItem>> GetCustomersAsync(string? search = null);
    Task<ApiResponse<SalesOrderResultDto>> CreateSalesOrderAsync(CreateSaleOrderDto dto);
}

public class SalesService : ISalesService
{
    private readonly HttpClient _httpClient;
    private readonly IAuthService _authService;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public SalesService(HttpClient httpClient, IAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task<List<CustomerLookupItem>> GetCustomersAsync(string? search = null)
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var url = $"{baseUrl}/api/v1/parties?partyType=1&isActive=true&page=1&pageSize=100";
            if (!string.IsNullOrWhiteSpace(search))
            {
                url += $"&search={Uri.EscapeDataString(search)}";
            }

            var res = await _httpClient.GetFromJsonAsync<ApiResponse<List<CustomerLookupItem>>>(url, JsonOptions);
            return res?.Data ?? new List<CustomerLookupItem>();
        }
        catch
        {
            return new List<CustomerLookupItem>();
        }
    }

    public async Task<ApiResponse<SalesOrderResultDto>> CreateSalesOrderAsync(CreateSaleOrderDto dto)
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/api/v1/sales-orders", dto);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<SalesOrderResultDto>>(JsonOptions);
            return result ?? new ApiResponse<SalesOrderResultDto> { Success = false };
        }
        catch (Exception ex)
        {
            return new ApiResponse<SalesOrderResultDto>
            {
                Success = false,
                Errors = new List<ApiError> { new() { Message = ex.Message } }
            };
        }
    }
}
