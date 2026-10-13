using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/finance")]
public class PeriodsController : ApiController
{
    private readonly IPeriodService _periodService;

    public PeriodsController(IPeriodService periodService)
    {
        _periodService = periodService;
    }

    [HttpGet("fiscal-years")]
    [HasPermission("PERIOD_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FiscalYearDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FiscalYearDto>>>> GetFiscalYears(CancellationToken ct = default)
    {
        var years = await _periodService.GetFiscalYearsAsync(ct);
        return OkResponse(years);
    }

    [HttpGet("fiscal-years/{id:guid}")]
    [HasPermission("PERIOD_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<FiscalYearDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FiscalYearDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FiscalYearDto>>> GetFiscalYearById(Guid id, CancellationToken ct = default)
    {
        var year = await _periodService.GetFiscalYearByIdAsync(id, ct);
        if (year == null)
            return FailResponse<FiscalYearDto>("NOT_FOUND", $"Fiscal year '{id}' was not found.", StatusCodes.Status404NotFound);

        return OkResponse(year);
    }

    [HttpPost("fiscal-years")]
    [HasPermission("PERIOD_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<FiscalYearDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<FiscalYearDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<FiscalYearDto>>> CreateFiscalYear(
        [FromBody] CreateFiscalYearDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var created = await _periodService.CreateFiscalYearAsync(dto, ct);
            return CreatedResponse($"/api/v1/finance/fiscal-years/{created.Id}", created);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FailResponse<FiscalYearDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("fiscal-years/{id:guid}/close")]
    [HasPermission("PERIOD_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> CloseFiscalYear(Guid id, CancellationToken ct = default)
    {
        var result = await _periodService.CloseFiscalYearAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("periods/{id:guid}/close")]
    [HasPermission("PERIOD_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> ClosePeriod(Guid id, CancellationToken ct = default)
    {
        var result = await _periodService.ClosePeriodAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("periods/{id:guid}/lock")]
    [HasPermission("PERIOD_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> LockPeriod(Guid id, CancellationToken ct = default)
    {
        var result = await _periodService.LockPeriodAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("periods/{id:guid}/reopen")]
    [HasPermission("PERIOD_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<bool>>> ReopenPeriod(Guid id, CancellationToken ct = default)
    {
        try
        {
            var result = await _periodService.ReopenPeriodAsync(id, ct);
            return OkResponse(result);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<bool>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
