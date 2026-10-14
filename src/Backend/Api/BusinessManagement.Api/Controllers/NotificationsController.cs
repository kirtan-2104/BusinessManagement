using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Notifications.DTOs;
using BusinessManagement.Platform.Notifications.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/notifications")]
public class NotificationsController : ApiController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<InAppNotificationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InAppNotificationDto>>>> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _notificationService.GetUserNotificationsAsync(unreadOnly, page, pageSize, ct);
        return OkResponse(result);
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<int>>> GetUnreadCount(CancellationToken ct = default)
    {
        var count = await _notificationService.GetUnreadCountAsync(ct);
        return OkResponse(count);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<InAppNotificationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<InAppNotificationDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<InAppNotificationDto>>> SendNotification(
        [FromBody] CreateNotificationRequestDto request,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _notificationService.SendNotificationAsync(request, ct);
            return OkResponse(result);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<InAppNotificationDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<bool>>> MarkAsRead(
        Guid id,
        CancellationToken ct = default)
    {
        var success = await _notificationService.MarkAsReadAsync(id, ct);
        if (!success)
        {
            return FailResponse<bool>("NOT_FOUND", "Notification not found.", StatusCodes.Status404NotFound);
        }

        return OkResponse(true);
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> MarkAllAsRead(CancellationToken ct = default)
    {
        await _notificationService.MarkAllAsReadAsync(ct);
        return OkResponse(true);
    }
}
