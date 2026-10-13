using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/receivables")]
public class ReceivablesController : ApiController
{
    private readonly IReceivablesService _receivablesService;

    public ReceivablesController(IReceivablesService receivablesService)
    {
        _receivablesService = receivablesService;
    }

    [HttpGet("summary")]
    [HasPermission("RECEIVABLE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<ReceivablesSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ReceivablesSummaryDto>>> GetSummary(CancellationToken ct = default)
    {
        var summary = await _receivablesService.GetReceivablesSummaryAsync(ct);
        return OkResponse(summary);
    }

    [HttpGet("aging")]
    [HasPermission("RECEIVABLE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CustomerAgingDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CustomerAgingDto>>>> GetAging(
        [FromQuery] DateTime? asOfDate,
        CancellationToken ct = default)
    {
        var aging = await _receivablesService.GetCustomerAgingAsync(asOfDate, ct);
        return OkResponse(aging);
    }

    [HttpGet("customers/{customerId:guid}/statement")]
    [HasPermission("RECEIVABLE_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<CustomerStatementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CustomerStatementDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CustomerStatementDto>>> GetStatement(
        Guid customerId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct = default)
    {
        try
        {
            var from = fromDate ?? DateTime.UtcNow.AddMonths(-1);
            var to = toDate ?? DateTime.UtcNow;
            var statement = await _receivablesService.GetCustomerStatementAsync(customerId, from, to, ct);
            return OkResponse(statement);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<CustomerStatementDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }
}
