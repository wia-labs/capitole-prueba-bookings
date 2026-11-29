using Bookings.Application.Abstractions;
using Bookings.Domain;
using MediatR;

namespace Bookings.Application.CreateBooking;

public sealed class CreateBookingHandler(IBookingRepository bookings, IUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<CreateBookingCommand, BookingDto>
{
    public async Task<BookingDto> Handle(CreateBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = Booking.Create(
            new ResourceId(command.ResourceId),
            new Customer(command.CustomerName, new Email(command.CustomerEmail)),
            new DateRange(command.Start, command.End),
            clock);

        await bookings.AddAsync(booking, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BookingDto.From(booking);
    }
}
