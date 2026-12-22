using Bookings.Application.Abstractions;
using Bookings.Application.Messaging;
using Bookings.Domain;

namespace Bookings.Application.Tests;

public sealed class BookingDomainEventHandlerTests
{
    [Fact]
    public void Handle_ConfirmedYCancelled_EntregaCadaEventoAlSink()
    {
        var sink = new RecordingSink();
        var handler = new BookingDomainEventHandler(sink);
        var id = BookingId.New();
        var resource = new ResourceId("Room-A");
        var now = DateTimeOffset.UtcNow;
        var period = new DateRange(now.AddDays(1), now.AddDays(1).AddHours(1));
        var email = new Email("ana@example.com");
        var confirmed = new BookingConfirmed(id, resource, period, email, now);
        var cancelled = new BookingCancelled(id, resource, period, email, "Cambio", now);

        handler.Handle(new BookingCreated(id, resource, now));
        handler.Handle(confirmed);
        handler.Handle(cancelled);

        Assert.Equal(confirmed, Assert.Single(sink.Confirmed));
        Assert.Equal(cancelled, Assert.Single(sink.Cancelled));
    }

    private sealed class RecordingSink : IIntegrationEventSink
    {
        public List<BookingConfirmed> Confirmed { get; } = [];
        public List<BookingCancelled> Cancelled { get; } = [];
        public void Add(BookingConfirmed domainEvent) => Confirmed.Add(domainEvent);
        public void Add(BookingCancelled domainEvent) => Cancelled.Add(domainEvent);
    }
}
