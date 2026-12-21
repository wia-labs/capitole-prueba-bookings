using System.Linq.Expressions;

namespace Bookings.Domain.Specifications;

/// <summary>
/// Reservas <c>Confirmed</c> del mismo recurso cuyo intervalo se solapa con <paramref name="range"/>.
/// Los intervalos son semiabiertos <c>[Start, End)</c>: las adyacentes no se solapan.
/// <paramref name="excludeId"/> evita que una reserva choque consigo misma.
/// </summary>
public sealed class ConfirmedOverlappingBookingSpec(ResourceId resourceId, DateRange range, BookingId excludeId)
    : Specification<Booking>
{
    private readonly DateTimeOffset _start = range.Start;
    private readonly DateTimeOffset _end = range.End;

    public override Expression<Func<Booking, bool>> ToExpression() =>
        booking => booking.Status == BookingStatus.Confirmed
            && booking.ResourceId == resourceId
            && booking.Id != excludeId
            && booking.Period.Start < _end
            && _start < booking.Period.End;
}
