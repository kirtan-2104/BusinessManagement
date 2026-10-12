using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Identity.Entities;

/// <summary>
/// Join entity between Role and Permission.
/// Scoped to TenantId to allow tenants to customize role permissions safely.
/// </summary>
public class RolePermission : ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

/// <summary>
/// Join entity between ApplicationUser and Role.
/// </summary>
public class UserRole : ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

/// <summary>
/// Scopes a user's operational access to specific branches within a tenant.
/// </summary>
public class UserBranch : ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
