namespace BusinessManagement.Platform.Identity.DTOs;

public record LoginRequest(string Email, string Password, string? TenantCode = null);

public record LoginResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserProfileDto User);

public record RefreshTokenRequest(
    string AccessToken,
    string RefreshToken);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public record UserProfileDto(
    Guid Id,
    Guid TenantId,
    string Email,
    string FullName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<Guid> BranchIds);

public record UserDto(
    Guid Id,
    Guid TenantId,
    string Email,
    string FullName,
    string? PhoneNumber,
    bool IsActive,
    DateTime? LastLoginAt,
    List<string> Roles,
    List<Guid> BranchIds);

public record CreateUserRequest(
    string Email,
    string FullName,
    string Password,
    string? PhoneNumber,
    List<Guid> RoleIds,
    List<Guid>? BranchIds = null);

public record UpdateUserRequest(
    string FullName,
    string? PhoneNumber,
    List<Guid> RoleIds,
    List<Guid>? BranchIds = null);

public record RoleDto(
    Guid Id,
    Guid TenantId,
    string Name,
    string? Description,
    bool IsSystemRole,
    List<string> Permissions);

public record CreateRoleRequest(
    string Name,
    string? Description,
    List<string> PermissionCodes);

public record UpdateRoleRequest(
    string Name,
    string? Description,
    List<string> PermissionCodes);

public record PermissionDto(
    Guid Id,
    string Code,
    string Module,
    string Description);

public record RegisterTenantRequest(
    string CompanyName,
    string CompanyCode,
    int BusinessType,
    string BaseCurrencyCode,
    string AdminEmail,
    string AdminFullName,
    string AdminPassword,
    string? GstNumber = null,
    string? StateCode = null);

public record RegisterTenantResponse(
    Guid TenantId,
    string CompanyCode,
    string CompanyName,
    Guid AdminUserId,
    string AccessToken,
    string RefreshToken);
