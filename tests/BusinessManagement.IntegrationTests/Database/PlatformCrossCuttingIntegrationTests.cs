using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.Platform.Documents.Services;
using BusinessManagement.Platform.Notifications.DTOs;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Notifications.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class PlatformCrossCuttingIntegrationTests
{
    private class TestConfiguration : IConfiguration
    {
        private readonly Dictionary<string, string?> _values;
        public TestConfiguration(Dictionary<string, string?> values) => _values = values;
        public string? this[string key]
        {
            get => _values.TryGetValue(key, out var val) ? val : null;
            set => _values[key] = value;
        }
        public IEnumerable<IConfigurationSection> GetChildren() => Enumerable.Empty<IConfigurationSection>();
        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);
        public IConfigurationSection GetSection(string key) => throw new NotImplementedException();
    }

    [Fact]
    public async Task AuditPlatform_TenantIsolation_EnforcesTenantBoundaries()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var t1Context = new TestTenantContext { TenantId = tenant1 };
        var t2Context = new TestTenantContext { TenantId = tenant2 };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        // Tenant 1 logs action
        using (var db1 = new AuditDbContext(options, t1Context, userContext))
        {
            var audit1 = new AuditService(db1, t1Context, userContext);
            await audit1.LogAsync("CREATE", "Product", "P1", null, new { Sku = "SKU1" });
        }

        // Tenant 2 logs action
        using (var db2 = new AuditDbContext(options, t2Context, userContext))
        {
            var audit2 = new AuditService(db2, t2Context, userContext);
            await audit2.LogAsync("CREATE", "Product", "P2", null, new { Sku = "SKU2" });
        }

        // Query as Tenant 1
        using (var db1Query = new AuditDbContext(options, t1Context, userContext))
        {
            var audit1 = new AuditService(db1Query, t1Context, userContext);
            var result = await audit1.GetLogsAsync(new AuditLogFilterDto { EntityName = "Product" });

            result.TotalCount.Should().Be(1);
            result.Items[0].EntityId.Should().Be("P1");
        }
    }

    [Fact]
    public async Task DocumentsPlatform_TenantIsolation_EnforcesTenantBoundaries()
    {
        var dbName = Guid.NewGuid().ToString();
        var tempDir = Path.Combine(Path.GetTempPath(), "BM_IntDocTests_" + Guid.NewGuid().ToString("N"));
        var config = new TestConfiguration(new Dictionary<string, string?>
        {
            ["FileStorage:LocalRootPath"] = tempDir
        });

        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var t1Context = new TestTenantContext { TenantId = tenant1 };
        var t2Context = new TestTenantContext { TenantId = tenant2 };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var storage = new LocalFileStorageService(config);

        try
        {
            // Upload for Tenant 1
            using (var db1 = new DocumentsDbContext(options, t1Context, userContext))
            {
                var docService1 = new DocumentAttachmentService(db1, storage, t1Context, userContext);
                using var ms = new MemoryStream("T1 Invoice PDF bytes"u8.ToArray());
                await docService1.UploadAttachmentAsync("SalesInvoice", "INV-100", "t1_inv.pdf", "application/pdf", ms);
            }

            // Upload for Tenant 2
            using (var db2 = new DocumentsDbContext(options, t2Context, userContext))
            {
                var docService2 = new DocumentAttachmentService(db2, storage, t2Context, userContext);
                using var ms = new MemoryStream("T2 Invoice PDF bytes"u8.ToArray());
                await docService2.UploadAttachmentAsync("SalesInvoice", "INV-100", "t2_inv.pdf", "application/pdf", ms);
            }

            // Query as Tenant 1
            using (var db1Query = new DocumentsDbContext(options, t1Context, userContext))
            {
                var docService1 = new DocumentAttachmentService(db1Query, storage, t1Context, userContext);
                var list = await docService1.GetAttachmentsForEntityAsync("SalesInvoice", "INV-100");

                list.Should().HaveCount(1);
                list[0].FileName.Should().Be("t1_inv.pdf");
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }

    [Fact]
    public async Task NotificationsPlatform_TenantAndUserTargeting_EnforcesIsolation()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var userAId = Guid.NewGuid();
        var userBId = Guid.NewGuid();

        var t1Context = new TestTenantContext { TenantId = tenant1 };
        var t2Context = new TestTenantContext { TenantId = tenant2 };

        var userAContext = new TestCurrentUserContext { UserId = userAId };
        var userBContext = new TestCurrentUserContext { UserId = userBId };

        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        // Tenant 1 sends notification to user A, and a broadcast
        using (var db1 = new NotificationsDbContext(options, t1Context, userAContext))
        {
            var notif1 = new NotificationService(db1, t1Context, userAContext);
            await notif1.SendNotificationAsync(new CreateNotificationRequestDto
            {
                UserId = userAId,
                Title = "Targeted to A",
                Message = "Hello A"
            });
            await notif1.SendNotificationAsync(new CreateNotificationRequestDto
            {
                UserId = null, // broadcast to all tenant 1 users
                Title = "Tenant 1 Broadcast",
                Message = "Notice to all"
            });
        }

        // Tenant 2 sends notification to user B
        using (var db2 = new NotificationsDbContext(options, t2Context, userBContext))
        {
            var notif2 = new NotificationService(db2, t2Context, userBContext);
            await notif2.SendNotificationAsync(new CreateNotificationRequestDto
            {
                UserId = userBId,
                Title = "Tenant 2 Note",
                Message = "T2 only"
            });
        }

        // Query as User A under Tenant 1
        using (var dbQuery = new NotificationsDbContext(options, t1Context, userAContext))
        {
            var notifService = new NotificationService(dbQuery, t1Context, userAContext);
            var notifs = await notifService.GetUserNotificationsAsync();

            notifs.Should().HaveCount(2);
            notifs.Select(n => n.Title).Should().Contain(["Targeted to A", "Tenant 1 Broadcast"]);
            notifs.Select(n => n.Title).Should().NotContain("Tenant 2 Note");
        }
    }
}
