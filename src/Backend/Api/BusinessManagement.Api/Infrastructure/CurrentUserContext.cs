using System.Security.Claims;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Api.Infrastructure;

/// <summary>
/// Scoped user context resolved per HTTP request from authenticated user claims.
/// </summary>
public class CurrentUserContext : ICurrentUserContext
{
    public Guid? UserId { get; }
    public string? Email { get; }
    public string? FullName { get; }
    public IReadOnlyList<string> Roles { get; }
    public IReadOnlyList<string> Permissions { get; }
    public IReadOnlyList<Guid> BranchIds { get; }
    public IReadOnlyList<Guid> WarehouseIds { get; }
    public bool IsAuthenticated { get; }

    public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            IsAuthenticated = true;

            var sub = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? user.FindFirst("sub")?.Value;

            if (Guid.TryParse(sub, out var uid))
            {
                UserId = uid;
            }

            Email = user.FindFirst(ClaimTypes.Email)?.Value
                    ?? user.FindFirst("email")?.Value;

            FullName = user.FindFirst(ClaimTypes.Name)?.Value
                       ?? user.FindFirst("name")?.Value;

            Roles = user.FindAll(ClaimTypes.Role)
                .Concat(user.FindAll("role"))
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            Permissions = user.FindAll("permission")
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            BranchIds = user.FindAll("branch_id")
                .Select(c => Guid.TryParse(c.Value, out var bid) ? bid : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .Distinct()
                .ToList();

            WarehouseIds = user.FindAll("warehouse_id")
                .Select(c => Guid.TryParse(c.Value, out var wid) ? wid : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .Distinct()
                .ToList();
        }
        else
        {
            IsAuthenticated = false;
            Roles = Array.Empty<string>();
            Permissions = Array.Empty<string>();
            BranchIds = Array.Empty<Guid>();
            WarehouseIds = Array.Empty<Guid>();
        }
    }

    public bool HasPermission(string permission) =>
        Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);

    public bool HasRole(string role) =>
        Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public bool HasBranchAccess(Guid branchId) =>
        BranchIds.Count == 0 || BranchIds.Contains(branchId);

    public bool HasWarehouseAccess(Guid warehouseId) =>
        WarehouseIds.Count == 0 || WarehouseIds.Contains(warehouseId);
}
