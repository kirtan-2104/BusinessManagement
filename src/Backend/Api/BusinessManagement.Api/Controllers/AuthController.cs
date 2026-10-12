using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserContext _currentUserContext;

    public AuthController(IAuthService authService, ICurrentUserContext currentUserContext)
    {
        _authService = authService;
        _currentUserContext = currentUserContext;
    }

    /// <summary>
    /// Authenticate user and receive access token + refresh token.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.LoginAsync(request, ipAddress, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code.Contains("InvalidCredentials") || result.Error.Code.Contains("UserDeactivated"))
            {
                return Unauthorized(ApiResponse<LoginResponse>.FailureResponse(result.Error.Code, result.Error.Description));
            }

            return BadRequest(ApiResponse<LoginResponse>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<LoginResponse>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Rotate JWT access token using valid refresh token.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.RefreshTokenAsync(request, ipAddress, cancellationToken);

        if (result.IsFailure)
        {
            return Unauthorized(ApiResponse<LoginResponse>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<LoginResponse>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Get profile and permissions for currently authenticated user.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        if (_currentUserContext.UserId == null)
        {
            return Unauthorized(ApiResponse<UserProfileDto>.FailureResponse("Auth.Unauthorized", "User is not authenticated."));
        }

        var result = await _authService.GetCurrentUserAsync(_currentUserContext.UserId.Value, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(ApiResponse<UserProfileDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<UserProfileDto>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Change password for currently authenticated user.
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (_currentUserContext.UserId == null)
        {
            return Unauthorized(ApiResponse<bool>.FailureResponse("Auth.Unauthorized", "User is not authenticated."));
        }

        var result = await _authService.ChangePasswordAsync(_currentUserContext.UserId.Value, request, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }
}
