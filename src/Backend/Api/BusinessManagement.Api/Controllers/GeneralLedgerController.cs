using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/finance/ledger")]
public class GeneralLedgerController : ApiController
{
    private readonly IGeneralLedgerService _generalLedgerService;

    public GeneralLedgerController(IGeneralLedgerService generalLedgerService)
    {
        _generalLedgerService = generalLedgerService;
    }

    [HttpGet("accounts/{accountId:guid}/statement")]
    [HasPermission("LEDGER_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<AccountLedgerStatementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<AccountLedgerStatementDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<AccountLedgerStatementDto>>> GetAccountStatement(
        Guid accountId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct = default)
    {
        try
        {
            var statement = await _generalLedgerService.GetAccountLedgerStatementAsync(accountId, fromDate, toDate, ct);
            return OkResponse(statement);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<AccountLedgerStatementDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpGet("trial-balance")]
    [HasPermission("LEDGER_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<TrialBalanceReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TrialBalanceReportDto>>> GetTrialBalance(
        [FromQuery] DateTime? asOfDate,
        CancellationToken ct = default)
    {
        var report = await _generalLedgerService.GetTrialBalanceAsync(asOfDate, ct);
        return OkResponse(report);
    }
}
