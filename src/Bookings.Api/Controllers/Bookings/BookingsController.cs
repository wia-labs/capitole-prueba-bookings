using Bookings.Application;
using Bookings.Application.CreateBooking;
using Bookings.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Controllers.Bookings;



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
        var resultado = await sender.Send(
            new CreateBookingCommand(
                request.ResourceId ?? string.Empty,
                request.Customer?.Name ?? string.Empty,
                request.Customer?.Email ?? string.Empty,
                request.Start,
                request.End),
            cancellationToken);
        if (resultado.IsFailure)
        {
            return BadRequest(resultado.Error);
        }

        return Created($"/api/bookings/{resultado.Value}", resultado.Value);
    }
}
