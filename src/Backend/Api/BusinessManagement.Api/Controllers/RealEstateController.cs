using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;
using BusinessManagement.Modules.RealEstate.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class RealEstateController : ApiController
{
    private readonly IPropertyService _propertyService;
    private readonly ILeaseService _leaseService;
    private readonly IMaintenanceAndUtilityService _maintenanceService;

    public RealEstateController(
        IPropertyService propertyService,
        ILeaseService leaseService,
        IMaintenanceAndUtilityService maintenanceService)
    {
        _propertyService = propertyService;
        _leaseService = leaseService;
        _maintenanceService = maintenanceService;
    }

    // --- Properties & Units ---
    [HttpGet("properties")]
    public async Task<ActionResult<ApiResponse<List<PropertyDto>>>> GetProperties(
        [FromQuery] PropertyType? type,
        CancellationToken ct)
    {
        var properties = await _propertyService.GetPropertiesAsync(type, ct);
        return OkResponse(properties);
    }

    [HttpGet("properties/{id}")]
    public async Task<ActionResult<ApiResponse<PropertyDto>>> GetProperty(Guid id, CancellationToken ct)
    {
        var property = await _propertyService.GetPropertyByIdAsync(id, ct);
        return OkResponse(property);
    }

    [HttpPost("properties")]
    public async Task<ActionResult<ApiResponse<PropertyDto>>> CreateProperty(
        [FromBody] CreatePropertyRequest request,
        CancellationToken ct)
    {
        var property = await _propertyService.CreatePropertyAsync(request, ct);
        return OkResponse(property);
    }

    [HttpPut("properties/{id}")]
    public async Task<ActionResult<ApiResponse<PropertyDto>>> UpdateProperty(
        Guid id,
        [FromBody] UpdatePropertyRequest request,
        CancellationToken ct)
    {
        var property = await _propertyService.UpdatePropertyAsync(id, request, ct);
        return OkResponse(property);
    }

    [HttpPost("properties/{id}/units")]
    public async Task<ActionResult<ApiResponse<PropertyUnitDto>>> AddUnit(
        Guid id,
        [FromBody] CreatePropertyUnitRequest request,
        CancellationToken ct)
    {
        var unit = await _propertyService.AddUnitAsync(id, request, ct);
        return OkResponse(unit);
    }

    [HttpPut("properties/{id}/units/{unitId}")]
    public async Task<ActionResult<ApiResponse<PropertyUnitDto>>> UpdateUnit(
        Guid id,
        Guid unitId,
        [FromBody] UpdatePropertyUnitRequest request,
        CancellationToken ct)
    {
        var unit = await _propertyService.UpdateUnitAsync(id, unitId, request, ct);
        return OkResponse(unit);
    }

    [HttpDelete("properties/{id}/units/{unitId}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteUnit(
        Guid id,
        Guid unitId,
        CancellationToken ct)
    {
        await _propertyService.DeleteUnitAsync(id, unitId, ct);
        return OkResponse(true);
    }

    // --- Leases & Rent Roll ---
    [HttpGet("leases")]
    public async Task<ActionResult<ApiResponse<List<LeaseAgreementDto>>>> GetLeases(
        [FromQuery] Guid? propertyId,
        [FromQuery] Guid? tenantPartyId,
        [FromQuery] LeaseStatus? status,
        CancellationToken ct)
    {
        var leases = await _leaseService.GetLeasesAsync(propertyId, tenantPartyId, status, ct);
        return OkResponse(leases);
    }

    [HttpGet("leases/{id}")]
    public async Task<ActionResult<ApiResponse<LeaseAgreementDto>>> GetLease(Guid id, CancellationToken ct)
    {
        var lease = await _leaseService.GetLeaseByIdAsync(id, ct);
        return OkResponse(lease);
    }

    [HttpPost("leases")]
    public async Task<ActionResult<ApiResponse<LeaseAgreementDto>>> CreateLease(
        [FromBody] CreateLeaseRequest request,
        CancellationToken ct)
    {
        var lease = await _leaseService.CreateLeaseAsync(request, ct);
        return OkResponse(lease);
    }

    [HttpPost("leases/{id}/terminate")]
    public async Task<ActionResult<ApiResponse<LeaseAgreementDto>>> TerminateLease(
        Guid id,
        [FromBody] TerminateLeaseRequest request,
        CancellationToken ct)
    {
        var lease = await _leaseService.TerminateLeaseAsync(id, request, ct);
        return OkResponse(lease);
    }

    [HttpPost("rent-roll/generate")]
    public async Task<ActionResult<ApiResponse<RentRollGenerationResultDto>>> GenerateRentRoll(
        [FromBody] GenerateRentRollRequest request,
        CancellationToken ct)
    {
        var result = await _leaseService.GenerateRentRollAsync(request, ct);
        return OkResponse(result);
    }

    // --- Maintenance Work Orders ---
    [HttpGet("maintenance")]
    public async Task<ActionResult<ApiResponse<List<MaintenanceRequestDto>>>> GetMaintenanceRequests(
        [FromQuery] Guid? propertyId,
        [FromQuery] MaintenanceStatus? status,
        CancellationToken ct)
    {
        var requests = await _maintenanceService.GetMaintenanceRequestsAsync(propertyId, status, ct);
        return OkResponse(requests);
    }

    [HttpGet("maintenance/{id}")]
    public async Task<ActionResult<ApiResponse<MaintenanceRequestDto>>> GetMaintenanceRequest(Guid id, CancellationToken ct)
    {
        var req = await _maintenanceService.GetMaintenanceRequestByIdAsync(id, ct);
        return OkResponse(req);
    }

    [HttpPost("maintenance")]
    public async Task<ActionResult<ApiResponse<MaintenanceRequestDto>>> CreateMaintenanceRequest(
        [FromBody] CreateMaintenanceRequest request,
        CancellationToken ct)
    {
        var req = await _maintenanceService.CreateMaintenanceRequestAsync(request, ct);
        return OkResponse(req);
    }

    [HttpPost("maintenance/{id}/status")]
    public async Task<ActionResult<ApiResponse<MaintenanceRequestDto>>> UpdateMaintenanceStatus(
        Guid id,
        [FromBody] UpdateMaintenanceStatusRequest request,
        CancellationToken ct)
    {
        var req = await _maintenanceService.UpdateMaintenanceStatusAsync(id, request, ct);
        return OkResponse(req);
    }

    // --- Utilities ---
    [HttpGet("utilities")]
    public async Task<ActionResult<ApiResponse<List<UtilityMeterReadingDto>>>> GetUtilityReadings(
        [FromQuery] Guid? propertyId,
        [FromQuery] Guid? unitId,
        CancellationToken ct)
    {
        var readings = await _maintenanceService.GetUtilityReadingsAsync(propertyId, unitId, ct);
        return OkResponse(readings);
    }

    [HttpPost("utilities")]
    public async Task<ActionResult<ApiResponse<UtilityMeterReadingDto>>> LogUtilityReading(
        [FromBody] LogUtilityReadingRequest request,
        CancellationToken ct)
    {
        var reading = await _maintenanceService.LogUtilityReadingAsync(request, ct);
        return OkResponse(reading);
    }
}
