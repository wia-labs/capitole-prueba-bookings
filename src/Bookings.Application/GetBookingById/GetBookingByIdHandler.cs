using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;

namespace Bookings.Application.GetBookingById;

internal sealed class GetBookingByIdHandler(IBookingReadStore readStore)
    : IQueryHandler<GetBookingByIdQuery, BookingDto>
{
    public async Task<Result<BookingDto>> Handle(GetBookingByIdQuery query, CancellationToken cancellationToken)
    {
        // Un id vacío nunca existe: evita construir un BookingId inválido.
        var booking = query.Id == Guid.Empty
            ? null
            : await readStore.GetByIdAsync(query.Id, cancellationToken);

        return booking is null
            ? Result.Failure<BookingDto>(BookingErrors.NotFound(query.Id))
            : booking;
    }
}
