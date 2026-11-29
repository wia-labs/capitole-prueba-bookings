using MediatR;

namespace Bookings.Application.CreateBooking;

public sealed record CreateBookingCommand(
    string ResourceId,
    string CustomerName,
    string CustomerEmail,
    DateTimeOffset Start,
    DateTimeOffset End) : IRequest<BookingDto>;
