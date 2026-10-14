using BusinessManagement.Platform.Notifications.DTOs;
using Microsoft.Extensions.Logging;

namespace BusinessManagement.Platform.Notifications.Services;

public class MockEmailNotificationService : IEmailNotificationService
{
    private readonly ILogger<MockEmailNotificationService> _logger;

    public MockEmailNotificationService(ILogger<MockEmailNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(SendEmailRequestDto request, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "[Email Delivery Simulation] To: {ToEmail} | Subject: {Subject} | Body length: {BodyLength} | Attachment: {Attachment}",
            request.ToEmail,
            request.Subject,
            request.BodyHtml.Length,
            request.AttachmentFileName ?? "(none)");

        return Task.CompletedTask;
    }
}
