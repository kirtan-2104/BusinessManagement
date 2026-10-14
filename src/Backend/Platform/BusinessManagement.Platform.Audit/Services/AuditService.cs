using System.Text.Json;
using BusinessManagement.Platform.Audit.DTOs;
using BusinessManagement.Platform.Audit.Entities;
using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Audit.Services;

public class AuditService : IAuditService
{
    private readonly AuditDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    public AuditService(
        AuditDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task LogAsync(
        string action,
        string entityName,
        string entityId,
        object? oldValues = null,
        object? newValues = null,
        string? ipAddress = null,
        CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        var userId = _currentUserContext.UserId;
        var userEmail = _currentUserContext.Email;

        string? oldJson = oldValues != null ? (oldValues is string s1 ? s1 : JsonSerializer.Serialize(oldValues, JsonOpts)) : null;
        string? newJson = newValues != null ? (newValues is string s2 ? s2 : JsonSerializer.Serialize(newValues, JsonOpts)) : null;

        var auditLog = new AuditLog(
            Guid.NewGuid(),
            tenantId,
            userId,
            userEmail,
            action,
            entityName,
            entityId,
            oldJson,
            newJson,
            ipAddress);

        _dbContext.AuditLogs.Add(auditLog);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<AuditLogDto>> GetLogsAsync(
        AuditLogFilterDto filter,
        CancellationToken ct = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
        {
            var en = filter.EntityName.Trim();
            query = query.Where(a => a.EntityName == en);
        }

        if (!string.IsNullOrWhiteSpace(filter.EntityId))
        {
            var eid = filter.EntityId.Trim();
            query = query.Where(a => a.EntityId == eid);
        }

        if (!string.IsNullOrWhiteSpace(filter.Action))
        {
            var act = filter.Action.Trim().ToUpperInvariant();
            query = query.Where(a => a.Action == act);
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(a => a.UserId == filter.UserId.Value);
        }

        if (filter.FromUtc.HasValue)
        {
            query = query.Where(a => a.TimestampUtc >= filter.FromUtc.Value);
        }

        if (filter.ToUtc.HasValue)
        {
            query = query.Where(a => a.TimestampUtc <= filter.ToUtc.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var items = await query
            .OrderByDescending(a => a.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                TenantId = a.TenantId,
                UserId = a.UserId,
                UserEmail = a.UserEmail,
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                OldValuesJson = a.OldValuesJson,
                NewValuesJson = a.NewValuesJson,
                IpAddress = a.IpAddress,
                TimestampUtc = a.TimestampUtc
            })
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>(items, totalCount, page, pageSize);
    }
}
