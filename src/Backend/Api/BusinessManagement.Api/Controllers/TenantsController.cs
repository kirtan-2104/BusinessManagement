using BusinessManagement.Platform.Identity.DTOs;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/tenants")]
public class TenantsController : ControllerBase
{
    private readonly ITenantOnboardingService _onboardingService;

    public TenantsController(ITenantOnboardingService onboardingService)
    {
        _onboardingService = onboardingService;
    }

    /// <summary>
    /// Self-service tenant signup: registers an organization, creates branches, warehouses, and admin user.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RegisterTenantResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<RegisterTenantResponse>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterTenant([FromBody] RegisterTenantRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _onboardingService.RegisterTenantAsync(request, ipAddress, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(ApiResponse<RegisterTenantResponse>.FailureResponse(result.Error.Code, result.Error.Description));
        }

        return Created($"/api/v1/tenants/{result.Value.TenantId}", ApiResponse<RegisterTenantResponse>.SuccessResponse(result.Value));
    }
}
