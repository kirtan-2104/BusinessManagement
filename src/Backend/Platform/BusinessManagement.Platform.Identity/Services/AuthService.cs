using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Identity.Services;

public class AuthService : IAuthService
{
    private readonly IdentityDbContext _identityDbContext;
    private readonly TenancyDbContext _tenancyDbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(
        IdentityDbContext identityDbContext,
        TenancyDbContext tenancyDbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _identityDbContext = identityDbContext;
        _tenancyDbContext = tenancyDbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // Query users across tenants (bypassing tenant filter because request is not yet authenticated)
        var userQuery = _identityDbContext.Users
            .IgnoreQueryFilters()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(u => u.UserBranches)
            .Where(u => u.Email == normalizedEmail && !u.IsDeleted);

        var matchingUsers = await userQuery.ToListAsync(cancellationToken);

        if (matchingUsers.Count == 0)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.InvalidCredentials", "Invalid email or password."));
        }

        ApplicationUser? user = null;

        if (!string.IsNullOrWhiteSpace(request.TenantCode))
        {
            var normalizedTenantCode = request.TenantCode.Trim().ToUpperInvariant();
            var tenant = await _tenancyDbContext.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Code == normalizedTenantCode && !t.IsDeleted, cancellationToken);

            if (tenant == null)
            {
                return Result<LoginResponse>.Failure(new Error("Auth.TenantNotFound", "Organization not found."));
            }

            user = matchingUsers.FirstOrDefault(u => u.TenantId == tenant.Id);
        }
        else if (matchingUsers.Count == 1)
        {
            user = matchingUsers[0];
        }
        else
        {
            return Result<LoginResponse>.Failure(new Error(
                "Auth.TenantRequired",
                "Email belongs to multiple organizations. Please specify your organization code."));
        }

        if (user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Result<LoginResponse>.Failure(new Error("Auth.InvalidCredentials", "Invalid email or password."));
        }

        if (!user.IsActive)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.UserDeactivated", "This user account has been deactivated."));
        }

        // Verify Tenant
        var userTenant = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == user.TenantId && !t.IsDeleted, cancellationToken);

        if (userTenant == null || !userTenant.IsActive)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.TenantSuspended", "Organization is inactive or suspended."));
        }

        // Collect roles, permissions, and branch IDs
        var roleNames = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var branchIds = user.UserBranches.Select(ub => ub.BranchId).Distinct().ToList();

        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(
            user,
            userTenant.Code,
            userTenant.Name,
            (int)userTenant.BusinessType,
            userTenant.BaseCurrencyCode,
            roleNames,
            permissions,
            branchIds);

        var refreshToken = _tokenService.GenerateRefreshToken(user.TenantId, user.Id, ipAddress);

        _identityDbContext.RefreshTokens.Add(refreshToken);
        user.RecordLogin();
        await _identityDbContext.SaveChangesAsync(cancellationToken);

        var userProfile = new UserProfileDto(
            user.Id,
            user.TenantId,
            user.Email,
            user.FullName,
            user.PhoneNumber,
            roleNames,
            permissions,
            branchIds);

        return Result<LoginResponse>.Success(new LoginResponse(
            accessToken,
            refreshToken.Token,
            refreshToken.ExpiresAtUtc,
            userProfile));
    }

    public async Task<Result<LoginResponse>> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var principal = _tokenService.GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal == null)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.InvalidToken", "Invalid access token."));
        }

        var userIdClaim = principal.FindFirst("sub")?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Result<LoginResponse>.Failure(new Error("Auth.InvalidToken", "Invalid token claims."));
        }

        var existingRefreshToken = await _identityDbContext.RefreshTokens
            .IgnoreQueryFilters()
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && rt.UserId == userId, cancellationToken);

        if (existingRefreshToken == null || !existingRefreshToken.IsActive)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.InvalidRefreshToken", "Refresh token is invalid or expired."));
        }

        var user = await _identityDbContext.Users
            .IgnoreQueryFilters()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted && u.IsActive, cancellationToken);

        if (user == null)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.UserNotFound", "User account not found or inactive."));
        }

        var tenant = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == user.TenantId && !t.IsDeleted && t.IsActive, cancellationToken);

        if (tenant == null)
        {
            return Result<LoginResponse>.Failure(new Error("Auth.TenantInactive", "Organization is inactive."));
        }

        // Revoke old refresh token and generate new one (rotation)
        var newRefreshToken = _tokenService.GenerateRefreshToken(user.TenantId, user.Id, ipAddress);
        existingRefreshToken.Revoke(ipAddress, newRefreshToken.Token);
        _identityDbContext.RefreshTokens.Add(newRefreshToken);

        var roleNames = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var branchIds = user.UserBranches.Select(ub => ub.BranchId).Distinct().ToList();

        var newAccessToken = _tokenService.GenerateAccessToken(
            user,
            tenant.Code,
            tenant.Name,
            (int)tenant.BusinessType,
            tenant.BaseCurrencyCode,
            roleNames,
            permissions,
            branchIds);

        await _identityDbContext.SaveChangesAsync(cancellationToken);

        var userProfile = new UserProfileDto(
            user.Id,
            user.TenantId,
            user.Email,
            user.FullName,
            user.PhoneNumber,
            roleNames,
            permissions,
            branchIds);

        return Result<LoginResponse>.Success(new LoginResponse(
            newAccessToken,
            newRefreshToken.Token,
            newRefreshToken.ExpiresAtUtc,
            userProfile));
    }

    public async Task<Result<UserProfileDto>> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _identityDbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            return Result<UserProfileDto>.Failure(new Error("User.NotFound", "User not found."));
        }

        var roleNames = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var branchIds = user.UserBranches.Select(ub => ub.BranchId).Distinct().ToList();

        return Result<UserProfileDto>.Success(new UserProfileDto(
            user.Id,
            user.TenantId,
            user.Email,
            user.FullName,
            user.PhoneNumber,
            roleNames,
            permissions,
            branchIds));
    }

    public async Task<Result<bool>> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _identityDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user == null)
        {
            return Result<bool>.Failure(new Error("User.NotFound", "User not found."));
        }

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            return Result<bool>.Failure(new Error("Auth.InvalidCurrentPassword", "Current password is incorrect."));
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            return Result<bool>.Failure(new Error("Auth.WeakPassword", "New password must be at least 8 characters long."));
        }

        user.SetPasswordHash(_passwordHasher.HashPassword(request.NewPassword));
        await _identityDbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
