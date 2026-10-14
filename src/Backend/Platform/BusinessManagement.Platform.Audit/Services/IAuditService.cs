using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Platform.Audit.Services;

public interface IAuditService
{
    Task LogAsync(
        string action,
        string entityName,
        string entityId,
        object? oldValues = null,
        object? newValues = null,
        string? ipAddress = null,
        CancellationToken ct = default);

    Task<PagedResult<AuditLogDto>> GetLogsAsync(
        AuditLogFilterDto filter,
        CancellationToken ct = default);
}
