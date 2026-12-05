using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Events;

public record EventCategoryDto(int Id, string Name, string? Description);

public record EventDto(
    int Id,
    string Title,
    string Description,
    string Location,
    DateTime StartDate,
    DateTime EndDate,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    int AvailableSeats,
    EventStatus Status,
    int CategoryId,
    string CategoryName,
    string OrganiserId,
    string OrganiserName,
    DateTime CreatedAt);

public record CreateEventRequestDto(
    string Title,
    string Description,
    string Location,
    DateTime StartDate,
    DateTime EndDate,
    int Capacity,
    int CategoryId);

public record UpdateEventRequestDto(
    string Title,
    string Description,
    string Location,
    DateTime StartDate,
    DateTime EndDate,
    int Capacity,
    int CategoryId);

public record EventFilterDto(
    string? Search = null,
    int? CategoryId = null,
    EventStatus? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int Page = 1,
    int PageSize = 10);

public record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
