using Bookings.Application;
using Bookings.Application.CreateBooking;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController(ISender sender) : ControllerBase
{
    /// <summary>Crea una reserva en estado Pending.</summary>
    [HttpPost]
    [ProducesResponseType<BookingDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var booking = await sender.Send(
            new CreateBookingCommand(
                request.ResourceId ?? string.Empty,
                request.Customer?.Name ?? string.Empty,
                request.Customer?.Email ?? string.Empty,
                request.Start,
                request.End),
            cancellationToken);

        return Created($"/api/bookings/{booking.Id}", booking);
    }
}
