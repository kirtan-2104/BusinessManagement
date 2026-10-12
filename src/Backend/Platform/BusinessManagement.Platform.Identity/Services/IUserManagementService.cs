using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Identity.Services;

public interface IUserManagementService
{
    Task<Result<PagedResult<UserDto>>> GetUsersAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    Task<Result<UserDto>> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<UserDto>> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);

    Task<Result<UserDto>> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> SetUserStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
}
