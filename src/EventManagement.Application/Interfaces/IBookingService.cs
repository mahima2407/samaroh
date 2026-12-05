using EventManagement.Application.DTOs.Bookings;

namespace EventManagement.Application.Interfaces;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(CreateBookingRequestDto request, string userId, CancellationToken cancellationToken = default);
    Task<BookingDto> CancelBookingAsync(int bookingId, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingDto>> GetMyBookingsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingDto>> GetEventBookingsAsync(int eventId, string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
}
