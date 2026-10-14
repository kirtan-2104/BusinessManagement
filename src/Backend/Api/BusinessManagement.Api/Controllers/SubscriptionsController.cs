using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/subscriptions")]
public class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IFeatureEntitlementService _entitlementService;

    public SubscriptionsController(
        ISubscriptionService subscriptionService,
        IFeatureEntitlementService entitlementService)
    {
        _subscriptionService = subscriptionService;
        _entitlementService = entitlementService;
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<List<SubscriptionPlanDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.GetPlansAsync(includeInactive: false, cancellationToken);
        return Ok(ApiResponse<List<SubscriptionPlanDto>>.SuccessResponse(result.Value!));
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(ApiResponse<TenantSubscriptionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentSubscription(CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.GetCurrentSubscriptionAsync(cancellationToken);
        return Ok(ApiResponse<TenantSubscriptionDto>.SuccessResponse(result.Value!));
    }

    [HttpPost("change")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<TenantSubscriptionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeSubscription([FromBody] ChangeSubscriptionRequest request, CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.ChangeSubscriptionAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<TenantSubscriptionDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<TenantSubscriptionDto>.SuccessResponse(result.Value!));
    }

    [HttpPost("cancel")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<TenantSubscriptionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelSubscription(CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.CancelSubscriptionAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<TenantSubscriptionDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<TenantSubscriptionDto>.SuccessResponse(result.Value!));
    }

    [HttpGet("entitlements")]
    [ProducesResponseType(typeof(ApiResponse<EntitlementStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEntitlements(CancellationToken cancellationToken)
    {
        var result = await _entitlementService.GetEntitlementsAsync(null, cancellationToken);
        return Ok(ApiResponse<EntitlementStatusDto>.SuccessResponse(result.Value!));
    }

    [HttpGet("invoices")]
    [ProducesResponseType(typeof(ApiResponse<List<SubscriptionInvoiceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInvoices(CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.GetInvoicesAsync(cancellationToken);
        return Ok(ApiResponse<List<SubscriptionInvoiceDto>>.SuccessResponse(result.Value!));
    }

    [HttpPost("invoices/{id:guid}/pay")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionInvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> PayInvoice(Guid id, CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.PayInvoiceAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<SubscriptionInvoiceDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<SubscriptionInvoiceDto>.SuccessResponse(result.Value!));
    }
}
