using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/audit")]
public class AuditController : ApiController
{
    private readonly IAuditService _auditService;

    public AuditController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    [HasPermission("AUDIT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> GetAuditLogs(
        [FromQuery] AuditLogFilterDto filter,
        CancellationToken ct = default)
    {
        var result = await _auditService.GetLogsAsync(filter, ct);
        return OkResponse(result);
    }
}
