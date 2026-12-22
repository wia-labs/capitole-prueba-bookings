using Bookings.Application;
using Bookings.Application.Abstractions;
using Bookings.Application.CancelBooking;
using Bookings.Application.ConfirmBooking;
using Bookings.Application.CreateBooking;
using Bookings.Application.ConfirmBooking;
using Bookings.Application.CancelBooking;
using Bookings.Application.GetBookingById;
using Bookings.Application.GetBookings;
using Bookings.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Api.Controllers.Bookings;



[ApiController]
[Route("api/bookings")]
public sealed class BookingsController(ISender sender) : ControllerBase
{
    /// <summary>Crea una reserva en estado Pending.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var resultado = await sender.Send(
            new CreateBookingCommand(
                id,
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

        return Created($"/api/bookings/{id}", null);
    }

    /// <summary>Lista reservas con filtros por recurso y rango de fechas, paginación y ordenación en servidor.</summary>
    /// <param name="resourceId">Identificador del recurso.</param>
    /// <param name="from">Inicio del rango (ISO 8601): solo reservas que terminan después.</param>
    /// <param name="to">Fin del rango (ISO 8601): solo reservas que empiezan antes.</param>
    /// <param name="page">Número de página, desde 1.</param>
    /// <param name="pageSize">Elementos por página (1-100).</param>
    /// <param name="sort">Campo de orden: start, end, createdAt, resourceId o status. Prefijo '-' para descendente.</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<BookingDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> GetAll(
        string? resourceId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken,
        int page = GetBookingsQuery.DefaultPage,
        int pageSize = GetBookingsQuery.DefaultPageSize,
        string? sort = null)
    {
        var resultado = await sender.Send(
            new GetBookingsQuery(resourceId, from, to, page, pageSize, sort),
            cancellationToken);
        if (resultado.IsFailure)
        {
            return BadRequest(resultado.Error);
        }

        return Ok(resultado.Value);
    }

    /// <summary>Devuelve el detalle de una reserva.</summary>
    /// <param name="id">Identificador de la reserva.</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BookingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await sender.Send(new GetBookingByIdQuery(id), cancellationToken);
        return ToActionResult(resultado);
    }

    /// <summary>Confirma una reserva pendiente. Falla si se solapa con otra confirmada del mismo recurso.</summary>
    /// <param name="id">Identificador de la reserva.</param>
    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await sender.Send(new ConfirmBookingCommand(id), cancellationToken);
        return resultado.IsSuccess ? Ok() : ToErrorResult(resultado.Error);
    }

    /// <summary>Cancela una reserva pendiente o confirmada, con motivo opcional.</summary>
    /// <param name="id">Identificador de la reserva.</param>
    /// <param name="request">Cuerpo opcional con el motivo.</param>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Cancel(Guid id, CancelBookingRequest? request, CancellationToken cancellationToken)
    {
        var resultado = await sender.Send(new CancelBookingCommand(id, request?.Reason), cancellationToken);
        return resultado.IsSuccess ? Ok() : ToErrorResult(resultado.Error);
    }

    private IActionResult ToActionResult(Result<BookingDto> resultado) =>
        resultado.IsSuccess ? Ok(resultado.Value) : ToErrorResult(resultado.Error);

    private IActionResult ToErrorResult(Error error) =>
        error.Code == BookingErrors.NotFoundCode
            ? NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Reserva no encontrada",
                Detail = error.Name,
                Extensions = { ["code"] = error.Code },
            })
            : BadRequest(error);
}
