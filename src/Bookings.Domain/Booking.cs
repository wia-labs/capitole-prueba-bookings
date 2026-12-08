using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed class Booking : Entity
{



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

    // Versión de la fila para concurrencia optimista; la asigna la base de datos.
    public uint Version { get; private set; }



    public static Booking Create(ResourceId resourceId, Customer customer, DateRange period, DateTimeOffset fechaCreacion)
    {

        if (period.Start <= fechaCreacion)
        {
            throw new DomainException("booking.start_in_past", "El inicio de la reserva debe estar en el futuro.", field: "start");
        }

        var booking = new Booking(BookingId.New(), resourceId, customer, period, fechaCreacion);
        booking.RaiseDomainEvent(new BookingCreated(booking.Id, resourceId, fechaCreacion));
        return booking;
    }
}
