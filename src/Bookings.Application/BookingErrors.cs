using Bookings.Application.Abstractions;

namespace Bookings.Application;

public static class BookingErrors
{
    public const string NotFoundCode = "booking.not_found";

    public static Error NotFound(Guid id) => new(NotFoundCode, $"No existe la reserva '{id}'.");
}
