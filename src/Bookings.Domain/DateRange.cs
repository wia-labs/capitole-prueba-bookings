using Bookings.Domain.Common;

namespace Bookings.Domain;

// Intervalo semiabierto [Start, End), normalizado a UTC.
public sealed record DateRange
{
    public DateTimeOffset Start { get; }

    public DateTimeOffset End { get; }

    public DateRange(DateTimeOffset start, DateTimeOffset end)
    {
        if (start >= end)
        {
            throw new DomainException("booking.invalid_range", "El inicio debe ser anterior al fin.", field: "end");
        }

        Start = start.ToUniversalTime();
        End = end.ToUniversalTime();
    }

    public bool Overlaps(DateRange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Start < other.End && other.Start < End;
    }
}
