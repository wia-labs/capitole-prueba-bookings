using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed class Booking
{
    private readonly List<IDomainEvent> _domainEvents = [];

    // Constructor para la materialización desde persistencia.
    private Booking()
    {
        Customer = null!;
        Period = null!;
    }

    private Booking(BookingId id, ResourceId resourceId, Customer customer, DateRange period, DateTimeOffset createdAt)
    {
        Id = id;
        ResourceId = resourceId;
        Customer = customer;
        Period = period;
        Status = BookingStatus.Pending;
        CreatedAt = createdAt;
    }

    public BookingId Id { get; private set; }

    public ResourceId ResourceId { get; private set; }

    public Customer Customer { get; private set; }

    public DateRange Period { get; private set; }

    public BookingStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents;

    public static Booking Create(ResourceId resourceId, Customer customer, DateRange period, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(clock);

        var now = clock.GetUtcNow();
        if (period.Start <= now)
        {
            throw new DomainException("booking.start_in_past", "El inicio de la reserva debe estar en el futuro.", field: "start");
        }

        var booking = new Booking(BookingId.New(), resourceId, customer, period, now);
        booking._domainEvents.Add(new BookingCreated(booking.Id, resourceId, now));
        return booking;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
