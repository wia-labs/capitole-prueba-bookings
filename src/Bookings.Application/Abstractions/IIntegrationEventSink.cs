using Bookings.Domain;

namespace Bookings.Application.Abstractions;

public interface IIntegrationEventSink
{
    void Add(BookingConfirmed domainEvent);
    void Add(BookingCancelled domainEvent);
}
