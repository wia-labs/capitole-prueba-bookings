using System.Linq.Expressions;

namespace Bookings.Domain.Specifications;

public sealed class BookingByIdSpec(BookingId bookingId) : Specification<Booking>
{
    public BookingId BookingId { get; } = bookingId;

    public override Expression<Func<Booking, bool>> ToExpression() =>
        booking => booking.Id == BookingId;
}
