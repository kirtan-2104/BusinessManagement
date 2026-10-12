using System.Security.Claims;
using BusinessManagement.Api.Authorization;
using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Security;

public class AuthAndRbacTests
{
    private readonly JwtOptions _jwtOptions = new()
    {
        SecretKey = "TestSuperSecretKeyForIntegrationTestsMustBeLongEnough12345!",
        Issuer = "TestIssuer",
        Audience = "TestAudience",
        AccessTokenExpirationMinutes = 15,
        RefreshTokenExpirationDays = 7
    };

    [Fact]
    public void PasswordHasher_WhenHashedAndVerified_ShouldVerifyCorrectlyAndRejectWrongPassword()
    {
        // Arrange
        var hasher = new Pbkdf2PasswordHasher();
        var rawPassword = "StrongEnterprisePassword#2026";

        // Act
        var hash = hasher.HashPassword(rawPassword);

        // Assert
        hash.Should().StartWith("PBKDF2$SHA256$");
        hasher.VerifyPassword(rawPassword, hash).Should().BeTrue();
        hasher.VerifyPassword("WrongPassword!", hash).Should().BeFalse();
        hasher.VerifyPassword("", hash).Should().BeFalse();
    }

    [Fact]
    public void JwtTokenService_WhenGenerated_ShouldEmbedTrustworthyTenantAndPermissionClaims()
    {
        // Arrange
        var tokenService = new JwtTokenService(_jwtOptions);
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var user = new ApplicationUser(userId, tenantId, "manager@polymer.com", "Ramesh Kumar", "HASH");
        var roles = new[] { "SalesManager" };
        var permissions = new[] { "SALESORDER_CREATE", "SALESORDER_VIEW", "QUOTATION_CREATE" };
        var branches = new[] { branchId };

        // Act
        var tokenString = tokenService.GenerateAccessToken(
            user, "POLYMER-01", "Polymer Corp", 1, "INR", roles, permissions, branches);

        // Assert
        tokenString.Should().NotBeNullOrWhiteSpace();

        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(tokenString);

        jwt.Claims.First(c => c.Type == "tenant_id").Value.Should().Be(tenantId.ToString());
        jwt.Claims.First(c => c.Type == "tenant_code").Value.Should().Be("POLYMER-01");
        jwt.Claims.First(c => c.Type == "sub").Value.Should().Be(userId.ToString());
        jwt.Claims.First(c => c.Type == "email").Value.Should().Be("manager@polymer.com");

        var permClaims = jwt.Claims.Where(c => c.Type == "permission").Select(c => c.Value).ToList();
        permClaims.Should().Contain("SALESORDER_CREATE");
        permClaims.Should().Contain("SALESORDER_VIEW");

        var branchClaims = jwt.Claims.Where(c => c.Type == "branch_id").Select(c => c.Value).ToList();
        branchClaims.Should().Contain(branchId.ToString());
    }

    [Fact]
    public async Task PermissionAuthorizationHandler_WhenUserHasPermission_ShouldSucceedRequirement()
    {
        // Arrange
        var handler = new PermissionAuthorizationHandler();
        var requirement = new PermissionRequirement("PRODUCT_VIEW");

        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("permission", "PRODUCT_VIEW")
        }, "Bearer");

        var principal = new ClaimsPrincipal(identity);
        var context = new AuthorizationHandlerContext(new[] { requirement }, principal, null);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task PermissionAuthorizationHandler_WhenUserLacksPermission_ShouldNotSucceedRequirement()
    {
        // Arrange
        var handler = new PermissionAuthorizationHandler();
        var requirement = new PermissionRequirement("FINANCE_LEDGER_POST");

        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("permission", "PRODUCT_VIEW") // User only has product view
        }, "Bearer");

        var principal = new ClaimsPrincipal(identity);
        var context = new AuthorizationHandlerContext(new[] { requirement }, principal, null);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task AuthService_Login_WithValidCredentials_ShouldReturnTokensAndRecordLogin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();
        var hasher = new Pbkdf2PasswordHasher();
        var tokenService = new JwtTokenService(_jwtOptions);

        var identityOptions = new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;

        // Seed Tenant and User
        using (var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext))
        {
            var tenant = new Tenant(tenantId, "TEST-TENANT", "Test Tenant Co", BusinessType.Trading, "INR");
            tenancyDb.Tenants.Add(tenant);
            await tenancyDb.SaveChangesAsync();
        }

        using (var identityDb = new IdentityDbContext(identityOptions, tenantContext, userContext))
        {
            var user = new ApplicationUser(userId, tenantId, "admin@testtenant.com", "Admin User", hasher.HashPassword("CorrectPassword123!"));
            identityDb.Users.Add(user);
            await identityDb.SaveChangesAsync();
        }

        // Act
        using (var identityDb = new IdentityDbContext(identityOptions, tenantContext, userContext))
        using (var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext))
        {
            var authService = new AuthService(identityDb, tenancyDb, hasher, tokenService);
            var result = await authService.LoginAsync(new LoginRequest("admin@testtenant.com", "CorrectPassword123!"));

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.AccessToken.Should().NotBeNullOrWhiteSpace();
            result.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
            result.Value.User.Email.Should().Be("admin@testtenant.com");
            result.Value.User.TenantId.Should().Be(tenantId);

            // Verify Refresh Token saved in database
            var savedToken = await identityDb.RefreshTokens.FirstOrDefaultAsync(rt => rt.UserId == userId);
            savedToken.Should().NotBeNull();
            savedToken!.IsActive.Should().BeTrue();
        }
    }

    [Fact]
    public async Task AuthService_Login_WithIncorrectPassword_ShouldFailWithInvalidCredentials()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();
        var hasher = new Pbkdf2PasswordHasher();
        var tokenService = new JwtTokenService(_jwtOptions);

        var identityOptions = new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;

        using (var identityDb = new IdentityDbContext(identityOptions, tenantContext, userContext))
        {
            var user = new ApplicationUser(Guid.NewGuid(), tenantId, "user@test.com", "User", hasher.HashPassword("SecretPassword123!"));
            identityDb.Users.Add(user);
            await identityDb.SaveChangesAsync();
        }

        // Act
        using (var identityDb = new IdentityDbContext(identityOptions, tenantContext, userContext))
        using (var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext))
        {
            var authService = new AuthService(identityDb, tenancyDb, hasher, tokenService);
            var result = await authService.LoginAsync(new LoginRequest("user@test.com", "WrongPassword!"));

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("Auth.InvalidCredentials");
        }
    }

    [Fact]
    public async Task TenantOnboarding_WhenRequested_ShouldCreateTenantBranchesAndAdminUserAtomically()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantContext = new TestTenantContext();
        var userContext = new TestCurrentUserContext();
        var hasher = new Pbkdf2PasswordHasher();
        var tokenService = new JwtTokenService(_jwtOptions);

        var identityOptions = new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(dbName).Options;
        var tenancyOptions = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbName).Options;

        using (var identityDb = new IdentityDbContext(identityOptions, tenantContext, userContext))
        {
            // Seed permissions catalog
            identityDb.Permissions.AddRange(
                new Permission(Guid.NewGuid(), "PRODUCT_VIEW", "View products", "MasterData"),
                new Permission(Guid.NewGuid(), "PRODUCT_MANAGE", "Manage products", "MasterData"),
                new Permission(Guid.NewGuid(), "SALESORDER_CREATE", "Create sales orders", "Sales")
            );
            await identityDb.SaveChangesAsync();
        }

        var registerRequest = new RegisterTenantRequest(
            CompanyName: "Apex Polymers Pvt Ltd",
            CompanyCode: "APEX-POLYMER",
            BusinessType: 1, // Trading
            BaseCurrencyCode: "INR",
            AdminEmail: "director@apexpolymers.com",
            AdminFullName: "Sunil Mehta",
            AdminPassword: "SuperAdminPassword2026!",
            GstNumber: "27AAACA9999M1Z1",
            StateCode: "27"
        );

        // Act
        using (var identityDb = new IdentityDbContext(identityOptions, tenantContext, userContext))
        using (var tenancyDb = new TenancyDbContext(tenancyOptions, tenantContext, userContext))
        {
            var onboardingService = new TenantOnboardingService(tenancyDb, identityDb, hasher, tokenService);
            var result = await onboardingService.RegisterTenantAsync(registerRequest);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.CompanyCode.Should().Be("APEX-POLYMER");
            result.Value.AccessToken.Should().NotBeNullOrWhiteSpace();

            // Verify database state
            var createdTenant = await tenancyDb.Tenants.FirstOrDefaultAsync(t => t.Code == "APEX-POLYMER");
            createdTenant.Should().NotBeNull();
            createdTenant!.Name.Should().Be("Apex Polymers Pvt Ltd");

            // Scope context to newly created tenant to query tenant-scoped branch, warehouse, and user
            tenantContext.TenantId = createdTenant.Id;

            var createdBranch = await tenancyDb.Branches.FirstOrDefaultAsync(b => b.TenantId == createdTenant.Id);
            createdBranch.Should().NotBeNull();
            createdBranch!.Code.Should().Be("HQ-MAIN");

            var createdWarehouse = await tenancyDb.Warehouses.FirstOrDefaultAsync(w => w.TenantId == createdTenant.Id);
            createdWarehouse.Should().NotBeNull();
            createdWarehouse!.Code.Should().Be("WH-MAIN");

            var createdUser = await identityDb.Users.FirstOrDefaultAsync(u => u.Email == "director@apexpolymers.com");
            createdUser.Should().NotBeNull();
            createdUser!.FullName.Should().Be("Sunil Mehta");
        }
    }
}
