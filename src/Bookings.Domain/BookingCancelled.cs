using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed record BookingCancelled(
    BookingId BookingId,
    ResourceId ResourceId,
    DateRange Period,
    Email CustomerEmail,
    string? Reason,
    DateTimeOffset OccurredAt) : IDomainEvent;
