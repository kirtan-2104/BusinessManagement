using System.Security.Claims;
using BusinessManagement.Platform.Identity.Entities;

namespace BusinessManagement.Platform.Identity.Services;

public interface ITokenService
{
    string GenerateAccessToken(
        ApplicationUser user,
        string tenantCode,
        string tenantName,
        int businessType,
        string currencyCode,
        IEnumerable<string> roles,
        IEnumerable<string> permissions,
        IEnumerable<Guid> branchIds);

    RefreshToken GenerateRefreshToken(Guid tenantId, Guid userId, string? ipAddress = null);

    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
}
