using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.IntegrationTests.Database;

public class TestTenantContext : ITenantContext
{
    public Guid TenantId { get; set; }
    public string TenantCode { get; set; } = "TEST";
    public string TenantName { get; set; } = "Test Tenant";
    public BusinessType BusinessType { get; set; } = BusinessType.Trading;
    public string CurrencyCode { get; set; } = "INR";
    public bool IsActive { get; set; } = true;

    public bool IsModuleActive(string moduleCode) => true;
}

public class TestCurrentUserContext : ICurrentUserContext
{
    public Guid? UserId { get; set; } = Guid.NewGuid();
    public string? Email { get; set; } = "tester@platform.com";
    public string? FullName { get; set; } = "Test User";
    public IReadOnlyList<string> Roles { get; set; } = new[] { "Admin" };
    public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
    public IReadOnlyList<Guid> BranchIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> WarehouseIds { get; set; } = Array.Empty<Guid>();
    public bool IsAuthenticated { get; set; } = true;

    public bool HasPermission(string permission) => true;
    public bool HasRole(string role) => true;
    public bool HasBranchAccess(Guid branchId) => true;
    public bool HasWarehouseAccess(Guid warehouseId) => true;
}
