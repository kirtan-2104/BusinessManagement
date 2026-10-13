using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/tax/configuration")]
public class TaxConfigurationController : ApiController
{
    private readonly ITenantTaxConfigurationService _configService;

    public TaxConfigurationController(ITenantTaxConfigurationService configService)
    {
        _configService = configService;
    }

    [HttpGet]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<TenantTaxConfigurationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TenantTaxConfigurationDto>>> GetConfiguration(CancellationToken ct = default)
    {
        var config = await _configService.GetConfigurationAsync(ct);
        return OkResponse(config);
    }

    [HttpPut]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<TenantTaxConfigurationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<TenantTaxConfigurationDto>>> UpdateConfiguration(
        [FromBody] UpdateTaxConfigurationRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.TaxRegistrationNumber))
            return FailResponse<TenantTaxConfigurationDto>("INVALID_REGISTRATION_NUMBER", "Tax registration number (GSTIN / VAT ID) is required.");

        if (string.IsNullOrWhiteSpace(request.LegalName))
            return FailResponse<TenantTaxConfigurationDto>("INVALID_LEGAL_NAME", "Legal name is required.");

        var updated = await _configService.UpdateConfigurationAsync(request, ct);
        return OkResponse(updated);
    }

    [HttpGet("validate-gstin")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> ValidateGstin(
        [FromQuery] string gstin,
        CancellationToken ct = default)
    {
        var isValid = await _configService.ValidateGstinAsync(gstin, ct);
        return OkResponse(isValid);
    }
}
