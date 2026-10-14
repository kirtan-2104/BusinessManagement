using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/users")]
public class UsersController : ControllerBase
{
    private readonly IUserManagementService _userService;

    public UsersController(IUserManagementService userService)
    {
        _userService = userService;
    }

    /// <summary>
    /// List users in current organization (paged).
    /// </summary>
    [HttpGet]
    [HasPermission("USER_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.GetUsersAsync(pageNumber, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<UserDto>>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Get user details by ID within current organization.
    /// </summary>
    [HttpGet("{id:guid}")]
    [HasPermission("USER_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetUserByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(ApiResponse<UserDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<UserDto>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Create new user in current organization.
    /// </summary>
    [HttpPost]
    [HasPermission("USER_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await _userService.CreateUserAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<UserDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return CreatedAtAction(nameof(GetUserById), new { id = result.Value.Id }, ApiResponse<UserDto>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Update existing user profile, roles, and branch access.
    /// </summary>
    [HttpPut("{id:guid}")]
    [HasPermission("USER_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateUserAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<UserDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<UserDto>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Activate or deactivate user.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [HasPermission("USER_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetUserStatus(Guid id, [FromQuery] bool isActive, CancellationToken cancellationToken)
    {
        var result = await _userService.SetUserStatusAsync(id, isActive, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }
}
