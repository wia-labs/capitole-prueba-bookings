using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.ConfirmBooking;

public sealed record ConfirmBookingCommand(Guid Id) : ICommand<BookingDto>;
