using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/tax/calculate")]
public class TaxCalculatorController : ApiController
{
    private readonly ITaxEngine _taxEngine;

    public TaxCalculatorController(ITaxEngine taxEngine)
    {
        _taxEngine = taxEngine;
    }

    public record CalculateLineRequest(
        TaxLineCalculationCommand Command,
        string? OriginStateCode,
        string? DestinationStateCode,
        DateTime? TransactionDate
    );

    public record CalculateDocumentRequest(
        List<TaxLineCalculationCommand> Lines,
        string? OriginStateCode,
        string? DestinationStateCode,
        DateTime? TransactionDate
    );

    [HttpPost("line")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<TaxCalculationDetail>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TaxCalculationDetail>>> CalculateLineTax(
        [FromBody] CalculateLineRequest request,
        CancellationToken ct = default)
    {
        var result = await _taxEngine.CalculateLineTaxAsync(
            request.Command,
            request.OriginStateCode,
            request.DestinationStateCode,
            request.TransactionDate ?? DateTime.UtcNow,
            ct
        );

        return OkResponse(result);
    }

    [HttpPost("document-summary")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<DocumentTaxSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DocumentTaxSummary>>> CalculateDocumentSummary(
        [FromBody] CalculateDocumentRequest request,
        CancellationToken ct = default)
    {
        var summary = await _taxEngine.CalculateDocumentTaxSummaryAsync(
            request.Lines,
            request.OriginStateCode,
            request.DestinationStateCode,
            request.TransactionDate ?? DateTime.UtcNow,
            ct
        );

        return OkResponse(summary);
    }

    [HttpPost("simulate")]
    [HasPermission("TAX_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<TaxCalculationDetail>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TaxCalculationDetail>>> SimulateTax(
        [FromBody] SimulateTaxRequest request,
        CancellationToken ct = default)
    {
        var result = await _taxEngine.SimulateTaxAsync(request, ct);
        return OkResponse(result);
    }
}
