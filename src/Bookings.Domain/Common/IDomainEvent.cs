namespace Bookings.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
