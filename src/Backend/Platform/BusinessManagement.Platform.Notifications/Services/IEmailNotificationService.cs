using BusinessManagement.Platform.Notifications.DTOs;

namespace BusinessManagement.Platform.Notifications.Services;

public interface IEmailNotificationService
{
    Task SendEmailAsync(SendEmailRequestDto request, CancellationToken ct = default);
}
