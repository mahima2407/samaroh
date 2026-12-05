using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Services;

public class BookingService(
    IUnitOfWork unitOfWork,
    INotificationService notificationService,
    IUserLookupService userLookupService) : IBookingService
{
    public async Task<BookingDto> CreateBookingAsync(
        CreateBookingRequestDto request,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        if (ev.Status != EventStatus.Published)
            throw new BadRequestException("Bookings are only allowed for Published events.");

        if (ev.EndDate <= DateTime.UtcNow)
            throw new BadRequestException("Cannot book an event that has already ended.");

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        Booking savedBooking;
        try
        {
            var existingBooking = await unitOfWork.Bookings.FirstOrDefaultAsync(
                b => b.EventId == request.EventId && b.UserId == userId,
                cancellationToken);

            if (existingBooking is not null && existingBooking.Status != BookingStatus.Cancelled)
                throw new ConflictException("You already have an active booking for this event.");

            var eventBookings = await unitOfWork.Bookings.FindAsync(
                b => b.EventId == request.EventId && b.Status != BookingStatus.Cancelled,
                cancellationToken);

            var confirmedCount = eventBookings.Count(b => b.Status == BookingStatus.Confirmed);
            var isConfirmed = confirmedCount < ev.Capacity;
            var nextWaitlistPos = isConfirmed
                ? (int?)null
                : (eventBookings.Where(b => b.Status == BookingStatus.Waitlisted).Max(b => b.WaitlistPosition) ?? 0) + 1;

            if (existingBooking is not null)
            {
                // Reactivate previously cancelled booking to satisfy unique (EventId, UserId) constraint
                existingBooking.Status = isConfirmed ? BookingStatus.Confirmed : BookingStatus.Waitlisted;
                existingBooking.WaitlistPosition = nextWaitlistPos;
                existingBooking.BookedAt = DateTime.UtcNow;
                existingBooking.CancelledAt = null;
                existingBooking.Notes = request.Notes?.Trim();
                unitOfWork.Bookings.Update(existingBooking);
                savedBooking = existingBooking;
            }
            else
            {
                savedBooking = new Booking
                {
                    EventId = ev.Id,
                    UserId = userId,
                    Status = isConfirmed ? BookingStatus.Confirmed : BookingStatus.Waitlisted,
                    WaitlistPosition = nextWaitlistPos,
                    BookedAt = DateTime.UtcNow,
                    Notes = request.Notes?.Trim()
                };
                await unitOfWork.Bookings.AddAsync(savedBooking, cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);

            if (savedBooking.Status == BookingStatus.Confirmed)
            {
                await notificationService.SendNotificationAsync(
                    userId,
                    NotificationType.BookingConfirmation,
                    $"Booking Confirmed: {ev.Title}",
                    $"Your seat for '{ev.Title}' on {ev.StartDate:yyyy-MM-dd HH:mm} UTC is confirmed.",
                    ev.Id,
                    cancellationToken);
            }
            else
            {
                await notificationService.SendNotificationAsync(
                    userId,
                    NotificationType.WaitlistAdded,
                    $"Added to Waitlist: {ev.Title}",
                    $"'{ev.Title}' is currently full. You are #{savedBooking.WaitlistPosition} on the waitlist.",
                    ev.Id,
                    cancellationToken);
            }
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        var dtos = await MapBookingsAsync([savedBooking], cancellationToken);
        return dtos[0];
    }

    public async Task<BookingDto> CancelBookingAsync(
        int bookingId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await unitOfWork.Bookings.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking {bookingId} not found.");

        var ev = await unitOfWork.Events.GetByIdAsync(booking.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {booking.EventId} not found.");

        var isBookingOwner = string.Equals(booking.UserId, currentUserId, StringComparison.Ordinal);
        var isEventOrganiser = string.Equals(ev.OrganiserId, currentUserId, StringComparison.Ordinal);
        if (!isAdmin && !isBookingOwner && !isEventOrganiser)
            throw new ForbiddenException("You do not have permission to cancel this booking.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new BadRequestException("Booking is already cancelled.");

        var wasConfirmed = booking.Status == BookingStatus.Confirmed;
        Booking? promotedBooking = null;

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            booking.Status = BookingStatus.Cancelled;
            booking.WaitlistPosition = null;
            booking.CancelledAt = DateTime.UtcNow;
            unitOfWork.Bookings.Update(booking);

            var waitlisted = (await unitOfWork.Bookings.FindAsync(
                    b => b.EventId == booking.EventId &&
                         b.Status == BookingStatus.Waitlisted &&
                         b.Id != booking.Id,
                    cancellationToken))
                .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
                .ThenBy(b => b.BookedAt)
                .ToList();

            if (wasConfirmed && waitlisted.Count > 0)
            {
                promotedBooking = waitlisted[0];
                promotedBooking.Status = BookingStatus.Confirmed;
                promotedBooking.WaitlistPosition = null;
                unitOfWork.Bookings.Update(promotedBooking);
                waitlisted.RemoveAt(0);
            }

            // Re-index remaining waitlist positions sequentially (1..N)
            for (var i = 0; i < waitlisted.Count; i++)
            {
                var desiredPos = i + 1;
                if (waitlisted[i].WaitlistPosition != desiredPos)
                {
                    waitlisted[i].WaitlistPosition = desiredPos;
                    unitOfWork.Bookings.Update(waitlisted[i]);
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);

            await notificationService.SendNotificationAsync(
                booking.UserId,
                NotificationType.BookingCancelled,
                $"Booking Cancelled: {ev.Title}",
                $"Your booking for '{ev.Title}' has been cancelled.",
                ev.Id,
                cancellationToken);

            if (promotedBooking is not null)
            {
                await notificationService.SendNotificationAsync(
                    promotedBooking.UserId,
                    NotificationType.WaitlistPromoted,
                    $"Seat Confirmed from Waitlist: {ev.Title}",
                    $"Good news! A seat opened up for '{ev.Title}' and your booking is now Confirmed.",
                    ev.Id,
                    cancellationToken);
            }
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        var dtos = await MapBookingsAsync([booking], cancellationToken);
        return dtos[0];
    }

    public async Task<IReadOnlyList<BookingDto>> GetMyBookingsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var bookings = (await unitOfWork.Bookings.FindAsync(b => b.UserId == userId, cancellationToken))
            .OrderByDescending(b => b.BookedAt)
            .ToList();

        return await MapBookingsAsync(bookings, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingDto>> GetEventBookingsAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await unitOfWork.Events.GetByIdAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event {eventId} not found.");

        if (!isAdmin && !string.Equals(ev.OrganiserId, currentUserId, StringComparison.Ordinal))
            throw new ForbiddenException("You can only view bookings for events you created.");

        var bookings = (await unitOfWork.Bookings.FindAsync(b => b.EventId == eventId, cancellationToken))
            .OrderBy(b => b.Status)
            .ThenBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAt)
            .ToList();

        return await MapBookingsAsync(bookings, cancellationToken);
    }

    private async Task<IReadOnlyList<BookingDto>> MapBookingsAsync(
        IReadOnlyList<Booking> bookings,
        CancellationToken cancellationToken)
    {
        if (bookings.Count == 0)
            return [];

        var eventIds = bookings.Select(b => b.EventId).Distinct().ToHashSet();
        var events = (await unitOfWork.Events.FindAsync(e => eventIds.Contains(e.Id), cancellationToken))
            .ToDictionary(e => e.Id);

        var userIds = bookings.Select(b => b.UserId).Distinct();
        var users = await userLookupService.GetUsersByIdsAsync(userIds, cancellationToken);

        return bookings.Select(b =>
        {
            events.TryGetValue(b.EventId, out var ev);
            users.TryGetValue(b.UserId, out var user);

            return new BookingDto(
                b.Id,
                b.EventId,
                ev?.Title ?? "Unknown Event",
                ev?.Location ?? string.Empty,
                ev?.StartDate ?? DateTime.MinValue,
                ev?.EndDate ?? DateTime.MinValue,
                b.UserId,
                user?.FullName ?? "Unknown",
                user?.Email ?? string.Empty,
                b.Status,
                b.WaitlistPosition,
                b.BookedAt,
                b.CancelledAt,
                b.Notes);
        }).ToList();
    }
}
