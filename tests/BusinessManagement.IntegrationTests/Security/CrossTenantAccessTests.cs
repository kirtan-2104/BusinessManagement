using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Identity.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Security;

/// <summary>
/// Security invariant tests:
/// "Never accept a tenant ID from the client as authoritative.
/// Add unit/integration tests specifically attempting cross-tenant access. Verify failure paths."
/// </summary>
public class CrossTenantAccessTests
{
    [Fact]
    public async Task GetUsers_WhenInvokedByTenantA_ShouldNeverReturnTenantBUsers()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        var tenantContext = new TestTenantContext { TenantId = tenantAId };
        var userContext = new TestCurrentUserContext();
        var passwordHasher = new Pbkdf2PasswordHasher();

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var userAId = Guid.NewGuid();
        var userBId = Guid.NewGuid();

        // Seed Tenant A and Tenant B users
        using (var seedContext = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userA = new ApplicationUser(userAId, tenantAId, "alice@tenanta.com", "Alice Smith", passwordHasher.HashPassword("Password123!"));
            var userB = new ApplicationUser(userBId, tenantBId, "bob@tenantb.com", "Bob Jones", passwordHasher.HashPassword("Password123!"));

            seedContext.Users.AddRange(userA, userB);
            await seedContext.SaveChangesAsync();
        }

        // Act: Context explicitly set to Tenant A
        tenantContext.TenantId = tenantAId;
        using (var contextA = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userService = new UserManagementService(contextA, tenantContext, passwordHasher);
            var result = await userService.GetUsersAsync(1, 10);

            // Assert: Only Tenant A user is returned
            result.IsSuccess.Should().BeTrue();
            result.Value.Items.Should().HaveCount(1);
            result.Value.Items[0].Id.Should().Be(userAId);
            result.Value.Items[0].Email.Should().Be("alice@tenanta.com");
            result.Value.Items.Any(u => u.TenantId == tenantBId).Should().BeFalse();
        }

        // Act: Context explicitly set to Tenant B
        tenantContext.TenantId = tenantBId;
        using (var contextB = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userService = new UserManagementService(contextB, tenantContext, passwordHasher);
            var result = await userService.GetUsersAsync(1, 10);

            // Assert: Only Tenant B user is returned
            result.IsSuccess.Should().BeTrue();
            result.Value.Items.Should().HaveCount(1);
            result.Value.Items[0].Id.Should().Be(userBId);
            result.Value.Items[0].Email.Should().Be("bob@tenantb.com");
            result.Value.Items.Any(u => u.TenantId == tenantAId).Should().BeFalse();
        }
    }

    [Fact]
    public async Task GetUserById_WhenTenantAAttemptsToAccessTenantBUser_ShouldFailSafelyWithNotFound()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        var tenantContext = new TestTenantContext { TenantId = tenantAId };
        var userContext = new TestCurrentUserContext();
        var passwordHasher = new Pbkdf2PasswordHasher();

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var userBId = Guid.NewGuid();

        // Seed Tenant B user
        using (var seedContext = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userB = new ApplicationUser(userBId, tenantBId, "target@tenantb.com", "Target User", passwordHasher.HashPassword("SecretPassword123!"));
            seedContext.Users.Add(userB);
            await seedContext.SaveChangesAsync();
        }

        // Act: Tenant A tries to read Tenant B's user by explicit ID (direct ID spoofing attempt)
        tenantContext.TenantId = tenantAId;
        using (var contextA = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userService = new UserManagementService(contextA, tenantContext, passwordHasher);
            var result = await userService.GetUserByIdAsync(userBId);

            // Assert: Must fail safely — cannot see user across tenant boundary
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("User.NotFound");
        }
    }

    [Fact]
    public async Task UpdateUser_WhenTenantAAttemptsToModifyTenantBUser_ShouldRejectModification()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        var tenantContext = new TestTenantContext { TenantId = tenantAId };
        var userContext = new TestCurrentUserContext();
        var passwordHasher = new Pbkdf2PasswordHasher();

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var userBId = Guid.NewGuid();

        using (var seedContext = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userB = new ApplicationUser(userBId, tenantBId, "victim@tenantb.com", "Victim User", passwordHasher.HashPassword("SecretPassword123!"));
            seedContext.Users.Add(userB);
            await seedContext.SaveChangesAsync();
        }

        // Act: Tenant A attempts to update Tenant B user's profile
        tenantContext.TenantId = tenantAId;
        using (var contextA = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userService = new UserManagementService(contextA, tenantContext, passwordHasher);
            var updateRequest = new UpdateUserRequest("Hacked Name", "+1 555 000 0000", new List<Guid>());
            var result = await userService.UpdateUserAsync(userBId, updateRequest);

            // Assert: Rejection
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("User.NotFound");
        }

        // Verify Victim User in Tenant B remains unaltered
        tenantContext.TenantId = tenantBId;
        using (var contextB = new IdentityDbContext(options, tenantContext, userContext))
        {
            var userB = await contextB.Users.FindAsync(userBId);
            userB.Should().NotBeNull();
            userB!.FullName.Should().Be("Victim User");
        }
    }
}
