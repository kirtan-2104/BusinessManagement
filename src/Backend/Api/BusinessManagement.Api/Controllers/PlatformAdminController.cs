using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/platform-admin")]
public class PlatformAdminController : ControllerBase
{
    private readonly ITenantLifecycleService _lifecycleService;
    private readonly ISubscriptionService _subscriptionService;

    public PlatformAdminController(
        ITenantLifecycleService lifecycleService,
        ISubscriptionService subscriptionService)
    {
        _lifecycleService = lifecycleService;
        _subscriptionService = subscriptionService;
    }

    [HttpGet("overview")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<PlatformOverviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        var result = await _lifecycleService.GetPlatformOverviewAsync(cancellationToken);
        return Ok(ApiResponse<PlatformOverviewDto>.SuccessResponse(result.Value!));
    }

    [HttpGet("tenants")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<List<PlatformTenantSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTenants(
        [FromQuery] string? search,
        [FromQuery] SubscriptionStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await _lifecycleService.GetAllTenantsSummaryAsync(search, status, cancellationToken);
        return Ok(ApiResponse<List<PlatformTenantSummaryDto>>.SuccessResponse(result.Value!));
    }

    [HttpPost("tenants/provision")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<PlatformTenantSummaryDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> ProvisionTenant([FromBody] ProvisionTenantRequest request, CancellationToken cancellationToken)
    {
        var result = await _lifecycleService.ProvisionTenantAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<PlatformTenantSummaryDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Created($"/api/v1/platform-admin/tenants", ApiResponse<PlatformTenantSummaryDto>.SuccessResponse(result.Value!));
    }

    [HttpPost("tenants/{id:guid}/suspend")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SuspendTenant(Guid id, CancellationToken cancellationToken)
    {
        var result = await _lifecycleService.SuspendTenantAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }

    [HttpPost("tenants/{id:guid}/reactivate")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReactivateTenant(Guid id, CancellationToken cancellationToken)
    {
        var result = await _lifecycleService.ReactivateTenantAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }

    [HttpPost("plans")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionPlanDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePlan([FromBody] CreateSubscriptionPlanRequest request, CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.CreatePlanAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<SubscriptionPlanDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Created($"/api/v1/subscriptions/plans", ApiResponse<SubscriptionPlanDto>.SuccessResponse(result.Value!));
    }

    [HttpPut("plans/{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionPlanDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.UpdatePlanAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<SubscriptionPlanDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<SubscriptionPlanDto>.SuccessResponse(result.Value!));
    }
}
