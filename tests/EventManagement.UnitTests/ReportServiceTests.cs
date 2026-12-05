using System.Linq.Expressions;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace EventManagement.UnitTests;

public class ReportServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<Event>> _eventRepoMock = new();
    private readonly Mock<IRepository<EventCategory>> _categoryRepoMock = new();
    private readonly Mock<IRepository<Booking>> _bookingRepoMock = new();
    private readonly ReportService _sut;

    public ReportServiceTests()
    {
        _uowMock.Setup(u => u.Events).Returns(_eventRepoMock.Object);
        _uowMock.Setup(u => u.EventCategories).Returns(_categoryRepoMock.Object);
        _uowMock.Setup(u => u.Bookings).Returns(_bookingRepoMock.Object);

        _sut = new ReportService(_uowMock.Object);
    }

    [Fact]
    public async Task GetDashboardSummary_ShouldScopeToOrganiser_WhenNotAdmin()
    {
        _eventRepoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Event { Id = 1, OrganiserId = "org-1", Status = EventStatus.Published, StartDate = DateTime.UtcNow.AddDays(3) },
                new Event { Id = 2, OrganiserId = "org-2", Status = EventStatus.Published, StartDate = DateTime.UtcNow.AddDays(4) }
            ]);

        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Booking { Id = 1, EventId = 1, Status = BookingStatus.Confirmed },
                new Booking { Id = 2, EventId = 1, Status = BookingStatus.Waitlisted }
            ]);

        var result = await _sut.GetDashboardSummaryAsync("org-1", isAdmin: false);

        result.TotalEvents.Should().Be(1);
        result.TotalConfirmedBookings.Should().Be(1);
        result.TotalWaitlistedBookings.Should().Be(1);
    }

    [Fact]
    public async Task GetAttendanceReport_ShouldCalculateOccupancyPercentage()
    {
        _eventRepoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Event { Id = 1, Title = "Summit", CategoryId = 1, OrganiserId = "org-1", Capacity = 10, Status = EventStatus.Published, StartDate = DateTime.UtcNow.AddDays(2) }
            ]);
        _categoryRepoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new EventCategory { Id = 1, Name = "Conference" }]);
        _bookingRepoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Booking { Id = 1, EventId = 1, Status = BookingStatus.Confirmed },
                new Booking { Id = 2, EventId = 1, Status = BookingStatus.Confirmed },
                new Booking { Id = 3, EventId = 1, Status = BookingStatus.Confirmed },
                new Booking { Id = 4, EventId = 1, Status = BookingStatus.Cancelled }
            ]);

        var report = await _sut.GetAttendanceReportAsync("admin-1", isAdmin: true);

        report.Should().ContainSingle();
        report[0].ConfirmedCount.Should().Be(3);
        report[0].CancelledCount.Should().Be(1);
        report[0].OccupancyPercentage.Should().Be(30.0);
    }
}
