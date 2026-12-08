using System.Linq.Expressions;

namespace Bookings.Domain.Specifications;

/// <summary>
/// Filtros del listado: recurso opcional y reservas que intersectan el rango <c>[from, to)</c>.
/// Los extremos son opcionales. Los intervalos son semiabiertos: una reserva que termina justo en
/// <c>from</c> o empieza justo en <c>to</c> no intersecta.
/// </summary>
public sealed class BookingsFilterSpec(ResourceId? resourceId, DateTimeOffset? from, DateTimeOffset? to)
    : Specification<Booking>
{
    private readonly DateTimeOffset? _from = from?.ToUniversalTime();
    private readonly DateTimeOffset? _to = to?.ToUniversalTime();

    public override Expression<Func<Booking, bool>> ToExpression()
    {
        var filter = All();

        if (resourceId is { } resource)
        {
            filter = And(filter, booking => booking.ResourceId == resource);
        }

        if (_from is { } start)
        {
            filter = And(filter, booking => booking.Period.End > start);
        }

        if (_to is { } end)
        {
            filter = And(filter, booking => booking.Period.Start < end);
        }

        return filter;
    }
}
