using System.Security.Claims;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Api.Infrastructure;

/// <summary>
/// Scoped tenant context resolved per HTTP request from authenticated user claims.
/// In Phase 3, this integrates with full multi-tenant database resolution.
/// </summary>
public class TenantContext : ITenantContext
{
    public Guid TenantId { get; private set; }
    public string TenantCode { get; private set; } = string.Empty;
    public string TenantName { get; private set; } = string.Empty;
    public BusinessType BusinessType { get; private set; } = BusinessType.Trading;
    public string CurrencyCode { get; private set; } = "INR";
    public bool IsActive { get; private set; } = true;
    public string? CurrentUserId { get; private set; }

    private readonly HashSet<string> _activeModules = new(StringComparer.OrdinalIgnoreCase);

    public TenantContext(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            CurrentUserId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? user.FindFirst("sub")?.Value
                         ?? user.FindFirst(ClaimTypes.Name)?.Value;

            var tenantIdClaim = user.FindFirst("tenant_id")?.Value
                                ?? user.FindFirst("TenantId")?.Value;

            if (Guid.TryParse(tenantIdClaim, out var tenantGuid))
            {
                TenantId = tenantGuid;
            }

            TenantCode = user.FindFirst("tenant_code")?.Value ?? "DEFAULT";
            TenantName = user.FindFirst("tenant_name")?.Value ?? "Default Organization";

            var businessTypeStr = user.FindFirst("business_type")?.Value;
            if (Enum.TryParse<BusinessType>(businessTypeStr, true, out var bt))
            {
                BusinessType = bt;
            }

            CurrencyCode = user.FindFirst("currency_code")?.Value ?? "INR";
        }
    }

    public void SetContext(Guid tenantId, string code, string name, BusinessType businessType, string currency, IEnumerable<string>? modules = null)
    {
        TenantId = tenantId;
        TenantCode = code;
        TenantName = name;
        BusinessType = businessType;
        CurrencyCode = currency;
        IsActive = true;

        _activeModules.Clear();
        if (modules != null)
        {
            foreach (var m in modules)
            {
                _activeModules.Add(m);
            }
        }
    }

    public bool IsModuleActive(string moduleCode)
    {
        if (_activeModules.Count == 0) return true; // Default all active if none specified
        return _activeModules.Contains(moduleCode);
    }
}
