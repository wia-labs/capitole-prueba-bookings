using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed record BookingConfirmed(
    BookingId BookingId,
    ResourceId ResourceId,
    DateRange Period,
    Email CustomerEmail,
    DateTimeOffset OccurredAt) : IDomainEvent;
