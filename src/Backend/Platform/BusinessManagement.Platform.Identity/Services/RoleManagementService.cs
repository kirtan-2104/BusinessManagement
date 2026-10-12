using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Identity.Services;

public class RoleManagementService : IRoleManagementService
{
    private readonly IdentityDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public RoleManagementService(
        IdentityDbContext dbContext,
        ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<RoleDto>>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _dbContext.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var dtos = roles.Select(MapToDto).ToList();
        return Result<List<RoleDto>>.Success(dtos);
    }

    public async Task<Result<RoleDto>> GetRoleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (role == null)
        {
            return Result<RoleDto>.Failure(new Error("Role.NotFound", "Role not found."));
        }

        return Result<RoleDto>.Success(MapToDto(role));
    }

    public async Task<Result<RoleDto>> CreateRoleAsync(
        CreateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var roleName = request.Name.Trim();
        var exists = await _dbContext.Roles.AnyAsync(r => r.Name == roleName, cancellationToken);
        if (exists)
        {
            return Result<RoleDto>.Failure(new Error("Role.NameExists", "A role with this name already exists in your organization."));
        }

        var roleId = Guid.NewGuid();
        var role = new Role(roleId, _tenantContext.TenantId, roleName, request.Description);

        if (request.PermissionCodes.Count > 0)
        {
            var matchingPermissions = await _dbContext.Permissions
                .Where(p => request.PermissionCodes.Contains(p.Code))
                .ToListAsync(cancellationToken);

            foreach (var perm in matchingPermissions)
            {
                role.RolePermissions.Add(new RolePermission
                {
                    TenantId = _tenantContext.TenantId,
                    RoleId = roleId,
                    PermissionId = perm.Id
                });
            }
        }

        _dbContext.Roles.Add(role);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetRoleByIdAsync(roleId, cancellationToken);
    }

    public async Task<Result<RoleDto>> UpdateRoleAsync(
        Guid id,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (role == null)
        {
            return Result<RoleDto>.Failure(new Error("Role.NotFound", "Role not found."));
        }

        role.Update(request.Name, request.Description);

        // Update permissions
        _dbContext.RolePermissions.RemoveRange(role.RolePermissions);
        if (request.PermissionCodes.Count > 0)
        {
            var matchingPermissions = await _dbContext.Permissions
                .Where(p => request.PermissionCodes.Contains(p.Code))
                .ToListAsync(cancellationToken);

            foreach (var perm in matchingPermissions)
            {
                role.RolePermissions.Add(new RolePermission
                {
                    TenantId = _tenantContext.TenantId,
                    RoleId = role.Id,
                    PermissionId = perm.Id
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetRoleByIdAsync(id, cancellationToken);
    }

    public async Task<Result<List<PermissionDto>>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var permissions = await _dbContext.Permissions
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionDto(p.Id, p.Code, p.Module, p.Description))
            .ToListAsync(cancellationToken);

        return Result<List<PermissionDto>>.Success(permissions);
    }

    private static RoleDto MapToDto(Role role)
    {
        return new RoleDto(
            role.Id,
            role.TenantId,
            role.Name,
            role.Description,
            role.IsSystemRole,
            role.RolePermissions.Select(rp => rp.Permission.Code).ToList());
    }
}
