using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/tax/rates")]
public class TaxRatesController : ApiController
{
    private readonly ITaxRateService _taxRateService;

    public TaxRatesController(ITaxRateService taxRateService)
    {
        _taxRateService = taxRateService;
    }

    [HttpGet]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TaxRateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TaxRateDto>>>> GetRates(
        [FromQuery] TaxRegime? regime,
        [FromQuery] bool activeOnly = false,
        CancellationToken ct = default)
    {
        var rates = await _taxRateService.GetRatesAsync(regime, activeOnly, ct);
        return OkResponse(rates);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<TaxRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TaxRateDto>>> GetRateById(
        [FromRoute] Guid id,
        CancellationToken ct = default)
    {
        var rate = await _taxRateService.GetRateByIdAsync(id, ct);
        if (rate == null)
            return FailResponse<TaxRateDto>("TAX_RATE_NOT_FOUND", $"Tax rate with ID '{id}' was not found.", 404);

        return OkResponse(rate);
    }

    [HttpGet("effective")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<TaxRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TaxRateDto>>> GetEffectiveRate(
        [FromQuery] string code,
        [FromQuery] DateTime? date,
        CancellationToken ct = default)
    {
        var txDate = date ?? DateTime.UtcNow;
        var rate = await _taxRateService.GetEffectiveRateAsync(code, txDate, ct);
        if (rate == null)
            return FailResponse<TaxRateDto>("NO_EFFECTIVE_RATE", $"No effective tax rate found for code '{code}' as of '{txDate:yyyy-MM-dd}'.", 404);

        return OkResponse(rate);
    }

    [HttpPost]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<TaxRateDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<TaxRateDto>>> CreateRate(
        [FromBody] CreateTaxRateRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return FailResponse<TaxRateDto>("INVALID_CODE", "Tax rate code is required.");

        if (string.IsNullOrWhiteSpace(request.Name))
            return FailResponse<TaxRateDto>("INVALID_NAME", "Tax rate name is required.");

        try
        {
            var created = await _taxRateService.CreateRateAsync(request, ct);
            return CreatedResponse($"/api/v1/tax/rates/{created.Id}", created);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<TaxRateDto>("DUPLICATE_CODE", ex.Message);
        }
    }

    [HttpPut("{id:guid}")]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<TaxRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TaxRateDto>>> UpdateRate(
        [FromRoute] Guid id,
        [FromBody] UpdateTaxRateRequest request,
        CancellationToken ct = default)
    {
        try
        {
            var updated = await _taxRateService.UpdateRateAsync(id, request, ct);
            return OkResponse(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<TaxRateDto>("NOT_FOUND", ex.Message, 404);
        }
    }

    [HttpPost("seed")]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<int>>> SeedStandardRates(CancellationToken ct = default)
    {
        int count = await _taxRateService.SeedStandardRatesAsync(ct);
        return OkResponse(count);
    }
}
