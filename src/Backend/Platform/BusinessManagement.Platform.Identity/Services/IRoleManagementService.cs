using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Identity.Services;

public interface IRoleManagementService
{
    Task<Result<List<RoleDto>>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<Result<RoleDto>> GetRoleByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<RoleDto>> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);

    Task<Result<RoleDto>> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken cancellationToken = default);

    Task<Result<List<PermissionDto>>> GetPermissionsAsync(CancellationToken cancellationToken = default);
}
