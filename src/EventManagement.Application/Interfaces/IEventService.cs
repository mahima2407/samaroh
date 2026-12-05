using EventManagement.Application.DTOs.Events;

namespace EventManagement.Application.Interfaces;

public interface IEventService
{
    Task<IReadOnlyList<EventCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<PagedResultDto<EventDto>> GetEventsAsync(EventFilterDto filter, bool isAdminOrOrganiser, CancellationToken cancellationToken = default);
    Task<EventDto> GetEventByIdAsync(int id, bool isAdminOrOrganiser, CancellationToken cancellationToken = default);
    Task<EventDto> CreateEventAsync(CreateEventRequestDto request, string organiserId, CancellationToken cancellationToken = default);
    Task<EventDto> UpdateEventAsync(int id, UpdateEventRequestDto request, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task DeleteEventAsync(int id, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<EventDto> PublishEventAsync(int id, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<EventDto> CancelEventAsync(int id, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<EventDto> CompleteEventAsync(int id, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<int> SendEventRemindersAsync(int id, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
}
