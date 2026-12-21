using Bookings.Application.Abstractions;
using Bookings.Domain;
using Bookings.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence;

internal sealed class BookingRepository(BookingsDbContext context) : IBookingRepository
{
    public Task<Booking?> GetByIdAsync(BookingId id, CancellationToken cancellationToken) =>
        context.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken) =>
        await context.Bookings.AddAsync(booking, cancellationToken);

    public Task<bool> AnyAsync(Specification<Booking> specification, CancellationToken cancellationToken) =>
        context.Bookings.AnyAsync(specification.ToExpression(), cancellationToken);

    // Bloqueo consultivo de PostgreSQL a nivel de transacción: se libera solo al hacer commit o rollback.
    public Task LockResourceAsync(ResourceId resourceId, CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({resourceId.Value}))",
            cancellationToken);
}
