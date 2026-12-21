using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.Abstractions;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(BookingId id, CancellationToken cancellationToken);

    Task AddAsync(Booking booking, CancellationToken cancellationToken);

    /// <summary>Indica en base de datos si alguna reserva cumple la especificación.</summary>
    Task<bool> AnyAsync(Specification<Booking> specification, CancellationToken cancellationToken);

    /// <summary>
    /// Serializa las confirmaciones concurrentes de un mismo recurso hasta el fin de la transacción en curso,
    /// de modo que la comprobación de solape y la confirmación sean atómicas.
    /// </summary>
    Task LockResourceAsync(ResourceId resourceId, CancellationToken cancellationToken);
}
