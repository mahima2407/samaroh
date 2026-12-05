using System.Security.Claims;
using EventManagement.Application.DTOs.Common;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
public class NotificationsController(IUnitOfWork unitOfWork) : ControllerBase
{
    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyNotifications(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var items = (await unitOfWork.Notifications.FindAsync(n => n.UserId == userId, cancellationToken))
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto(n.Id, n.EventId, n.Type, n.Subject, n.Message, n.IsRead, n.CreatedAt))
            .ToList();

        return Ok(ApiResponse<IReadOnlyList<NotificationDto>>.Ok(items));
    }

    [HttpPatch("{id:int}/read")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var notification = await unitOfWork.Notifications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Notification {id} not found.");

        if (!string.Equals(notification.UserId, userId, StringComparison.Ordinal))
            throw new ForbiddenException("You can only update your own notifications.");

        notification.IsRead = true;
        unitOfWork.Notifications.Update(notification);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object?>.Ok(null, "Notification marked as read."));
    }
}
