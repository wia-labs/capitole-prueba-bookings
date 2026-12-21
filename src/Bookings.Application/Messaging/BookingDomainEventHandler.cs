using Bookings.Application.Abstractions;
using Bookings.Domain;
using Bookings.Domain.Common;

namespace Bookings.Application.Messaging;

public sealed class BookingDomainEventHandler(IIntegrationEventSink sink)
{
    public void Handle(IDomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case BookingConfirmed confirmed:
                sink.Add(confirmed);
                break;
            case BookingCancelled cancelled:
                sink.Add(cancelled);
                break;
            case BookingCreated:
                break;
            default:
                throw new InvalidOperationException($"Evento de dominio no reconocido: {domainEvent.GetType().FullName}");
        }
    }
}
