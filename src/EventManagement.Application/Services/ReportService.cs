using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Services;

public class ReportService(IUnitOfWork unitOfWork) : IReportService
{
    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var allEvents = await unitOfWork.Events.GetAllAsync(cancellationToken);
        var scopedEvents = isAdmin
            ? allEvents
            : allEvents.Where(e => string.Equals(e.OrganiserId, currentUserId, StringComparison.Ordinal)).ToList();

        var eventIds = scopedEvents.Select(e => e.Id).ToHashSet();
        var scopedBookings = await unitOfWork.Bookings.FindAsync(
            b => eventIds.Contains(b.EventId),
            cancellationToken);

        var now = DateTime.UtcNow;

        return new DashboardSummaryDto(
            TotalEvents: scopedEvents.Count,
            PublishedEvents: scopedEvents.Count(e => e.Status == EventStatus.Published),
            DraftEvents: scopedEvents.Count(e => e.Status == EventStatus.Draft),
            CancelledEvents: scopedEvents.Count(e => e.Status == EventStatus.Cancelled),
            CompletedEvents: scopedEvents.Count(e => e.Status == EventStatus.Completed),
            TotalConfirmedBookings: scopedBookings.Count(b => b.Status == BookingStatus.Confirmed),
            TotalWaitlistedBookings: scopedBookings.Count(b => b.Status == BookingStatus.Waitlisted),
            UpcomingEventsCount: scopedEvents.Count(e => e.Status == EventStatus.Published && e.StartDate > now));
    }

    public async Task<IReadOnlyList<AttendanceReportItemDto>> GetAttendanceReportAsync(
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var allEvents = await unitOfWork.Events.GetAllAsync(cancellationToken);
        var scopedEvents = (isAdmin
                ? allEvents
                : allEvents.Where(e => string.Equals(e.OrganiserId, currentUserId, StringComparison.Ordinal)))
            .OrderByDescending(e => e.StartDate)
            .ToList();

        var categories = (await unitOfWork.EventCategories.GetAllAsync(cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);

        var eventIds = scopedEvents.Select(e => e.Id).ToHashSet();
        var bookings = await unitOfWork.Bookings.FindAsync(
            b => eventIds.Contains(b.EventId),
            cancellationToken);

        var bookingsByEvent = bookings
            .GroupBy(b => b.EventId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return scopedEvents.Select(ev =>
        {
            bookingsByEvent.TryGetValue(ev.Id, out var evBookings);
            var confirmed = evBookings?.Count(b => b.Status == BookingStatus.Confirmed) ?? 0;
            var waitlisted = evBookings?.Count(b => b.Status == BookingStatus.Waitlisted) ?? 0;
            var cancelled = evBookings?.Count(b => b.Status == BookingStatus.Cancelled) ?? 0;
            var occupancy = ev.Capacity > 0
                ? Math.Round((double)confirmed / ev.Capacity * 100, 1)
                : 0.0;

            return new AttendanceReportItemDto(
                ev.Id,
                ev.Title,
                categories.GetValueOrDefault(ev.CategoryId, "Unknown"),
                ev.Status,
                ev.StartDate,
                ev.Capacity,
                confirmed,
                waitlisted,
                cancelled,
                occupancy);
        }).ToList();
    }
}
