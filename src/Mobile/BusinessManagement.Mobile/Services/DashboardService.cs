using System.Net.Http.Json;
using System.Text.Json;
using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public interface IDashboardService
{
    Task<MobileDashboardDto?> GetDashboardSummaryAsync();
}

public class DashboardService : IDashboardService
{
    private readonly HttpClient _httpClient;
    private readonly IAuthService _authService;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public DashboardService(HttpClient httpClient, IAuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    public async Task<MobileDashboardDto?> GetDashboardSummaryAsync()
    {
        try
        {
            var baseUrl = await _authService.GetBaseUrlAsync();
            var res = await _httpClient.GetFromJsonAsync<ApiResponse<MobileDashboardDto>>($"{baseUrl}/api/v1/reports/owner-dashboard?period=30d", JsonOptions);
            return res?.Data;
        }
        catch
        {
            return null;
        }
    }
}
