using System.Diagnostics;
using System.Text.Json;
using Bookings.Application.Abstractions;
using Bookings.Contracts;
using Bookings.Domain;
using Bookings.Infrastructure.Persistence;

namespace Bookings.Infrastructure.Messaging;

public sealed class IntegrationEventSink(BookingsDbContext db) : IIntegrationEventSink
{
    public void Add(BookingConfirmed e)
    {
        var id = Guid.NewGuid();
        var message = new BookingConfirmedV1(id, e.OccurredAt.ToUniversalTime(), CorrelationId(), e.BookingId.Value,
            e.ResourceId.Value, e.Period.Start.ToUniversalTime(), e.Period.End.ToUniversalTime(), e.CustomerEmail.Value);
        Add(id, nameof(BookingConfirmedV1), message.OccurredAtUtc, message);
    }

    public void Add(BookingCancelled e)
    {
        var id = Guid.NewGuid();
        var message = new BookingCancelledV1(id, e.OccurredAt.ToUniversalTime(), CorrelationId(), e.BookingId.Value,
            e.ResourceId.Value, e.Period.Start.ToUniversalTime(), e.Period.End.ToUniversalTime(), e.CustomerEmail.Value, e.Reason);
        Add(id, nameof(BookingCancelledV1), message.OccurredAtUtc, message);
    }

    private void Add<T>(Guid id, string type, DateTimeOffset occurredAt, T message) => db.OutboxMessages.Add(new OutboxMessage
    {
        Id = id,
        Type = type,
        Payload = JsonSerializer.Serialize(message),
        OccurredAtUtc = occurredAt,
        TraceParent = Activity.Current?.Id is { Length: 55 } traceParent ? traceParent : null
    });

    private static string CorrelationId() => Activity.Current?.GetBaggageItem("correlation_id") ?? Guid.NewGuid().ToString("N");
}
