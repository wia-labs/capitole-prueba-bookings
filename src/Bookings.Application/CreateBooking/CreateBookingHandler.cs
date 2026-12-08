using Ardalis.GuardClauses;
using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Application.Abstractions.Clock;
using Bookings.Domain;


using Bookings.Application.Abstractions.Messaging;

namespace Bookings.Application.CreateBooking;

internal sealed class CreateBookingHandler(IBookingRepository _bookings, IDateTimeOffsetProvider _clock)
    : ICommandHandler<CreateBookingCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateBookingCommand command, CancellationToken cancellationToken)
    {

        var booking = Booking.Create(
            new ResourceId(command.ResourceId),
            new Customer(command.CustomerName, new Email(command.CustomerEmail)),
            new DateRange(command.Start, command.End),
            _clock.currentTime);

        await _bookings.AddAsync(booking, cancellationToken);

        return booking.Id.Value;
    }
}
