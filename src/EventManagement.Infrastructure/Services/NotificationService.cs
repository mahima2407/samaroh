using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Services;

public class NotificationService(
    IUnitOfWork unitOfWork,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task SendNotificationAsync(
        string userId,
        NotificationType type,
        string subject,
        string message,
        int? eventId = null,
        CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            EventId = eventId,
            Type = type,
            Subject = subject,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "[NOTIFICATION STUB] ToUser={UserId} | Type={Type} | Subject={Subject} | Message={Message}",
            userId, type, subject, message);
    }
}
