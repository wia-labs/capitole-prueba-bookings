using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.CancelBooking;

public sealed record CancelBookingCommand(Guid Id, string? Reason) : ICommand<BookingDto>;
