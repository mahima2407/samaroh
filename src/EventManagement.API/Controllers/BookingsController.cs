using System.Security.Claims;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController(
    IBookingService bookingService,
    IValidator<CreateBookingRequestDto> createValidator) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBooking(
        [FromBody] CreateBookingRequestDto request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var booking = await bookingService.CreateBookingAsync(request, userId, cancellationToken);

        var msg = booking.Status == Domain.Enums.BookingStatus.Confirmed
            ? "Booking confirmed."
            : $"Event is full. Added to waitlist at position #{booking.WaitlistPosition}.";

        return StatusCode(StatusCodes.Status201Created, ApiResponse<BookingDto>.Ok(booking, msg));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelBooking(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var booking = await bookingService.CancelBookingAsync(id, userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<BookingDto>.Ok(booking, "Booking cancelled."));
    }

    [HttpGet("my")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BookingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyBookings(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var bookings = await bookingService.GetMyBookingsAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<BookingDto>>.Ok(bookings));
    }
}
