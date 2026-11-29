using Bookings.Domain.Common;

namespace Bookings.Domain;

public readonly record struct BookingId
{
    public Guid Value { get; }

    public BookingId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException("booking.invalid_id", "El identificador de la reserva no puede estar vacío.", field: "id");
        }

        Value = value;
    }

    public static BookingId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
