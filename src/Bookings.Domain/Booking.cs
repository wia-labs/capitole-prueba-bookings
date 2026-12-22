using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed class Booking : Entity
{
    public const int ReasonMaxLength = 500;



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



    public static Booking Create(ResourceId resourceId, Customer customer, DateRange period, DateTimeOffset fechaCreacion) =>
        Create(BookingId.New(), resourceId, customer, period, fechaCreacion);

    public static Booking Create(BookingId id, ResourceId resourceId, Customer customer, DateRange period, DateTimeOffset fechaCreacion)
    {

        if (period.Start <= fechaCreacion)
        {
            throw new DomainException("booking.start_in_past", "El inicio de la reserva debe estar en el futuro.", field: "start");
        }

        var booking = new Booking(id, resourceId, customer, period, fechaCreacion);
        booking.RaiseDomainEvent(new BookingCreated(booking.Id, resourceId, fechaCreacion));
        return booking;
    }

    /// <summary>
    /// Confirma una reserva pendiente. <paramref name="overlapsConfirmedBooking"/> indica si ya existe otra reserva
    /// confirmada del mismo recurso que se solapa (se evalúa en base de datos con <c>ConfirmedOverlappingBookingSpec</c>).
    /// </summary>
    public void Confirm(bool overlapsConfirmedBooking, DateTimeOffset now)
    {
        if (Status != BookingStatus.Pending)
        {
            throw InvalidTransition(BookingStatus.Confirmed);
        }

        if (overlapsConfirmedBooking)
        {
            throw new DomainException(
                "booking.overlap",
                "El recurso ya tiene una reserva confirmada que se solapa con este intervalo.",
                DomainErrorKind.Conflict);
        }

        Status = BookingStatus.Confirmed;
        RaiseDomainEvent(new BookingConfirmed(Id, ResourceId, Period, Customer.Email, now));
    }

    public void Cancel(string? reason, DateTimeOffset now)
    {
        if (Status == BookingStatus.Cancelled)
        {
            throw InvalidTransition(BookingStatus.Cancelled);
        }

        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (trimmed?.Length > ReasonMaxLength)
        {
            throw new DomainException(
                "booking.reason_too_long",
                $"El motivo no puede superar {ReasonMaxLength} caracteres.",
                field: "reason");
        }

        Status = BookingStatus.Cancelled;
        RaiseDomainEvent(new BookingCancelled(Id, ResourceId, Period, Customer.Email, trimmed, now));
    }

    private DomainException InvalidTransition(BookingStatus target) => new(
        "booking.invalid_transition",
        $"No se puede pasar de {Status} a {target}.",
        DomainErrorKind.InvalidState);
}
