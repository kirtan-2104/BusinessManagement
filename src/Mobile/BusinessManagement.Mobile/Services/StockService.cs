using System.Net.Http.Json;
using System.Text.Json;
using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public interface IStockService
{
    Task<List<ProductLookupItem>> SearchProductsAsync(string? query = null);
    Task<List<StockItemDto>> GetStockItemsAsync(string? query = null);
}

public class StockService : IStockService
{
    private readonly HttpClient _httpClient;
    private readonly IAuthService _authService;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public StockService(HttpClient httpClient, IAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task<List<ProductLookupItem>> SearchProductsAsync(string? query = null)
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var url = $"{baseUrl}/api/v1/products?page=1&pageSize=50";
            if (!string.IsNullOrWhiteSpace(query))
            {
                url += $"&search={Uri.EscapeDataString(query)}";
            }

            var res = await _httpClient.GetFromJsonAsync<ApiResponse<List<ProductLookupItem>>>(url, JsonOptions);
            return res?.Data ?? new List<ProductLookupItem>();
        }
        catch
        {
            return new List<ProductLookupItem>();
        }
    }

    public async Task<List<StockItemDto>> GetStockItemsAsync(string? query = null)
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var url = $"{baseUrl}/api/v1/reports/stock";
            if (!string.IsNullOrWhiteSpace(query))
            {
                url += $"?search={Uri.EscapeDataString(query)}";
            }

            var res = await _httpClient.GetFromJsonAsync<ApiResponse<List<StockItemDto>>>(url, JsonOptions);
            return res?.Data ?? new List<StockItemDto>();
        }
        catch
        {
            return new List<StockItemDto>();
        }
    }
}
