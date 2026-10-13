using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/payables")]
public class PayablesController : ApiController
{
    private readonly IPayablesService _payablesService;

    public PayablesController(IPayablesService payablesService)
    {
        _payablesService = payablesService;
    }

    [HttpGet("summary")]
    [HasPermission("PAYABLE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PayablesSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PayablesSummaryDto>>> GetSummary(CancellationToken ct = default)
    {
        var summary = await _payablesService.GetPayablesSummaryAsync(ct);
        return OkResponse(summary);
    }

    [HttpGet("aging")]
    [HasPermission("PAYABLE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SupplierAgingDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierAgingDto>>>> GetAging(
        [FromQuery] DateTime? asOfDate,
        CancellationToken ct = default)
    {
        var aging = await _payablesService.GetSupplierAgingAsync(asOfDate, ct);
        return OkResponse(aging);
    }

    [HttpGet("suppliers/{supplierId:guid}/statement")]
    [HasPermission("PAYABLE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<SupplierStatementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SupplierStatementDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SupplierStatementDto>>> GetStatement(
        Guid supplierId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct = default)
    {
        try
        {
            var from = fromDate ?? DateTime.UtcNow.AddMonths(-1);
            var to = toDate ?? DateTime.UtcNow;
            var statement = await _payablesService.GetSupplierStatementAsync(supplierId, from, to, ct);
            return OkResponse(statement);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SupplierStatementDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }
}
