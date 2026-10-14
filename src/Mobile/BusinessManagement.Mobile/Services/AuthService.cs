using System.Net.Http.Json;
using System.Text.Json;
using BusinessManagement.Mobile.Helpers;
using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public class AuthService : IAuthService
{
    private readonly HttpClient _httpClient;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(string email, string password, string? tenantCode)
    {
        try
        {
            var req = new LoginRequest
            {
                Email = email.Trim(),
                Password = password,
                TenantCode = string.IsNullOrWhiteSpace(tenantCode) ? null : tenantCode.Trim()
            };

            var baseUrl = await GetBaseUrlAsync();
            var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/api/v1/auth/login", req);

            var result = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>(JsonOptions);
            if (result != null && result.Success && result.Data != null)
            {
                await SecureStorage.Default.SetAsync(Constants.AccessTokenKey, result.Data.AccessToken);
                await SecureStorage.Default.SetAsync(Constants.RefreshTokenKey, result.Data.RefreshToken);

                var userJson = JsonSerializer.Serialize(result.Data.User);
                await SecureStorage.Default.SetAsync(Constants.UserProfileKey, userJson);

                if (result.Data.User.BranchIds.Count > 0)
                {
                    await SetActiveBranchIdAsync(result.Data.User.BranchIds[0]);
                }

                return result;
            }

            return result ?? new ApiResponse<LoginResponse>
            {
                Success = false,
                Errors = new List<ApiError> { new() { Message = "Failed to parse authentication response." } }
            };
        }
        catch (Exception ex)
        {
            return new ApiResponse<LoginResponse>
            {
                Success = false,
                Errors = new List<ApiError> { new() { Message = $"Connection error: {ex.Message}" } }
            };
        }
    }

    public async Task LogoutAsync()
    {
        SecureStorage.Default.Remove(Constants.AccessTokenKey);
        SecureStorage.Default.Remove(Constants.RefreshTokenKey);
        SecureStorage.Default.Remove(Constants.UserProfileKey);
        await Task.CompletedTask;
    }

    public async Task<bool> IsAuthenticatedAsync()
    {
        var token = await GetTokenAsync();
        return !string.IsNullOrWhiteSpace(token);
    }

    public async Task<string?> GetTokenAsync()
    {
        try
        {
            return await SecureStorage.Default.GetAsync(Constants.AccessTokenKey);
        }
        catch
        {
            return null;
        }
    }

    public async Task<UserProfileDto?> GetUserProfileAsync()
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(Constants.UserProfileKey);
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonSerializer.Deserialize<UserProfileDto>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task<string> GetBaseUrlAsync()
    {
        try
        {
            var url = await SecureStorage.Default.GetAsync(Constants.ApiUrlKey);
            return string.IsNullOrWhiteSpace(url) ? Constants.DefaultBaseApiUrl : url;
        }
        catch
        {
            return Constants.DefaultBaseApiUrl;
        }
    }

    public async Task SetBaseUrlAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            SecureStorage.Default.Remove(Constants.ApiUrlKey);
        }
        else
        {
            await SecureStorage.Default.SetAsync(Constants.ApiUrlKey, url.TrimEnd('/'));
        }
    }

    public async Task<Guid?> GetActiveBranchIdAsync()
    {
        try
        {
            var str = await SecureStorage.Default.GetAsync(Constants.ActiveBranchIdKey);
            if (Guid.TryParse(str, out var branchId)) return branchId;

            var profile = await GetUserProfileAsync();
            return profile?.BranchIds.FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    public async Task SetActiveBranchIdAsync(Guid branchId)
    {
        await SecureStorage.Default.SetAsync(Constants.ActiveBranchIdKey, branchId.ToString());
    }
}
