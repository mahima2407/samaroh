using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Bookings;

public record CreateBookingRequestDto(int EventId, string? Notes = null);

public record BookingDto(
    int Id,
    int EventId,
    string EventTitle,
    string EventLocation,
    DateTime EventStartDate,
    DateTime EventEndDate,
    string UserId,
    string UserName,
    string UserEmail,
    BookingStatus Status,
    int? WaitlistPosition,
    DateTime BookedAt,
    DateTime? CancelledAt,
    string? Notes);
