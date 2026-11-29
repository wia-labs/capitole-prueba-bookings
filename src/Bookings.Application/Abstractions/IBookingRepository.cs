using Bookings.Domain;

namespace Bookings.Application.Abstractions;

public interface IBookingRepository
{
    Task AddAsync(Booking booking, CancellationToken cancellationToken);
}
