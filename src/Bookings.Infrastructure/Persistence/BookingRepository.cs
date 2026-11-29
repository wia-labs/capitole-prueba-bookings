using Bookings.Application.Abstractions;
using Bookings.Domain;

namespace Bookings.Infrastructure.Persistence;

internal sealed class BookingRepository(BookingsDbContext context) : IBookingRepository
{
    public async Task AddAsync(Booking booking, CancellationToken cancellationToken) =>
        await context.Bookings.AddAsync(booking, cancellationToken);
}
