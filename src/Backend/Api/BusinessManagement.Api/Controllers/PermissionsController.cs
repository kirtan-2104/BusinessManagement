using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/permissions")]
public class PermissionsController : ControllerBase
{
    private readonly IRoleManagementService _roleService;

    public PermissionsController(IRoleManagementService roleService)
    {
        _roleService = roleService;
    }

    /// <summary>
    /// List all system permissions available for role assignment.
    /// </summary>
    [HttpGet]
    [HasPermission("ROLE_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<List<PermissionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        var result = await _roleService.GetPermissionsAsync(cancellationToken);
        return Ok(ApiResponse<List<PermissionDto>>.SuccessResponse(result.Value));
    }
}
