namespace BusinessManagement.SharedKernel.Application;

/// <summary>
/// Scoped user context resolved from JWT claims on authenticated requests.
/// </summary>
public interface ICurrentUserContext
{
    Guid? UserId { get; }
    string? Email { get; }
    string? FullName { get; }
    IReadOnlyList<string> Roles { get; }
    IReadOnlyList<string> Permissions { get; }
    IReadOnlyList<Guid> BranchIds { get; }
    IReadOnlyList<Guid> WarehouseIds { get; }

    bool IsAuthenticated { get; }
    bool HasPermission(string permission);
    bool HasRole(string role);
    bool HasBranchAccess(Guid branchId);
    bool HasWarehouseAccess(Guid warehouseId);
}
