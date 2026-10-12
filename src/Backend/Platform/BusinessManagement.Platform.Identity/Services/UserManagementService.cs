using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Entities;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Identity.Services;

public class UserManagementService : IUserManagementService
{
    private readonly IdentityDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IPasswordHasher _passwordHasher;

    public UserManagementService(
        IdentityDbContext dbContext,
        ITenantContext tenantContext,
        IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<PagedResult<UserDto>>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize < 1 ? 10 : (pageSize > 100 ? 100 : pageSize);

        var query = _dbContext.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.UserBranches);

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(u => u.FullName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var dtos = users.Select(MapToDto).ToList();
        return Result<PagedResult<UserDto>>.Success(new PagedResult<UserDto>(dtos, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (user == null)
        {
            return Result<UserDto>.Failure(new Error("User.NotFound", "User not found in current organization."));
        }

        return Result<UserDto>.Success(MapToDto(user));
    }

    public async Task<Result<UserDto>> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // Check if email already exists in this tenant
        var emailExists = await _dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (emailExists)
        {
            return Result<UserDto>.Failure(new Error("User.EmailExists", "A user with this email already exists in your organization."));
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return Result<UserDto>.Failure(new Error("User.WeakPassword", "Password must be at least 8 characters long."));
        }

        var userId = Guid.NewGuid();
        var user = new ApplicationUser(
            userId,
            _tenantContext.TenantId,
            normalizedEmail,
            request.FullName,
            _passwordHasher.HashPassword(request.Password));

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            user.UpdateProfile(request.FullName, request.PhoneNumber);
        }

        // Assign Roles
        if (request.RoleIds.Count > 0)
        {
            var validRoleIds = await _dbContext.Roles
                .Where(r => request.RoleIds.Contains(r.Id))
                .Select(r => r.Id)
                .ToListAsync(cancellationToken);

            foreach (var roleId in validRoleIds)
            {
                user.UserRoles.Add(new UserRole
                {
                    TenantId = _tenantContext.TenantId,
                    UserId = userId,
                    RoleId = roleId
                });
            }
        }

        // Assign Branches
        if (request.BranchIds != null)
        {
            foreach (var branchId in request.BranchIds.Distinct())
            {
                user.UserBranches.Add(new UserBranch
                {
                    TenantId = _tenantContext.TenantId,
                    UserId = userId,
                    BranchId = branchId
                });
            }
        }

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Reload to map with roles
        return await GetUserByIdAsync(userId, cancellationToken);
    }

    public async Task<Result<UserDto>> UpdateUserAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.UserRoles)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (user == null)
        {
            return Result<UserDto>.Failure(new Error("User.NotFound", "User not found in current organization."));
        }

        user.UpdateProfile(request.FullName, request.PhoneNumber);

        // Update Roles
        _dbContext.UserRoles.RemoveRange(user.UserRoles);
        if (request.RoleIds.Count > 0)
        {
            var validRoleIds = await _dbContext.Roles
                .Where(r => request.RoleIds.Contains(r.Id))
                .Select(r => r.Id)
                .ToListAsync(cancellationToken);

            foreach (var roleId in validRoleIds)
            {
                user.UserRoles.Add(new UserRole
                {
                    TenantId = _tenantContext.TenantId,
                    UserId = user.Id,
                    RoleId = roleId
                });
            }
        }

        // Update Branches
        _dbContext.UserBranches.RemoveRange(user.UserBranches);
        if (request.BranchIds != null)
        {
            foreach (var branchId in request.BranchIds.Distinct())
            {
                user.UserBranches.Add(new UserBranch
                {
                    TenantId = _tenantContext.TenantId,
                    UserId = user.Id,
                    BranchId = branchId
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetUserByIdAsync(id, cancellationToken);
    }

    public async Task<Result<bool>> SetUserStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user == null)
        {
            return Result<bool>.Failure(new Error("User.NotFound", "User not found in current organization."));
        }

        if (isActive)
            user.Activate();
        else
            user.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    private static UserDto MapToDto(ApplicationUser user)
    {
        return new UserDto(
            user.Id,
            user.TenantId,
            user.Email,
            user.FullName,
            user.PhoneNumber,
            user.IsActive,
            user.LastLoginAt,
            user.UserRoles.Select(ur => ur.Role.Name).ToList(),
            user.UserBranches.Select(ub => ub.BranchId).ToList());
    }
}
