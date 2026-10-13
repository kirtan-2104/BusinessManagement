using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/tax/hsn-sac")]
public class HsnSacController : ApiController
{
    private readonly IHsnSacService _hsnSacService;

    public HsnSacController(IHsnSacService hsnSacService)
    {
        _hsnSacService = hsnSacService;
    }

    [HttpGet]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<HsnSacCodeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<HsnSacCodeDto>>>> GetCodes(
        [FromQuery] string? search,
        [FromQuery] HsnSacType? type,
        [FromQuery] string? chapter,
        [FromQuery] bool activeOnly = false,
        CancellationToken ct = default)
    {
        var list = await _hsnSacService.GetCodesAsync(search, type, chapter, activeOnly, ct);
        return OkResponse(list);
    }

    [HttpGet("{code}")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<HsnSacCodeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<HsnSacCodeDto>>> GetByCode(
        [FromRoute] string code,
        CancellationToken ct = default)
    {
        var item = await _hsnSacService.GetCodeByCodeAsync(code, ct);
        if (item == null)
            return FailResponse<HsnSacCodeDto>("HSN_NOT_FOUND", $"HSN/SAC code '{code}' was not found.", 404);

        return OkResponse(item);
    }

    [HttpPost]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<HsnSacCodeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<HsnSacCodeDto>>> CreateCode(
        [FromBody] CreateHsnSacRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return FailResponse<HsnSacCodeDto>("INVALID_CODE", "HSN/SAC code is required.");

        if (string.IsNullOrWhiteSpace(request.Description))
            return FailResponse<HsnSacCodeDto>("INVALID_DESCRIPTION", "Description is required.");

        try
        {
            var created = await _hsnSacService.CreateCodeAsync(request, ct);
            return CreatedResponse($"/api/v1/tax/hsn-sac/{created.Code}", created);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<HsnSacCodeDto>("DUPLICATE_CODE", ex.Message);
        }
    }

    [HttpPut("{id:guid}")]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<HsnSacCodeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<HsnSacCodeDto>>> UpdateCode(
        [FromRoute] Guid id,
        [FromBody] UpdateHsnSacRequest request,
        CancellationToken ct = default)
    {
        try
        {
            var updated = await _hsnSacService.UpdateCodeAsync(id, request, ct);
            return OkResponse(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<HsnSacCodeDto>("NOT_FOUND", ex.Message, 404);
        }
    }

    [HttpPost("seed-plastics")]
    [HasPermission("TAX_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<int>>> SeedPlasticsCatalog(CancellationToken ct = default)
    {
        int count = await _hsnSacService.SeedPlasticsHsnCatalogAsync(ct);
        return OkResponse(count);
    }
}
