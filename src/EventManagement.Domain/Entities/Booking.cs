using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Booking
{
    public int Id { get; set; }

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public int? WaitlistPosition { get; set; }
    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
    public string? Notes { get; set; }
}
