using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Services;

public class EventService(
    IUnitOfWork unitOfWork,
    INotificationService notificationService,
    IUserLookupService userLookupService) : IEventService
{
    public async Task<IReadOnlyList<EventCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await unitOfWork.EventCategories.GetAllAsync(cancellationToken);
        return categories
            .OrderBy(c => c.Name)
            .Select(c => new EventCategoryDto(c.Id, c.Name, c.Description))
            .ToList();
    }

    public async Task<PagedResultDto<EventDto>> GetEventsAsync(
        EventFilterDto filter,
        bool isAdminOrOrganiser,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 50);

        var allEvents = await unitOfWork.Events.GetAllAsync(cancellationToken);
        var query = allEvents.AsEnumerable();

        if (!isAdminOrOrganiser)
        {
            query = query.Where(e => e.Status is EventStatus.Published or EventStatus.Completed);
        }
        else if (filter.Status.HasValue)
        {
            query = query.Where(e => e.Status == filter.Status.Value);
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(e => e.CategoryId == filter.CategoryId.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(e => e.StartDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(e => e.EndDate <= filter.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(e =>
                e.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Location.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query.OrderBy(e => e.StartDate).ToList();
        var totalCount = ordered.Count;
        var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = await MapEventsAsync(paged, cancellationToken);
        return new PagedResultDto<EventDto>(dtos, totalCount, page, pageSize);
    }

    public async Task<EventDto> GetEventByIdAsync(
        int id,
        bool isAdminOrOrganiser,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        if (!isAdminOrOrganiser && ev.Status == EventStatus.Draft)
            throw new ForbiddenException("You do not have permission to view draft events.");

        var mapped = await MapEventsAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> CreateEventAsync(
        CreateEventRequestDto request,
        string organiserId,
        CancellationToken cancellationToken = default)
    {
        var category = await unitOfWork.EventCategories.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category {request.CategoryId} not found.");

        var ev = new Event
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Location = request.Location.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Capacity = request.Capacity,
            CategoryId = category.Id,
            OrganiserId = organiserId,
            Status = EventStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        await unitOfWork.Events.AddAsync(ev, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> UpdateEventAsync(
        int id,
        UpdateEventRequestDto request,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        EnsureOwnership(ev, currentUserId, isAdmin);

        if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new BadRequestException($"Cannot edit an event that is {ev.Status}.");

        var category = await unitOfWork.EventCategories.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category {request.CategoryId} not found.");

        var confirmedCount = await unitOfWork.Bookings.CountAsync(
            b => b.EventId == id && b.Status == BookingStatus.Confirmed,
            cancellationToken);

        if (request.Capacity < confirmedCount)
            throw new BadRequestException($"Capacity ({request.Capacity}) cannot be less than confirmed bookings ({confirmedCount}).");

        ev.Title = request.Title.Trim();
        ev.Description = request.Description.Trim();
        ev.Location = request.Location.Trim();
        ev.StartDate = request.StartDate;
        ev.EndDate = request.EndDate;
        ev.Capacity = request.Capacity;
        ev.CategoryId = category.Id;
        ev.UpdatedAt = DateTime.UtcNow;

        unitOfWork.Events.Update(ev);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task DeleteEventAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        EnsureOwnership(ev, currentUserId, isAdmin);

        if (ev.Status != EventStatus.Draft && !isAdmin)
            throw new BadRequestException("Only Draft events can be deleted by organisers. Cancel published events instead.");

        unitOfWork.Events.Remove(ev);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<EventDto> PublishEventAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        EnsureOwnership(ev, currentUserId, isAdmin);

        if (ev.Status != EventStatus.Draft)
            throw new BadRequestException($"Only Draft events can be published. Current status: {ev.Status}.");

        ev.Status = EventStatus.Published;
        ev.UpdatedAt = DateTime.UtcNow;
        unitOfWork.Events.Update(ev);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> CancelEventAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        EnsureOwnership(ev, currentUserId, isAdmin);

        if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new BadRequestException($"Event is already {ev.Status}.");

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            ev.Status = EventStatus.Cancelled;
            ev.UpdatedAt = DateTime.UtcNow;
            unitOfWork.Events.Update(ev);

            var activeBookings = await unitOfWork.Bookings.FindAsync(
                b => b.EventId == id && b.Status != BookingStatus.Cancelled,
                cancellationToken);

            foreach (var booking in activeBookings)
            {
                booking.Status = BookingStatus.Cancelled;
                booking.WaitlistPosition = null;
                booking.CancelledAt = DateTime.UtcNow;
                unitOfWork.Bookings.Update(booking);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);

            foreach (var booking in activeBookings)
            {
                await notificationService.SendNotificationAsync(
                    booking.UserId,
                    NotificationType.EventCancelled,
                    $"Event Cancelled: {ev.Title}",
                    $"The event '{ev.Title}' scheduled for {ev.StartDate:yyyy-MM-dd HH:mm} UTC has been cancelled.",
                    ev.Id,
                    cancellationToken);
            }
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        var mapped = await MapEventsAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> CompleteEventAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        EnsureOwnership(ev, currentUserId, isAdmin);

        if (ev.Status != EventStatus.Published)
            throw new BadRequestException($"Only Published events can be marked as Completed. Current status: {ev.Status}.");

        ev.Status = EventStatus.Completed;
        ev.UpdatedAt = DateTime.UtcNow;
        unitOfWork.Events.Update(ev);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<int> SendEventRemindersAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Event {id} not found.");

        EnsureOwnership(ev, currentUserId, isAdmin);

        if (ev.Status != EventStatus.Published)
            throw new BadRequestException("Reminders can only be sent for Published events.");

        var confirmedBookings = await unitOfWork.Bookings.FindAsync(
            b => b.EventId == id && b.Status == BookingStatus.Confirmed,
            cancellationToken);

        foreach (var booking in confirmedBookings)
        {
            await notificationService.SendNotificationAsync(
                booking.UserId,
                NotificationType.EventReminder,
                $"Reminder: {ev.Title}",
                $"Reminder: '{ev.Title}' starts at {ev.StartDate:yyyy-MM-dd HH:mm} UTC at {ev.Location}.",
                ev.Id,
                cancellationToken);
        }

        return confirmedBookings.Count;
    }

    private static void EnsureOwnership(Event ev, string currentUserId, bool isAdmin)
    {
        if (!isAdmin && !string.Equals(ev.OrganiserId, currentUserId, StringComparison.Ordinal))
            throw new ForbiddenException("You can only manage events that you created.");
    }

    private async Task<IReadOnlyList<EventDto>> MapEventsAsync(
        IReadOnlyList<Event> events,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0)
            return [];

        var categories = (await unitOfWork.EventCategories.GetAllAsync(cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);

        var organiserIds = events.Select(e => e.OrganiserId).Distinct();
        var users = await userLookupService.GetUsersByIdsAsync(organiserIds, cancellationToken);

        var eventIds = events.Select(e => e.Id).ToHashSet();
        var relevantBookings = await unitOfWork.Bookings.FindAsync(
            b => eventIds.Contains(b.EventId) && b.Status != BookingStatus.Cancelled,
            cancellationToken);

        var bookingGroups = relevantBookings
            .GroupBy(b => b.EventId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return events.Select(ev =>
        {
            bookingGroups.TryGetValue(ev.Id, out var evBookings);
            var confirmed = evBookings?.Count(b => b.Status == BookingStatus.Confirmed) ?? 0;
            var waitlisted = evBookings?.Count(b => b.Status == BookingStatus.Waitlisted) ?? 0;
            var available = Math.Max(0, ev.Capacity - confirmed);

            return new EventDto(
                ev.Id,
                ev.Title,
                ev.Description,
                ev.Location,
                ev.StartDate,
                ev.EndDate,
                ev.Capacity,
                confirmed,
                waitlisted,
                available,
                ev.Status,
                ev.CategoryId,
                categories.GetValueOrDefault(ev.CategoryId, "Unknown"),
                ev.OrganiserId,
                users.TryGetValue(ev.OrganiserId, out var org) ? org.FullName : "Unknown",
                ev.CreatedAt);
        }).ToList();
    }
}
