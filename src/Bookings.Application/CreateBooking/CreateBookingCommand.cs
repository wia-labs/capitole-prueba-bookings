using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.CreateBooking;

public sealed record CreateBookingCommand(
    Guid Id,
    string ResourceId,
    string CustomerName,
    string CustomerEmail,
    DateTimeOffset Start,
    DateTimeOffset End) : ICommand;
