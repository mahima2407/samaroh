using EventManagement.Domain.Enums;

namespace EventManagement.Application.Interfaces;

public interface INotificationService
{
    Task SendNotificationAsync(
        string userId,
        NotificationType type,
        string subject,
        string message,
        int? eventId = null,
        CancellationToken cancellationToken = default);
}
