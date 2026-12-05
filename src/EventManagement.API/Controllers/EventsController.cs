using System.Security.Claims;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Common;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EventsController(
    IEventService eventService,
    IBookingService bookingService,
    IValidator<CreateEventRequestDto> createValidator,
    IValidator<UpdateEventRequestDto> updateValidator) : ControllerBase
{
    [HttpGet("categories")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EventCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await eventService.GetCategoriesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<EventCategoryDto>>.Ok(categories));
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<EventDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] EventFilterDto filter,
        CancellationToken cancellationToken)
    {
        var isAdminOrOrganiser = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Organiser);
        var result = await eventService.GetEventsAsync(filter, isAdminOrOrganiser, cancellationToken);
        return Ok(ApiResponse<PagedResultDto<EventDto>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEventById(int id, CancellationToken cancellationToken)
    {
        var isAdminOrOrganiser = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Organiser);
        var result = await eventService.GetEventByIdAsync(id, isAdminOrOrganiser, cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateEvent(
        [FromBody] CreateEventRequestDto request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var created = await eventService.CreateEventAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetEventById), new { id = created.Id },
            ApiResponse<EventDto>.Ok(created, "Event created as Draft."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateEvent(
        int id,
        [FromBody] UpdateEventRequestDto request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var updated = await eventService.UpdateEventAsync(id, request, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(updated, "Event updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteEvent(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        await eventService.DeleteEventAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Event deleted."));
    }

    [HttpPost("{id:int}/publish")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishEvent(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await eventService.PublishEventAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(result, "Event published."));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelEvent(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await eventService.CancelEventAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(result, "Event cancelled and participants notified."));
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CompleteEvent(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var result = await eventService.CompleteEventAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(result, "Event marked as Completed."));
    }

    [HttpPost("{id:int}/remind")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendReminders(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var count = await eventService.SendEventRemindersAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { notifiedCount = count }, $"Sent reminders to {count} confirmed participants."));
    }

    [HttpGet("{id:int}/bookings")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BookingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEventBookings(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var bookings = await bookingService.GetEventBookingsAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<BookingDto>>.Ok(bookings));
    }
}
