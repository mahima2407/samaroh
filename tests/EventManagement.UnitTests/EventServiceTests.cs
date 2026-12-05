using System.Linq.Expressions;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace EventManagement.UnitTests;

public class EventServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<Event>> _eventRepoMock = new();
    private readonly Mock<IRepository<EventCategory>> _categoryRepoMock = new();
    private readonly Mock<IRepository<Booking>> _bookingRepoMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<IUserLookupService> _userLookupMock = new();
    private readonly EventService _sut;

    public EventServiceTests()
    {
        _uowMock.Setup(u => u.Events).Returns(_eventRepoMock.Object);
        _uowMock.Setup(u => u.EventCategories).Returns(_categoryRepoMock.Object);
        _uowMock.Setup(u => u.Bookings).Returns(_bookingRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _categoryRepoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new EventCategory { Id = 1, Name = "Conference" }]);

        _userLookupMock.Setup(u => u.GetUsersByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, UserSummary>
            {
                ["org-1"] = new("org-1", "Priya Sharma", "organiser@samaroh.com")
            });

        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _sut = new EventService(_uowMock.Object, _notificationMock.Object, _userLookupMock.Object);
    }

    [Fact]
    public async Task CreateEvent_ShouldCreateDraftEvent_WhenCategoryExists()
    {
        _categoryRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EventCategory { Id = 1, Name = "Conference" });

        var req = new CreateEventRequestDto(
            "Tech Summit", "Annual summit", "Bengaluru",
            DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(5).AddHours(4),
            100, 1);

        var result = await _sut.CreateEventAsync(req, "org-1");

        result.Title.Should().Be("Tech Summit");
        result.Status.Should().Be(EventStatus.Draft);
        result.OrganiserId.Should().Be("org-1");
        _eventRepoMock.Verify(r => r.AddAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishEvent_ShouldThrowForbidden_WhenNonOwnerOrganiserAttemptsPublish()
    {
        _eventRepoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Event { Id = 10, OrganiserId = "org-1", Status = EventStatus.Draft });

        Func<Task> act = () => _sut.PublishEventAsync(10, "org-other", isAdmin: false);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task CancelEvent_ShouldCancelActiveBookings_AndNotifyParticipants()
    {
        var ev = new Event
        {
            Id = 5,
            Title = "Cloud Workshop",
            OrganiserId = "org-1",
            CategoryId = 1,
            Status = EventStatus.Published,
            StartDate = DateTime.UtcNow.AddDays(3),
            EndDate = DateTime.UtcNow.AddDays(3).AddHours(3),
            Capacity = 20
        };
        var activeBookings = new List<Booking>
        {
            new() { Id = 1, EventId = 5, UserId = "user-1", Status = BookingStatus.Confirmed },
            new() { Id = 2, EventId = 5, UserId = "user-2", Status = BookingStatus.Waitlisted, WaitlistPosition = 1 }
        };

        _eventRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeBookings);

        var result = await _sut.CancelEventAsync(5, "org-1", isAdmin: false);

        result.Status.Should().Be(EventStatus.Cancelled);
        activeBookings.Should().AllSatisfy(b => b.Status.Should().Be(BookingStatus.Cancelled));
        _notificationMock.Verify(n => n.SendNotificationAsync(
            It.IsAny<string>(),
            NotificationType.EventCancelled,
            It.IsAny<string>(),
            It.IsAny<string>(),
            5,
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetEvents_ShouldHideDraftEvents_ForParticipants()
    {
        _eventRepoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Event { Id = 1, Title = "Published Ev", Status = EventStatus.Published, CategoryId = 1, OrganiserId = "org-1", StartDate = DateTime.UtcNow.AddDays(2) },
                new Event { Id = 2, Title = "Draft Ev", Status = EventStatus.Draft, CategoryId = 1, OrganiserId = "org-1", StartDate = DateTime.UtcNow.AddDays(3) }
            ]);

        var result = await _sut.GetEventsAsync(new EventFilterDto(), isAdminOrOrganiser: false);

        result.TotalCount.Should().Be(1);
        result.Items.Single().Title.Should().Be("Published Ev");
    }
}
