using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Identity.Services;

public class TenantOnboardingService : ITenantOnboardingService
{
    private readonly TenancyDbContext _tenancyDbContext;
    private readonly IdentityDbContext _identityDbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public TenantOnboardingService(
        TenancyDbContext tenancyDbContext,
        IdentityDbContext identityDbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _tenancyDbContext = tenancyDbContext;
        _identityDbContext = identityDbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<Result<RegisterTenantResponse>> RegisterTenantAsync(
        RegisterTenantRequest request,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var companyCode = request.CompanyCode.Trim().ToUpperInvariant();
        var companyName = request.CompanyName.Trim();
        var adminEmail = request.AdminEmail.Trim().ToLowerInvariant();

        // 1. Validate company code uniqueness
        var codeExists = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Code == companyCode && !t.IsDeleted, cancellationToken);

        if (codeExists)
        {
            return Result<RegisterTenantResponse>.Failure(new Error(
                "Tenant.CodeExists",
                $"Organization code '{companyCode}' is already taken. Please choose another."));
        }

        if (string.IsNullOrWhiteSpace(request.AdminPassword) || request.AdminPassword.Length < 8)
        {
            return Result<RegisterTenantResponse>.Failure(new Error(
                "Auth.WeakPassword",
                "Administrator password must be at least 8 characters long."));
        }

        var businessType = Enum.IsDefined(typeof(BusinessType), request.BusinessType)
            ? (BusinessType)request.BusinessType
            : BusinessType.Trading;

        var currency = string.IsNullOrWhiteSpace(request.BaseCurrencyCode)
            ? "INR"
            : request.BaseCurrencyCode.Trim().ToUpperInvariant();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var adminRoleId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        // 2. Create Tenant
        var tenant = new Tenant(
            tenantId,
            companyCode,
            companyName,
            businessType,
            currency);

        _tenancyDbContext.Tenants.Add(tenant);

        // 3. Create Default Branch
        var branch = new Branch(
            branchId,
            tenantId,
            "HQ-MAIN",
            $"{companyName} Head Office",
            request.GstNumber,
            request.StateCode);

        _tenancyDbContext.Branches.Add(branch);

        // 4. Create Default Warehouse
        var warehouse = new Warehouse(
            warehouseId,
            tenantId,
            branchId,
            "WH-MAIN",
            "Main Warehouse");

        _tenancyDbContext.Warehouses.Add(warehouse);

        await _tenancyDbContext.SaveChangesAsync(cancellationToken);

        // 5. Create TenantAdmin Role in IdentityDbContext
        var adminRole = new Role(
            adminRoleId,
            tenantId,
            "TenantAdmin",
            "Full organizational and financial administrator",
            isSystemRole: true);

        // Fetch all system permissions to grant to TenantAdmin
        var allPermissions = await _identityDbContext.Permissions.ToListAsync(cancellationToken);
        foreach (var perm in allPermissions)
        {
            adminRole.RolePermissions.Add(new RolePermission
            {
                TenantId = tenantId,
                RoleId = adminRoleId,
                PermissionId = perm.Id
            });
        }

        _identityDbContext.Roles.Add(adminRole);

        // 6. Create Admin User
        var adminUser = new ApplicationUser(
            adminUserId,
            tenantId,
            adminEmail,
            request.AdminFullName.Trim(),
            _passwordHasher.HashPassword(request.AdminPassword));

        adminUser.UserRoles.Add(new UserRole
        {
            TenantId = tenantId,
            UserId = adminUserId,
            RoleId = adminRoleId
        });

        adminUser.UserBranches.Add(new UserBranch
        {
            TenantId = tenantId,
            UserId = adminUserId,
            BranchId = branchId
        });

        _identityDbContext.Users.Add(adminUser);

        // 7. Issue initial tokens
        var permissionsList = allPermissions.Select(p => p.Code).ToList();
        var rolesList = new List<string> { "TenantAdmin" };
        var branchIdsList = new List<Guid> { branchId };

        var accessToken = _tokenService.GenerateAccessToken(
            adminUser,
            companyCode,
            companyName,
            (int)businessType,
            currency,
            rolesList,
            permissionsList,
            branchIdsList);

        var refreshToken = _tokenService.GenerateRefreshToken(tenantId, adminUserId, ipAddress);
        _identityDbContext.RefreshTokens.Add(refreshToken);

        await _identityDbContext.SaveChangesAsync(cancellationToken);

        return Result<RegisterTenantResponse>.Success(new RegisterTenantResponse(
            tenantId,
            companyCode,
            companyName,
            adminUserId,
            accessToken,
            refreshToken.Token));
    }
}
