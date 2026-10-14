using BusinessManagement.Mobile.Models;

namespace BusinessManagement.Mobile.Services;

public interface IAuthService
{
    Task<ApiResponse<LoginResponse>> LoginAsync(string email, string password, string? tenantCode);
    Task LogoutAsync();
    Task<bool> IsAuthenticatedAsync();
    Task<string?> GetTokenAsync();
    Task<UserProfileDto?> GetUserProfileAsync();
    Task<string> GetBaseUrlAsync();
    Task SetBaseUrlAsync(string url);
    Task<Guid?> GetActiveBranchIdAsync();
    Task SetActiveBranchIdAsync(Guid branchId);
}
