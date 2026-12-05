using System.Linq.Expressions;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace EventManagement.UnitTests;

public class BookingServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<Event>> _eventRepoMock = new();
    private readonly Mock<IRepository<Booking>> _bookingRepoMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<IUserLookupService> _userLookupMock = new();
    private readonly BookingService _sut;

    public BookingServiceTests()
    {
        _uowMock.Setup(u => u.Events).Returns(_eventRepoMock.Object);
        _uowMock.Setup(u => u.Bookings).Returns(_bookingRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _userLookupMock.Setup(u => u.GetUsersByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, UserSummary>
            {
                ["user-1"] = new("user-1", "Rahul Verma", "rahul@samaroh.com"),
                ["user-2"] = new("user-2", "Ananya Iyer", "ananya@samaroh.com")
            });

        _sut = new BookingService(_uowMock.Object, _notificationMock.Object, _userLookupMock.Object);
    }

    private static Event CreatePublishedEvent(int capacity = 2) => new()
    {
        Id = 1,
        Title = "Clean Architecture Workshop",
        Location = "Bengaluru",
        Status = EventStatus.Published,
        Capacity = capacity,
        OrganiserId = "org-1",
        StartDate = DateTime.UtcNow.AddDays(5),
        EndDate = DateTime.UtcNow.AddDays(5).AddHours(4)
    };

    [Fact]
    public async Task CreateBooking_ShouldConfirm_WhenCapacityAvailable()
    {
        var ev = CreatePublishedEvent(capacity: 2);
        _eventRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _eventRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Event, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([ev]);
        _bookingRepoMock.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null);
        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await _sut.CreateBookingAsync(new CreateBookingRequestDto(1), "user-1");

        result.Status.Should().Be(BookingStatus.Confirmed);
        result.WaitlistPosition.Should().BeNull();
        _notificationMock.Verify(n => n.SendNotificationAsync(
            "user-1", NotificationType.BookingConfirmation, It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateBooking_ShouldThrowConflict_WhenDuplicateActiveBookingExists()
    {
        var ev = CreatePublishedEvent(capacity: 2);
        _eventRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookingRepoMock.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Booking { Id = 10, EventId = 1, UserId = "user-1", Status = BookingStatus.Confirmed });

        Func<Task> act = () => _sut.CreateBookingAsync(new CreateBookingRequestDto(1), "user-1");

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CreateBooking_ShouldAddToWaitlist_WhenEventIsFull()
    {
        var ev = CreatePublishedEvent(capacity: 1);
        _eventRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _eventRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Event, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([ev]);
        _bookingRepoMock.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null);
        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Booking { Id = 1, EventId = 1, UserId = "user-other", Status = BookingStatus.Confirmed }
            ]);

        var result = await _sut.CreateBookingAsync(new CreateBookingRequestDto(1), "user-2");

        result.Status.Should().Be(BookingStatus.Waitlisted);
        result.WaitlistPosition.Should().Be(1);
        _notificationMock.Verify(n => n.SendNotificationAsync(
            "user-2", NotificationType.WaitlistAdded, It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelBooking_ShouldAutoPromoteFirstWaitlistedUser_WhenConfirmedBookingCancelled()
    {
        var ev = CreatePublishedEvent(capacity: 1);
        var confirmed = new Booking { Id = 1, EventId = 1, UserId = "user-1", Status = BookingStatus.Confirmed };
        var waitlistedFirst = new Booking { Id = 2, EventId = 1, UserId = "user-2", Status = BookingStatus.Waitlisted, WaitlistPosition = 1, BookedAt = DateTime.UtcNow.AddMinutes(-10) };
        var waitlistedSecond = new Booking { Id = 3, EventId = 1, UserId = "user-3", Status = BookingStatus.Waitlisted, WaitlistPosition = 2, BookedAt = DateTime.UtcNow.AddMinutes(-5) };

        _bookingRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(confirmed);
        _eventRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _eventRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Event, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([ev]);
        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([waitlistedFirst, waitlistedSecond]);

        var result = await _sut.CancelBookingAsync(1, "user-1", isAdmin: false);

        result.Status.Should().Be(BookingStatus.Cancelled);
        waitlistedFirst.Status.Should().Be(BookingStatus.Confirmed);
        waitlistedFirst.WaitlistPosition.Should().BeNull();
        waitlistedSecond.WaitlistPosition.Should().Be(1);

        _notificationMock.Verify(n => n.SendNotificationAsync(
            "user-2", NotificationType.WaitlistPromoted, It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelBooking_ShouldThrowForbidden_WhenDifferentParticipantCancels()
    {
        var ev = CreatePublishedEvent(capacity: 2);
        var booking = new Booking { Id = 1, EventId = 1, UserId = "user-1", Status = BookingStatus.Confirmed };

        _bookingRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(booking);
        _eventRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        Func<Task> act = () => _sut.CancelBookingAsync(1, "user-other", isAdmin: false);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
