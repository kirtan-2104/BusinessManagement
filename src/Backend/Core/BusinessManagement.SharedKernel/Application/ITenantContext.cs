namespace BusinessManagement.SharedKernel.Application;

/// <summary>
/// Scoped tenant context resolved on every incoming request from authenticated claims.
/// RULE: Never allow client to supply TenantId in URL or body — always extract from verified claims.
/// </summary>
public interface ITenantContext
{
    Guid TenantId { get; }
    string TenantCode { get; }
    string TenantName { get; }
    BusinessType BusinessType { get; }
    string CurrencyCode { get; }
    bool IsActive { get; }
    bool IsModuleActive(string moduleCode);
    string? CurrentUserId => null;
}
