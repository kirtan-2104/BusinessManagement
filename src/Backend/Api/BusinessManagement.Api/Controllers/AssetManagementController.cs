using BusinessManagement.Modules.AssetManagement.DTOs;
using BusinessManagement.Modules.AssetManagement.Entities;
using BusinessManagement.Modules.AssetManagement.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class AssetManagementController : ApiController
{
    private readonly IAssetRegistrationService _assetService;
    private readonly IDepreciationService _depreciationService;
    private readonly IMaintenanceService _maintenanceService;
    private readonly IInsuranceService _insuranceService;
    private readonly IDisposalService _disposalService;

    public AssetManagementController(
        IAssetRegistrationService assetService,
        IDepreciationService depreciationService,
        IMaintenanceService maintenanceService,
        IInsuranceService insuranceService,
        IDisposalService disposalService)
    {
        _assetService = assetService;
        _depreciationService = depreciationService;
        _maintenanceService = maintenanceService;
        _insuranceService = insuranceService;
        _disposalService = disposalService;
    }

    // ─── Assets ───────────────────────────────────────────────────────────────

    [HttpGet("assets")]
    public async Task<ActionResult<ApiResponse<IEnumerable<AssetDto>>>> ListAssets(
        [FromQuery] AssetStatus? status,
        [FromQuery] AssetCategory? category)
    {
        var result = await _assetService.ListAssetsAsync(status, category);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("assets/{id}")]
    public async Task<ActionResult<ApiResponse<AssetDto>>> GetAsset(Guid id)
    {
        var result = await _assetService.GetAssetAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("assets")]
    public async Task<ActionResult<ApiResponse<AssetDto>>> RegisterAsset([FromBody] RegisterAssetRequest request)
    {
        var result = await _assetService.RegisterAssetAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("assets/{id}/location")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateAssetLocation(
        Guid id, [FromBody] UpdateAssetLocationRequest request)
    {
        var result = await _assetService.UpdateAssetLocationAsync(id, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("assets/{id}/condition")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateAssetCondition(
        Guid id, [FromQuery] AssetCondition condition)
    {
        var result = await _assetService.UpdateAssetConditionAsync(id, condition);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Depreciation ─────────────────────────────────────────────────────────

    [HttpPost("depreciation/run")]
    public async Task<ActionResult<ApiResponse<IEnumerable<DepreciationLedgerDto>>>> RunDepreciation(
        [FromBody] RunDepreciationRequest request)
    {
        var result = await _depreciationService.RunDepreciationAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("assets/{assetId}/depreciation-ledger")]
    public async Task<ActionResult<ApiResponse<IEnumerable<DepreciationLedgerDto>>>> GetDepreciationLedger(Guid assetId)
    {
        var result = await _depreciationService.GetDepreciationLedgerAsync(assetId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Maintenance ──────────────────────────────────────────────────────────

    [HttpGet("assets/{assetId}/maintenance")]
    public async Task<ActionResult<ApiResponse<IEnumerable<MaintenanceDto>>>> GetMaintenanceSchedules(Guid assetId)
    {
        var result = await _maintenanceService.GetMaintenanceSchedulesAsync(assetId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("maintenance/overdue")]
    public async Task<ActionResult<ApiResponse<IEnumerable<MaintenanceDto>>>> GetOverdueMaintenance()
    {
        var result = await _maintenanceService.GetOverdueMaintenanceAsync();
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("maintenance")]
    public async Task<ActionResult<ApiResponse<Guid>>> ScheduleMaintenance([FromBody] ScheduleMaintenanceRequest request)
    {
        var result = await _maintenanceService.ScheduleMaintenanceAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("maintenance/{id}/complete")]
    public async Task<ActionResult<ApiResponse<bool>>> CompleteMaintenance(
        Guid id, [FromBody] CompleteMaintenanceRequest request)
    {
        var result = await _maintenanceService.CompleteMaintenanceAsync(id, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Insurance ────────────────────────────────────────────────────────────

    [HttpGet("assets/{assetId}/insurance")]
    public async Task<ActionResult<ApiResponse<IEnumerable<InsurancePolicyDto>>>> GetInsurancePolicies(Guid assetId)
    {
        var result = await _insuranceService.GetPoliciesAsync(assetId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("insurance/expiring")]
    public async Task<ActionResult<ApiResponse<IEnumerable<InsurancePolicyDto>>>> GetExpiringPolicies(
        [FromQuery] int withinDays = 30)
    {
        var result = await _insuranceService.GetExpiringPoliciesAsync(withinDays);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("insurance")]
    public async Task<ActionResult<ApiResponse<Guid>>> AddInsurancePolicy([FromBody] AddInsurancePolicyRequest request)
    {
        var result = await _insuranceService.AddPolicyAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Disposal ─────────────────────────────────────────────────────────────

    [HttpGet("disposals")]
    public async Task<ActionResult<ApiResponse<IEnumerable<DisposalDto>>>> ListDisposals(
        [FromQuery] DisposalStatus? status)
    {
        var result = await _disposalService.ListDisposalsAsync(status);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("disposals")]
    public async Task<ActionResult<ApiResponse<DisposalDto>>> InitiateDisposal([FromBody] InitiateDisposalRequest request)
    {
        var result = await _disposalService.InitiateDisposalAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("disposals/{id}/approve")]
    public async Task<ActionResult<ApiResponse<bool>>> ApproveDisposal(Guid id)
    {
        var result = await _disposalService.ApproveDisposalAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("disposals/{id}/complete")]
    public async Task<ActionResult<ApiResponse<bool>>> CompleteDisposal(Guid id)
    {
        var result = await _disposalService.CompleteDisposalAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
