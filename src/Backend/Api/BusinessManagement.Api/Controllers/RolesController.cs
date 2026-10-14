using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/roles")]
public class RolesController : ControllerBase
{
    private readonly IRoleManagementService _roleService;

    public RolesController(IRoleManagementService roleService)
    {
        _roleService = roleService;
    }

    /// <summary>
    /// List roles in current organization.
    /// </summary>
    [HttpGet]
    [HasPermission("ROLE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<List<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var result = await _roleService.GetRolesAsync(cancellationToken);
        return Ok(ApiResponse<List<RoleDto>>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Get role details by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [HasPermission("ROLE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoleById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _roleService.GetRoleByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(ApiResponse<RoleDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<RoleDto>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Create custom role with permissions.
    /// </summary>
    [HttpPost]
    [HasPermission("ROLE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await _roleService.CreateRoleAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<RoleDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return CreatedAtAction(nameof(GetRoleById), new { id = result.Value.Id }, ApiResponse<RoleDto>.SuccessResponse(result.Value));
    }

    /// <summary>
    /// Update existing role name, description, and permissions.
    /// </summary>
    [HttpPut("{id:guid}")]
    [HasPermission("ROLE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await _roleService.UpdateRoleAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<RoleDto>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Ok(ApiResponse<RoleDto>.SuccessResponse(result.Value));
    }
}
