using System.Text;
using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.Platform.Documents.Services;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class DocumentAttachmentServiceUnitTests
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
    public async Task Upload_And_Retrieve_Attachment_Succeeds()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), "BM_DocTests_" + Guid.NewGuid().ToString("N"));
        var testConfig = new TestConfiguration(new Dictionary<string, string?>
        {
            ["FileStorage:LocalRootPath"] = tempDir
        });

        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();

        var dbOptions = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new DocumentsDbContext(dbOptions, tenantContext, userContext);
        var storage = new LocalFileStorageService(testConfig);
        var service = new DocumentAttachmentService(dbContext, storage, tenantContext, userContext);

        try
        {
            var content = "Sample receipt voucher text content";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));

            // Act
            var uploaded = await service.UploadAttachmentAsync(
                entityName: "SalesInvoice",
                entityId: "INV-9999",
                fileName: "receipt.txt",
                contentType: "text/plain",
                stream: stream);

            // Assert
            uploaded.Should().NotBeNull();
            uploaded.FileName.Should().Be("receipt.txt");
            uploaded.EntityName.Should().Be("SalesInvoice");
            uploaded.EntityId.Should().Be("INV-9999");

            var attachments = await service.GetAttachmentsForEntityAsync("SalesInvoice", "INV-9999");
            attachments.Should().HaveCount(1);

            var download = await service.GetAttachmentFileAsync(uploaded.Id);
            download.Should().NotBeNull();
            using (var s = download!.Value.Stream)
            using (var reader = new StreamReader(s))
            {
                var retrievedText = await reader.ReadToEndAsync();
                retrievedText.Should().Be(content);
            }

            // Delete
            var deleted = await service.DeleteAttachmentAsync(uploaded.Id);
            deleted.Should().BeTrue();

            var attachmentsAfterDelete = await service.GetAttachmentsForEntityAsync("SalesInvoice", "INV-9999");
            attachmentsAfterDelete.Should().BeEmpty();
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }
}
