using BusinessManagement.Platform.Notifications.DTOs;
using BusinessManagement.Platform.Notifications.Entities;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Notifications.Services;

public class NotificationService : INotificationService
{
    private readonly NotificationsDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public NotificationService(
        NotificationsDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<InAppNotificationDto> SendNotificationAsync(
        CreateNotificationRequestDto request,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Message);

        var tenantId = _tenantContext.TenantId;

        var notification = new InAppNotification(
            Guid.NewGuid(),
            tenantId,
            request.UserId,
            request.Title,
            request.Message,
            request.Severity,
            request.LinkUrl);

        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync(ct);

        return MapToDto(notification);
    }

    public async Task<IReadOnlyList<InAppNotificationDto>> GetUserNotificationsAsync(
        bool unreadOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var currentUserId = _currentUserContext.UserId;

        var query = _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == null || n.UserId == currentUserId);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((Math.Max(1, page) - 1) * Math.Clamp(pageSize, 1, 100))
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(ct);

        return items.Select(MapToDto).ToList();
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken ct = default)
    {
        var currentUserId = _currentUserContext.UserId;

        return await _dbContext.Notifications
            .CountAsync(n => !n.IsRead && (n.UserId == null || n.UserId == currentUserId), ct);
    }

    public async Task<bool> MarkAsReadAsync(Guid notificationId, CancellationToken ct = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId, ct);

        if (notification == null)
        {
            return false;
        }

        notification.MarkAsRead();
        await _dbContext.SaveChangesAsync(ct);

        return true;
    }

    public async Task MarkAllAsReadAsync(CancellationToken ct = default)
    {
        var currentUserId = _currentUserContext.UserId;

        var unreadNotifications = await _dbContext.Notifications
            .Where(n => !n.IsRead && (n.UserId == null || n.UserId == currentUserId))
            .ToListAsync(ct);

        foreach (var n in unreadNotifications)
        {
            n.MarkAsRead();
        }

        if (unreadNotifications.Count > 0)
        {
            await _dbContext.SaveChangesAsync(ct);
        }
    }

    private static InAppNotificationDto MapToDto(InAppNotification n) => new()
    {
        Id = n.Id,
        UserId = n.UserId,
        Title = n.Title,
        Message = n.Message,
        Severity = n.Severity,
        LinkUrl = n.LinkUrl,
        IsRead = n.IsRead,
        ReadAtUtc = n.ReadAtUtc,
        CreatedAtUtc = n.CreatedAtUtc
    };
}
