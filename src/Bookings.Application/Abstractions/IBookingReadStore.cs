using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.Abstractions;

/// <summary>Puerto de lectura (lado query de CQRS): devuelve read models, nunca entidades de dominio.</summary>
public interface IBookingReadStore
{
    Task<BookingDto?> GetByIdAsync(
        Specification<Booking> specification,
        CancellationToken cancellationToken);

    Task<GetBookings.PagedResult<BookingDto>> SearchAsync(
        Specification<Booking> filter,
        GetBookings.BookingSort sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
