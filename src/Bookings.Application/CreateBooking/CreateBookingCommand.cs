using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.CreateBooking;

public sealed record CreateBookingCommand(
    string ResourceId,
    string CustomerName,
    string CustomerEmail,
    DateTimeOffset Start,
    DateTimeOffset End) : ICommand<Guid>;
