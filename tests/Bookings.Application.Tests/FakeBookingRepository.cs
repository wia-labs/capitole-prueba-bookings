using Bookings.Application.Abstractions;
using Bookings.Domain;
using Bookings.Domain.Specifications;

namespace Bookings.Application.Tests;

internal sealed class FakeBookingRepository : IBookingRepository
{
    private readonly List<Booking> _bookings = [];

    public IReadOnlyList<Booking> Added => _bookings;

    public List<ResourceId> Locked { get; } = [];

    public void Seed(Booking booking) => _bookings.Add(booking);

    public Task<Booking?> GetByIdAsync(BookingId id, CancellationToken cancellationToken) =>
        Task.FromResult(_bookings.FirstOrDefault(b => b.Id == id));

    public Task AddAsync(Booking booking, CancellationToken cancellationToken)
    {
        _bookings.Add(booking);
        return Task.CompletedTask;
    }

    public Task<bool> AnyAsync(Specification<Booking> specification, CancellationToken cancellationToken) =>
        Task.FromResult(_bookings.Any(specification.IsSatisfiedBy));

    public Task LockResourceAsync(ResourceId resourceId, CancellationToken cancellationToken)
    {
        Locked.Add(resourceId);
        return Task.CompletedTask;
    }
}
