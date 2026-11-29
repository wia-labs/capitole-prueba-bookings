using Bookings.Domain.Common;

namespace Bookings.Domain;

public sealed record BookingCreated(BookingId BookingId, ResourceId ResourceId, DateTimeOffset OccurredAt) : IDomainEvent;
