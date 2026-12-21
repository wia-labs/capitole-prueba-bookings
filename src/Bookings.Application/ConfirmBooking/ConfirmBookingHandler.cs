using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Application.Abstractions.Clock;
using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.ConfirmBooking;

internal sealed class ConfirmBookingHandler(IBookingRepository bookings, IDateTimeOffsetProvider clock)
    : ICommandHandler<ConfirmBookingCommand, BookingDto>
{
    public async Task<Result<BookingDto>> Handle(ConfirmBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = command.Id == Guid.Empty
            ? null
            : await bookings.GetByIdAsync(new BookingId(command.Id), cancellationToken);

        if (booking is null)
        {
            return Result.Failure<BookingDto>(BookingErrors.NotFound(command.Id));
        }

        // El bloqueo por recurso va antes de la comprobación para que dos confirmaciones concurrentes no se crucen.
        await bookings.LockResourceAsync(booking.ResourceId, cancellationToken);

        var overlaps = await bookings.AnyAsync(
            new ConfirmedOverlappingBookingSpec(booking.ResourceId, booking.Period, booking.Id),
            cancellationToken);

        booking.Confirm(overlaps, clock.currentTime);

        return BookingDto.From(booking);
    }
}
