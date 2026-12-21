using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.GetBookingById;

public sealed record GetBookingByIdQuery(Guid Id) : IQuery<BookingDto>;
