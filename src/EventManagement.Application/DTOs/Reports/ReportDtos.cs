using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Reports;

public record DashboardSummaryDto(
    int TotalEvents,
    int PublishedEvents,
    int DraftEvents,
    int CancelledEvents,
    int CompletedEvents,
    int TotalConfirmedBookings,
    int TotalWaitlistedBookings,
    int UpcomingEventsCount);

public record AttendanceReportItemDto(
    int EventId,
    string Title,
    string CategoryName,
    EventStatus Status,
    DateTime StartDate,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    int CancelledCount,
    double OccupancyPercentage);

public record NotificationDto(
    int Id,
    int? EventId,
    NotificationType Type,
    string Subject,
    string Message,
    bool IsRead,
    DateTime CreatedAt);

public record AdminUserDto(
    string Id,
    string FullName,
    string Email,
    string? Department,
    IList<string> Roles,
    DateTime CreatedAt);

public record UpdateUserRoleRequestDto(string Role);
