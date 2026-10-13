using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/tax/exemptions")]
public class TaxExemptionsController : ApiController
{
    private readonly IHsnSacService _hsnSacService;

    public TaxExemptionsController(IHsnSacService hsnSacService)
    {
        _hsnSacService = hsnSacService;
    }

    [HttpGet]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TaxExemptionReasonDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TaxExemptionReasonDto>>>> GetExemptionReasons(CancellationToken ct = default)
    {
        var reasons = await _hsnSacService.GetExemptionReasonsAsync(ct);
        return OkResponse(reasons);
    }
}
