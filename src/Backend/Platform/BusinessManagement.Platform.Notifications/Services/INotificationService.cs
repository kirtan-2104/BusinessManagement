using BusinessManagement.Platform.Notifications.DTOs;

namespace BusinessManagement.Platform.Notifications.Services;

public interface INotificationService
{
    Task<InAppNotificationDto> SendNotificationAsync(CreateNotificationRequestDto request, CancellationToken ct = default);
    Task<IReadOnlyList<InAppNotificationDto>> GetUserNotificationsAsync(bool unreadOnly = false, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task<bool> MarkAsReadAsync(Guid notificationId, CancellationToken ct = default);
    Task MarkAllAsReadAsync(CancellationToken ct = default);
}
