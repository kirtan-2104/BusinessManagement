using BusinessManagement.Platform.Notifications.DTOs;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Notifications.Services;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class NotificationServiceUnitTests
{
    private class DummyTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; } = Guid.NewGuid();
        public string TenantCode => "TENANT1";
        public string TenantName => "Tenant One";
        public BusinessType BusinessType => BusinessType.Trading;
        public string CurrencyCode => "INR";
        public bool IsActive => true;
        public bool IsModuleActive(string moduleCode) => true;
    }

    private class DummyCurrentUserContext : ICurrentUserContext
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public string? Email => "user@domain.com";
        public string? FullName => "Normal User";
        public IReadOnlyList<string> Roles => ["User"];
        public IReadOnlyList<string> Permissions => [];
        public IReadOnlyList<Guid> BranchIds => [];
        public IReadOnlyList<Guid> WarehouseIds => [];
        public bool IsAuthenticated => true;
        public bool HasPermission(string permission) => true;
        public bool HasRole(string role) => true;
        public bool HasBranchAccess(Guid branchId) => true;
        public bool HasWarehouseAccess(Guid warehouseId) => true;
    }

    [Fact]
    public async Task SendNotification_TargetedToUser_IncrementsUnreadCount()
    {
        // Arrange
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();

        var dbOptions = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new NotificationsDbContext(dbOptions, tenantContext, userContext);
        var service = new NotificationService(dbContext, tenantContext, userContext);

        // Act
        var created = await service.SendNotificationAsync(new CreateNotificationRequestDto
        {
            UserId = userContext.UserId,
            Title = "Low Stock Alert",
            Message = "SKU-100 is below reorder level.",
            Severity = NotificationSeverity.Warning,
            LinkUrl = "/inventory"
        });

        var unreadCount = await service.GetUnreadCountAsync();

        // Assert
        created.Should().NotBeNull();
        created.Title.Should().Be("Low Stock Alert");
        created.IsRead.Should().BeFalse();
        unreadCount.Should().Be(1);
    }

    [Fact]
    public async Task MarkAsRead_UpdatesNotificationStatus()
    {
        // Arrange
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();

        var dbOptions = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new NotificationsDbContext(dbOptions, tenantContext, userContext);
        var service = new NotificationService(dbContext, tenantContext, userContext);

        var notif = await service.SendNotificationAsync(new CreateNotificationRequestDto
        {
            UserId = userContext.UserId,
            Title = "Invoice Posted",
            Message = "INV-001 has been posted.",
            Severity = NotificationSeverity.Success
        });

        // Act
        var marked = await service.MarkAsReadAsync(notif.Id);
        var unreadCount = await service.GetUnreadCountAsync();

        // Assert
        marked.Should().BeTrue();
        unreadCount.Should().Be(0);
    }

    [Fact]
    public async Task MarkAllAsRead_MarksAllUserNotificationsAsRead()
    {
        // Arrange
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();

        var dbOptions = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new NotificationsDbContext(dbOptions, tenantContext, userContext);
        var service = new NotificationService(dbContext, tenantContext, userContext);

        await service.SendNotificationAsync(new CreateNotificationRequestDto
        {
            UserId = userContext.UserId,
            Title = "N1",
            Message = "Message 1"
        });
        await service.SendNotificationAsync(new CreateNotificationRequestDto
        {
            UserId = null, // broadcast
            Title = "N2",
            Message = "Message 2"
        });

        var countBefore = await service.GetUnreadCountAsync();
        countBefore.Should().Be(2);

        // Act
        await service.MarkAllAsReadAsync();
        var countAfter = await service.GetUnreadCountAsync();

        // Assert
        countAfter.Should().Be(0);
    }
}
