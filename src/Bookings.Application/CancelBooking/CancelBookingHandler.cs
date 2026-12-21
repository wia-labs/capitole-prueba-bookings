using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Application.Abstractions.Clock;
using Bookings.Domain;

namespace Bookings.Application.CancelBooking;

internal sealed class CancelBookingHandler(IBookingRepository bookings, IDateTimeOffsetProvider clock)
    : ICommandHandler<CancelBookingCommand, BookingDto>
{
    public async Task<Result<BookingDto>> Handle(CancelBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = command.Id == Guid.Empty
            ? null
            : await bookings.GetByIdAsync(new BookingId(command.Id), cancellationToken);

        if (booking is null)
        {
            return Result.Failure<BookingDto>(BookingErrors.NotFound(command.Id));
        }

        booking.Cancel(command.Reason, clock.currentTime);

        return BookingDto.From(booking);
    }
}
